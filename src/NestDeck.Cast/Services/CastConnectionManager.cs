using System.Reflection;
using Microsoft.Extensions.Logging;
using NestDeck.Cast.Models;
using Sharpcaster;
using Sharpcaster.Channels;
using Sharpcaster.Interfaces;
using Sharpcaster.Models;
using Sharpcaster.Models.Media;

namespace NestDeck.Cast.Services;

public interface ICastConnectionManager
{
    bool IsConnected { get; }
    CastDevice? ActiveDevice { get; }
    string? RunningAppId { get; }
    event EventHandler<string>? MessageReceived;
    event EventHandler? ConnectionStateChanged;
    Task<bool> ConnectAsync(CastDevice device, string appId = "1A79419F");
    Task DisconnectAsync();
    Task SendMessageAsync(string message);
}

public class CastConnectionManager : ICastConnectionManager
{
    private ChromecastClient? _client;
    private NestDeckChannel? _nestChannel;
    private readonly ILogger<CastConnectionManager>? _logger;

    public bool IsConnected { get; private set; }
    public CastDevice? ActiveDevice { get; private set; }
    public string? RunningAppId { get; private set; }

    public event EventHandler<string>? MessageReceived;
    public event EventHandler? ConnectionStateChanged;

    public CastConnectionManager(ILogger<CastConnectionManager>? logger = null)
    {
        _logger = logger;
    }

    public async Task<bool> ConnectAsync(CastDevice device, string appId = "1A79419F")
    {
        try
        {
            if (IsConnected)
            {
                await DisconnectAsync();
            }

            _logger?.LogInformation("Connecting to Google Cast device @ {Ip}:{Port}", device.IpAddress, device.Port);

            _client = new ChromecastClient();
            _client.Disconnected += OnClientDisconnected;

            // Register custom NestDeck channel
            _nestChannel = new NestDeckChannel();
            _nestChannel.MessageReceived += (sender, msg) => MessageReceived?.Invoke(this, msg);

            RegisterCustomChannel(_client, _nestChannel);

            var receiver = new ChromecastReceiver
            {
                DeviceUri = new Uri($"https://{device.IpAddress}:{device.Port}"),
                Name = device.Name,
                Port = device.Port,
                Model = device.Model
            };

            var connectResult = await _client.ConnectChromecast(receiver);
            _logger?.LogInformation("TLS Connection established to {Name}", device.Name);

            // Launch Application
            _logger?.LogInformation("Launching Google Cast Application '{AppId}' on {Name}...", appId, device.Name);
            var status = await _client.LaunchApplicationAsync(appId);

            ActiveDevice = device;
            IsConnected = true;
            RunningAppId = appId;

            // Keep alive with silent media stream
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(1000);
                    if (_client?.MediaChannel != null)
                    {
                        var media = new Media
                        {
                            ContentUrl = "https://nestdeck.base64.pt/assets/longsilence.mp3"
                        };
                        _ = _client.MediaChannel.LoadAsync(media);
                    }
                }
                catch
                {
                    // Ignore keep-alive failure
                }
            });

            ConnectionStateChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to connect to Cast device {Name}", device.Name);
            IsConnected = false;
            ActiveDevice = null;
            RunningAppId = null;
            ConnectionStateChanged?.Invoke(this, EventArgs.Empty);
            return false;
        }
    }

    public async Task DisconnectAsync()
    {
        try
        {
            if (_client != null)
            {
                await _client.DisconnectAsync();
                _client.Dispose();
                _client = null;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Error during Cast disconnect");
        }
        finally
        {
            IsConnected = false;
            ActiveDevice = null;
            RunningAppId = null;
            ConnectionStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public async Task SendMessageAsync(string message)
    {
        if (_nestChannel != null && IsConnected)
        {
            await _nestChannel.SendJsonAsync(message);
        }
    }

    private void OnClientDisconnected(object? sender, EventArgs e)
    {
        _logger?.LogWarning("Chromecast disconnected unexpectedly");
        IsConnected = false;
        ActiveDevice = null;
        RunningAppId = null;
        ConnectionStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private static void RegisterCustomChannel(ChromecastClient client, IChromecastChannel channel)
    {
        var prop = typeof(ChromecastClient).GetProperty("Channels", BindingFlags.NonPublic | BindingFlags.Instance);
        if (prop?.GetValue(client) is IEnumerable<IChromecastChannel> existing)
        {
            var list = existing.ToList();
            list.Add(channel);
            prop.SetValue(client, list);
        }
    }
}
