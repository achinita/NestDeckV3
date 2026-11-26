using System.Diagnostics;
using System.Runtime.InteropServices;
using NestDeck.Platform.Linux;
using NestDeck.Platform.Mac;
using NestDeck.Platform.Windows;

namespace NestDeck.Platform;

public class PlatformService : IPlatformService
{
    private readonly IInputSimulator _inputSimulator;

    public string PlatformName { get; }

    public PlatformService()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            PlatformName = "Windows";
            _inputSimulator = new WindowsInputSimulator();
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            PlatformName = "macOS";
            _inputSimulator = new MacInputSimulator();
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            PlatformName = "Linux";
            _inputSimulator = new LinuxInputSimulator();
        }
        else
        {
            PlatformName = "Unknown";
            _inputSimulator = new WindowsInputSimulator();
        }
    }

    public async Task ExecuteActionAsync(string type, string? data, string? extraData, IEnumerable<string>? keys, int? durationMs)
    {
        switch (type.ToLowerInvariant())
        {
            case "hotkey":
                if (keys != null)
                {
                    await SendHotkeyAsync(keys);
                }
                break;

            case "launch":
            case "url":
                if (!string.IsNullOrWhiteSpace(data))
                {
                    await OpenUrlOrAppAsync(data, extraData);
                }
                break;

            case "delay":
                int waitMs = durationMs ?? 200;
                await Task.Delay(waitMs);
                break;

            case "sound":
                await PlaySoundAsync(data);
                break;

            case "obs":
                Console.WriteLine($"[OBS Action] Command: {data}, Extra: {extraData}");
                break;

            default:
                Console.WriteLine($"[Action] Unhandled action type: {type}");
                break;
        }
    }

    public Task OpenUrlOrAppAsync(string target, string? arguments = null)
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var psi = new ProcessStartInfo
                {
                    FileName = target,
                    Arguments = arguments ?? string.Empty,
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                var args = string.IsNullOrWhiteSpace(arguments) ? $"\"{target}\"" : $"\"{target}\" --args {arguments}";
                Process.Start("open", args);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                var args = string.IsNullOrWhiteSpace(arguments) ? $"\"{target}\"" : $"\"{target}\" {arguments}";
                Process.Start("xdg-open", args);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Platform Open Error] Failed to open {target}: {ex.Message}");
        }

        return Task.CompletedTask;
    }

    public Task SendHotkeyAsync(IEnumerable<string> keys)
    {
        return _inputSimulator.SendHotkeyAsync(keys);
    }

    public Task PlaySoundAsync(string? soundNameOrPath)
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Console.Beep(800, 100);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Sound Error] {ex.Message}");
        }

        return Task.CompletedTask;
    }
}
