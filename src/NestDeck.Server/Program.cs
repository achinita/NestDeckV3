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
builder.Services.AddSingleton<ILogService, LogService>();

var app = builder.Build();

var logger = app.Services.GetRequiredService<ILogService>();
logger.Log("INFO", "Server", "NestDeck V3 Core Engine initialized");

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
    logger.Log("WARN", "Server", $"WebRoot directory does not exist: {webRoot}");
}

// Start Cast Discovery
var discovery = app.Services.GetRequiredService<ICastDiscoveryService>();
discovery.DeviceDiscovered += (sender, device) =>
{
    logger.Log("INFO", "Discovery", $"Discovered: {device.Name} ({device.Model}) @ {device.IpAddress}:{device.Port}");
};
discovery.StartDiscovery();
logger.Log("INFO", "Discovery", "mDNS Cast Device Discovery started on _googlecast._tcp");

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
// REST API: Logs
// -------------------------------------------------------------
app.MapGet("/api/logs", (ILogService logSvc) =>
{
    return Results.Ok(logSvc.GetRecentLogs());
});

app.MapPost("/api/logs", (LogEntry entry, ILogService logSvc) =>
{
    logSvc.Log(entry.Level, entry.Category, entry.Message);
    return Results.Ok();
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

app.MapPost("/api/decks", async (Deck deck, IDeckStorage storage, WebSocketSessionManager ws, ILogService logSvc) =>
{
    var saved = await storage.SaveDeckAsync(deck);
    logSvc.Log("SUCCESS", "Deck", $"Saved deck '{saved.Metadata.Name}' (ID: {saved.Metadata.Id})");
    await ws.BroadcastAsync(new { type = "deck_updated", deckId = saved.Metadata.Id });
    return Results.Ok(saved);
});

app.MapDelete("/api/decks/{id}", async (string id, IDeckStorage storage, ILogService logSvc) =>
{
    var deleted = await storage.DeleteDeckAsync(id);
    if (deleted) logSvc.Log("WARN", "Deck", $"Deleted deck ID {id}");
    return deleted ? Results.Ok() : Results.NotFound();
});

// V2 Import
app.MapPost("/api/decks/import/v2", async (V2DeckExport v2Deck, IDeckStorage storage, ILogService logSvc) =>
{
    var converted = V2MigrationService.ConvertV2Deck(v2Deck);
    var saved = await storage.SaveDeckAsync(converted);
    logSvc.Log("SUCCESS", "Migration", $"Imported legacy V2 deck '{saved.Metadata.Name}' with {saved.Pages.FirstOrDefault()?.Items.Count ?? 0} buttons");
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
        activeDevice = mgr.ActiveDevice,
        runningAppId = mgr.RunningAppId
    });
});

app.MapPost("/api/devices/connect", async (CastDevice device, ICastConnectionManager mgr, ILogService logSvc) =>
{
    logSvc.Log("INFO", "Cast", $"Connecting to {device.Name} at {device.IpAddress}:{device.Port}...");
    var success = await mgr.ConnectAsync(device);
    if (success)
    {
        logSvc.Log("SUCCESS", "Cast", $"Connected to {device.Name} ({device.Model}) and launched app {mgr.RunningAppId}!");
    }
    else
    {
        logSvc.Log("ERROR", "Cast", $"Failed to connect to {device.Name}");
    }
    return Results.Ok(new { success });
});

app.MapPost("/api/devices/disconnect", async (ICastConnectionManager mgr, ILogService logSvc) =>
{
    var name = mgr.ActiveDevice?.Name ?? "Device";
    await mgr.DisconnectAsync();
    logSvc.Log("INFO", "Cast", $"Disconnected from {name}.");
    return Results.Ok();
});

// -------------------------------------------------------------
// REST API: Action Execution
// -------------------------------------------------------------
app.MapPost("/api/actions/execute", async (ActionStep action, IPlatformService platform, ILogService logSvc) =>
{
    logSvc.Log("INFO", "Action", $"Executing {action.Type}: {action.Data ?? (action.Keys != null ? string.Join("+", action.Keys) : "")}");
    await platform.ExecuteActionAsync(action.Type, action.Data, action.ExtraData, action.Keys, action.DurationMs);
    return Results.Ok(new { success = true });
});

app.MapPost("/api/items/{id}/tap", async (string id, List<ActionStep> actions, IPlatformService platform, ILogService logSvc) =>
{
    logSvc.Log("INFO", "Touch", $"Button tapped (ID: {id}), running {actions.Count} action(s)");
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
        var logSvc = context.RequestServices.GetRequiredService<ILogService>();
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
                                    logSvc.Log("INFO", "Touch WS", $"Touch event received over WebSocket: {actions.Count} actions");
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
                        logSvc.Log("ERROR", "WS", $"Parse error: {ex.Message}");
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
