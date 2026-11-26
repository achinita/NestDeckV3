using NestDeck.Core.Models;
using NestDeck.Core.Storage;
using Xunit;

namespace NestDeck.Tests;

public class StorageTests
{
    [Fact]
    public async Task Storage_SavesAndRetrievesDeck()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "nestdeck_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new LocalJsonDeckStorage(tempDir);
            var deck = new Deck
            {
                Metadata = new DeckMetadata
                {
                    Name = "Test Unit Deck"
                }
            };

            var saved = await storage.SaveDeckAsync(deck);
            Assert.False(string.IsNullOrEmpty(saved.Metadata.Id));

            var loaded = await storage.GetDeckByIdAsync(saved.Metadata.Id);
            Assert.NotNull(loaded);
            Assert.Equal("Test Unit Deck", loaded.Metadata.Name);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }
}
