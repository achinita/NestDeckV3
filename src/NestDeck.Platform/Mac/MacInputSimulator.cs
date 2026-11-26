using System.Diagnostics;

namespace NestDeck.Platform.Mac;

public class MacInputSimulator : IInputSimulator
{
    public async Task SendHotkeyAsync(IEnumerable<string> keys)
    {
        var keyList = keys.ToList();
        if (keyList.Count == 0) return;

        // Map keys to AppleScript keystroke syntax
        var modifiers = new List<string>();
        string? targetKey = null;

        foreach (var k in keyList)
        {
            var lower = k.ToLowerInvariant();
            if (lower is "cmd" or "command" or "win") modifiers.Add("command down");
            else if (lower is "ctrl" or "control") modifiers.Add("control down");
            else if (lower is "alt" or "option") modifiers.Add("option down");
            else if (lower is "shift") modifiers.Add("shift down");
            else targetKey = k;
        }

        if (targetKey == null) return;

        string modStr = modifiers.Count > 0 ? $" using {{{string.Join(", ", modifiers)}}}" : "";
        string script = $"tell application \"System Events\" to keystroke \"{targetKey.ToLowerInvariant()}\"{modStr}";

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "osascript",
                Arguments = $"-e '{script}'",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc != null) await proc.WaitForExitAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MacInputSimulator Error] {ex.Message}");
        }
    }

    public Task SendTextAsync(string text)
    {
        return Task.CompletedTask;
    }
}
