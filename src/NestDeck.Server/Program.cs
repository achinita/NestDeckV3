using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.FileProviders;
using NestDeck.Cast.Models;
using NestDeck.Cast.Services;
using NestDeck.Core.Models;
using NestDeck.Core.Services;
using NestDeck.Core.Storage;
using NestDeck.Platform;
using NestDeck.Server.Services;

// Locate wwwroot directory robustly
static string ResolveWebRoot()
{
    var candidates = new[]
    {
        Path.Combine(AppContext.BaseDirectory, "wwwroot"),
        Path.Combine(Directory.GetCurrentDirectory(), "src", "NestDeck.Server", "wwwroot"),
        Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "NestDeck.Server", "wwwroot")),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "src", "NestDeck.Server", "wwwroot"))
    };

    foreach (var path in candidates)
    {
        if (Directory.Exists(path) && File.Exists(Path.Combine(path, "editor", "index.html")))
        {
            return path;
        }
    }

    return Path.Combine(AppContext.BaseDirectory, "wwwroot");
}

var webRoot = ResolveWebRoot();
Console.WriteLine($"[WebRoot Path] Resolved static web directory: {webRoot}");

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = webRoot
});

// Configure Kestrel to listen on all interfaces at port 5200
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5200);
});

// Register Core & Platform Services
builder.Services.AddSingleton<IDeckStorage, LocalJsonDeckStorage>();
builder.Services.AddSingleton<IPlatformService, PlatformService>();
builder.Services.AddSingleton<ICastDiscoveryService, CastDiscoveryService>();
builder.Services.AddSingleton<ICastConnectionManager, CastConnectionManager>();
builder.Services.AddSingleton<WebSocketSessionManager>();

var app = builder.Build();

// Enable WebSockets & Static Files
app.UseWebSockets();

if (Directory.Exists(webRoot))
{
    var fileProvider = new PhysicalFileProvider(webRoot);
    app.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = fileProvider,
        DefaultFileNames = new List<string> { "index.html" }
    });
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = fileProvider
    });
}
else
{
    Console.WriteLine($"[Warning] WebRoot directory does not exist: {webRoot}");
}

// Start Cast Discovery
var discovery = app.Services.GetRequiredService<ICastDiscoveryService>();
discovery.StartDiscovery();

// -------------------------------------------------------------
// Direct Routes for Clean URLs (/editor, /deck, /cast-receiver)
// -------------------------------------------------------------
app.MapGet("/editor", () =>
{
    var path = Path.Combine(webRoot, "editor", "index.html");
    return File.Exists(path) ? Results.File(path, "text/html") : Results.NotFound("editor/index.html not found");
});

app.MapGet("/deck", () =>
{
    var path = Path.Combine(webRoot, "deck", "index.html");
    return File.Exists(path) ? Results.File(path, "text/html") : Results.NotFound("deck/index.html not found");
});

app.MapGet("/cast-receiver", () =>
{
    var path = Path.Combine(webRoot, "cast-receiver", "index.html");
    return File.Exists(path) ? Results.File(path, "text/html") : Results.NotFound("cast-receiver/index.html not found");
});

// -------------------------------------------------------------
// REST API: Decks
// -------------------------------------------------------------
app.MapGet("/api/decks", async (IDeckStorage storage) =>
{
    var decks = await storage.GetAllDecksAsync();
    return Results.Ok(decks);
});

app.MapGet("/api/decks/{id}", async (string id, IDeckStorage storage) =>
{
    var deck = await storage.GetDeckByIdAsync(id);
    return deck != null ? Results.Ok(deck) : Results.NotFound();
});

app.MapPost("/api/decks", async (Deck deck, IDeckStorage storage, WebSocketSessionManager ws) =>
{
    var saved = await storage.SaveDeckAsync(deck);
    await ws.BroadcastAsync(new { type = "deck_updated", deckId = saved.Metadata.Id });
    return Results.Ok(saved);
});

