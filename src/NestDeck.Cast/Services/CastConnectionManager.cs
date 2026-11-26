using NestDeck.Cast.Models;

namespace NestDeck.Cast.Services;

public interface ICastConnectionManager
{
    bool IsConnected { get; }
    CastDevice? ActiveDevice { get; }
    Task<bool> ConnectAsync(CastDevice device);
    Task DisconnectAsync();
}

public class CastConnectionManager : ICastConnectionManager
{
    public bool IsConnected { get; private set; }
    public CastDevice? ActiveDevice { get; private set; }

    public Task<bool> ConnectAsync(CastDevice device)
    {
        ActiveDevice = device;
        IsConnected = true;
        Console.WriteLine($"[Cast Manager] Connected to {device.Name} ({device.IpAddress}:{device.Port})");
        return Task.FromResult(true);
    }

    public Task DisconnectAsync()
    {
        if (ActiveDevice != null)
        {
            Console.WriteLine($"[Cast Manager] Disconnected from {ActiveDevice.Name}");
        }
        ActiveDevice = null;
        IsConnected = false;
        return Task.CompletedTask;
    }
}
