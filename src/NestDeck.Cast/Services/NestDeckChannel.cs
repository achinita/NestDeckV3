using Microsoft.Extensions.Logging;
using Sharpcaster.Channels;

namespace NestDeck.Cast.Services;

public class NestDeckChannel : ChromecastChannel
{
    public const string DefaultNamespace = "urn:x-cast:com.nest.deck";
    public const string V3Namespace = "urn:x-cast:com.nestdeck.v3";

    public event EventHandler<string>? MessageReceived;

    public NestDeckChannel(string channelNamespace = DefaultNamespace, ILogger? logger = null) 
        : base(channelNamespace, logger)
    {
    }

    public override void OnMessageReceived(string messagePayload, string type)
    {
        if (!string.IsNullOrWhiteSpace(messagePayload))
        {
            MessageReceived?.Invoke(this, messagePayload);
        }
    }

    public async Task SendJsonAsync(string json)
    {
        await SendAsync(json);
    }
}