app.MapDelete("/api/decks/{id}", async (string id, IDeckStorage storage) =>
{
    var deleted = await storage.DeleteDeckAsync(id);
    return deleted ? Results.Ok() : Results.NotFound();
});

// V2 Import
app.MapPost("/api/decks/import/v2", async (V2DeckExport v2Deck, IDeckStorage storage) =>
{
    var converted = V2MigrationService.ConvertV2Deck(v2Deck);
    var saved = await storage.SaveDeckAsync(converted);
    return Results.Ok(saved);
});

// -------------------------------------------------------------
// REST API: Google Cast Devices
// -------------------------------------------------------------
app.MapGet("/api/devices", (ICastDiscoveryService disc, ICastConnectionManager mgr) =>
{
    return Results.Ok(new
    {
        devices = disc.DiscoveredDevices,
        isConnected = mgr.IsConnected,
        activeDevice = mgr.ActiveDevice
    });
});

app.MapPost("/api/devices/connect", async (CastDevice device, ICastConnectionManager mgr) =>
{
    var success = await mgr.ConnectAsync(device);
    return Results.Ok(new { success });
});

app.MapPost("/api/devices/disconnect", async (ICastConnectionManager mgr) =>
{
    await mgr.DisconnectAsync();
    return Results.Ok();
});

// -------------------------------------------------------------
// REST API: Action Execution
// -------------------------------------------------------------
app.MapPost("/api/actions/execute", async (ActionStep action, IPlatformService platform) =>
{
    await platform.ExecuteActionAsync(action.Type, action.Data, action.ExtraData, action.Keys, action.DurationMs);
    return Results.Ok(new { success = true });
});

app.MapPost("/api/items/{id}/tap", async (string id, List<ActionStep> actions, IPlatformService platform) =>
{
    foreach (var act in actions)
    {
        await platform.ExecuteActionAsync(act.Type, act.Data, act.ExtraData, act.Keys, act.DurationMs);
    }
    return Results.Ok(new { success = true });
});

// -------------------------------------------------------------
// WebSockets Hub (/ws)
// -------------------------------------------------------------
app.Map("/ws", async context =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        using var ws = await context.WebSockets.AcceptWebSocketAsync();
        var wsManager = context.RequestServices.GetRequiredService<WebSocketSessionManager>();
        var platform = context.RequestServices.GetRequiredService<IPlatformService>();
        var id = Guid.NewGuid().ToString("N");
        wsManager.AddSocket(id, ws);

        var buffer = new byte[1024 * 4];
        try
        {
            while (ws.State == WebSocketState.Open)
            {
                var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
                }
                else if (result.MessageType == WebSocketMessageType.Text)
                {
                    var text = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    try
                    {
                        using var doc = JsonDocument.Parse(text);
                        var root = doc.RootElement;
                        if (root.TryGetProperty("type", out var typeEl) && typeEl.GetString() == "tap")
                        {
                            if (root.TryGetProperty("actions", out var actionsEl))
                            {
                                var actions = JsonSerializer.Deserialize<List<ActionStep>>(actionsEl.GetRawText());
                                if (actions != null)
                                {
                                    foreach (var a in actions)
                                    {
                                        await platform.ExecuteActionAsync(a.Type, a.Data, a.ExtraData, a.Keys, a.DurationMs);
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[WS Parse Error] {ex.Message}");
                    }
                }
            }
        }
        finally
        {
            wsManager.RemoveSocket(id);
        }
    }
    else
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
    }
});

// Redirect root to /editor
app.MapGet("/", () => Results.Redirect("/editor"));

Console.WriteLine("==================================================================");
Console.WriteLine(" 🎛️  NestDeck V3 Server running locally at:");
Console.WriteLine("  • Deck Editor:   http://localhost:5200/editor");
Console.WriteLine("  • Touch Deck:    http://localhost:5200/deck");
Console.WriteLine("  • Cast Receiver: http://localhost:5200/cast-receiver");
Console.WriteLine("==================================================================");

app.Run();
