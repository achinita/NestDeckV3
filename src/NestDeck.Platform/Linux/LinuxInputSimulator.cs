using System.Diagnostics;

namespace NestDeck.Platform.Linux;

public class LinuxInputSimulator : IInputSimulator
{
    public async Task SendHotkeyAsync(IEnumerable<string> keys)
    {
        var keyList = keys.ToList();
        if (keyList.Count == 0) return;

        // Convert to xdotool key combo e.g. "ctrl+alt+t"
        var parts = new List<string>();
        foreach (var k in keyList)
        {
            var lower = k.ToLowerInvariant();
            if (lower is "ctrl" or "control") parts.Add("ctrl");
            else if (lower is "alt") parts.Add("alt");
            else if (lower is "shift") parts.Add("shift");
            else if (lower is "win" or "super") parts.Add("super");
            else parts.Add(k.ToLowerInvariant());
        }

        string combo = string.Join("+", parts);

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "xdotool",
                Arguments = $"key {combo}",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc != null) await proc.WaitForExitAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[LinuxInputSimulator Error] {ex.Message} (ensure xdotool is installed on Linux)");
        }
    }

    public Task SendTextAsync(string text)
    {
        return Task.CompletedTask;
    }
}
