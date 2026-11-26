using NestDeck.Core.Models;
using NestDeck.Core.Services;
using Xunit;

namespace NestDeck.Tests;

public class MigrationTests
{
    [Fact]
    public void ConvertV2Keystroke_MapsVirtualKeysCorrectly()
    {
        // VK 17 = Ctrl, VK 16 = Shift, VK 77 = M
        var v2Action = new V2Action
        {
            ActionType = "SendKeystroke",
            Data = "77",
            ExtraData = "17,16"
        };

        var step = V2MigrationService.ConvertV2Action(v2Action);

        Assert.Equal("hotkey", step.Type);
        Assert.NotNull(step.Keys);
        Assert.Contains("Ctrl", step.Keys);
        Assert.Contains("Shift", step.Keys);
        Assert.Contains("M", step.Keys);
    }

    [Fact]
    public void ConvertV2Deck_ProducesValidV3Deck()
    {
        var v2Deck = new V2DeckExport
        {
            Name = "My Streaming Deck",
            Buttons = new List<V2Button>
            {
                new()
                {
                    Title = "Mute Discord",
                    Subtitle = "Audio",
                    Icon = "mic",
                    Col = 1,
                    Row = 1,
                    Actions = new List<V2Action>
                    {
                        new()
                        {
                            ActionType = "SendKeystroke",
                            Data = "68", // D
                            ExtraData = "17,16" // Ctrl, Shift
                        }
                    }
                }
            }
        };

        var deck = V2MigrationService.ConvertV2Deck(v2Deck);

        Assert.Equal("My Streaming Deck", deck.Metadata.Name);
        Assert.Single(deck.Pages);
        Assert.Single(deck.Pages[0].Items);

        var item = deck.Pages[0].Items[0];
        Assert.Equal("Mute Discord", item.Display.Title);
        Assert.Equal("mic", item.Display.Icon?.Name);
        Assert.Single(item.Triggers.OnTap);
        Assert.Equal("hotkey", item.Triggers.OnTap[0].Type);
    }
}
