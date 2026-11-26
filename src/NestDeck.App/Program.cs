using System.Diagnostics;
using System.Runtime.InteropServices;

Console.WriteLine("==================================================================");
Console.WriteLine(" 🎛️  Starting NestDeck V3 Engine (Cross-Platform Local Controller)...");
Console.WriteLine("==================================================================");

// Launch the embedded Server process or start the Server entry point
var serverAssembly = typeof(NestDeck.Server.Services.WebSocketSessionManager).Assembly;
var entryPoint = serverAssembly.EntryPoint;

if (entryPoint != null)
{
    // Open default browser after a brief startup delay
    _ = Task.Run(async () =>
    {
        await Task.Delay(1200);
        try
        {
            var url = "http://localhost:5200/editor";
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                Process.Start("open", url);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                Process.Start("xdg-open", url);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Browser Launch] Note: {ex.Message}");
        }
    });

    entryPoint.Invoke(null, new object[] { args });
}
