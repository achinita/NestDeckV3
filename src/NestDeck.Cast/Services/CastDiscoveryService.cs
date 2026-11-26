using System.Collections.Concurrent;
using System.Net;
using NestDeck.Cast.Models;
using Tmds.MDns;

namespace NestDeck.Cast.Services;

public interface ICastDiscoveryService
{
    event EventHandler<CastDevice>? DeviceDiscovered;
    IReadOnlyList<CastDevice> DiscoveredDevices { get; }
    void StartDiscovery();
    void StopDiscovery();
}

public class CastDiscoveryService : ICastDiscoveryService, IDisposable
{
    private readonly ServiceBrowser _serviceBrowser;
    private readonly ConcurrentDictionary<string, CastDevice> _devices = new();
    private bool _isDisposed;

    public event EventHandler<CastDevice>? DeviceDiscovered;
    public IReadOnlyList<CastDevice> DiscoveredDevices => _devices.Values.ToList();

    public CastDiscoveryService()
    {
        _serviceBrowser = new ServiceBrowser();
        _serviceBrowser.ServiceAdded += OnServiceAdded;
        _serviceBrowser.ServiceChanged += OnServiceChanged;
        _serviceBrowser.ServiceRemoved += OnServiceRemoved;
    }

    public void StartDiscovery()
    {
        try
        {
            _serviceBrowser.StartBrowse("_googlecast._tcp");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Cast Discovery Error] Failed to start mDNS browser: {ex.Message}");
        }
    }

    public void StopDiscovery()
    {
        try
        {
            _serviceBrowser.StopBrowse();
        }
        catch
        {
            // Ignore
        }
    }

    private void OnServiceAdded(object? sender, ServiceAnnouncementEventArgs e)
    {
        ProcessAnnouncement(e.Announcement);
    }

    private void OnServiceChanged(object? sender, ServiceAnnouncementEventArgs e)
    {
        ProcessAnnouncement(e.Announcement);
    }

    private void OnServiceRemoved(object? sender, ServiceAnnouncementEventArgs e)
    {
        var id = e.Announcement.Hostname;
        _devices.TryRemove(id, out _);
    }

    private void ProcessAnnouncement(ServiceAnnouncement announcement)
    {
        var ip = announcement.Addresses.FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.ToString();
        if (string.IsNullOrEmpty(ip)) return;

        var txtDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in announcement.Txt)
        {
            var parts = entry.Split('=', 2);
            if (parts.Length == 2)
            {
                txtDict[parts[0]] = parts[1];
            }
        }

        txtDict.TryGetValue("id", out var id);
        txtDict.TryGetValue("fn", out var friendlyName);
        txtDict.TryGetValue("md", out var model);

        id ??= announcement.Hostname;
        friendlyName ??= "Google Nest Hub";
        model ??= "Google Nest Hub";

        var device = new CastDevice
        {
            Id = id,
            Name = friendlyName,
            Model = model,
            IpAddress = ip,
            Port = announcement.Port,
            LastSeen = DateTime.UtcNow
        };

        _devices[device.Id] = device;
        DeviceDiscovered?.Invoke(this, device);
        Console.WriteLine($"[Cast Device Discovered] {device}");
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        StopDiscovery();
    }
}
