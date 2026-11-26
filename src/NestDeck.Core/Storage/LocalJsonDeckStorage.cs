using System.Text.Json;
using NestDeck.Core.Models;

namespace NestDeck.Core.Storage;

public interface IDeckStorage
{
    Task<List<Deck>> GetAllDecksAsync();
    Task<Deck?> GetDeckByIdAsync(string id);
    Task<Deck> SaveDeckAsync(Deck deck);
    Task<bool> DeleteDeckAsync(string id);
    Task EnsureDefaultDeckExistsAsync();
}

public class LocalJsonDeckStorage : IDeckStorage
{
    private readonly string _storageDir;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public LocalJsonDeckStorage(string? customPath = null)
    {
        if (!string.IsNullOrWhiteSpace(customPath))
        {
            _storageDir = customPath;
        }
        else
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            _storageDir = Path.Combine(home, ".nestdeck", "decks");
        }

        Directory.CreateDirectory(_storageDir);
    }

    public async Task<List<Deck>> GetAllDecksAsync()
    {
        await EnsureDefaultDeckExistsAsync();
        var files = Directory.GetFiles(_storageDir, "*.json");
        var list = new List<Deck>();

        foreach (var file in files)
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var deck = JsonSerializer.Deserialize<Deck>(json, JsonOptions);
                if (deck != null) list.Add(deck);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Storage Error] Could not read deck {file}: {ex.Message}");
            }
        }

        return list;
    }

    public async Task<Deck?> GetDeckByIdAsync(string id)
    {
        var file = Path.Combine(_storageDir, $"{id}.json");
        if (!File.Exists(file)) return null;

        try
        {
            var json = await File.ReadAllTextAsync(file);
            return JsonSerializer.Deserialize<Deck>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public async Task<Deck> SaveDeckAsync(Deck deck)
    {
        if (string.IsNullOrWhiteSpace(deck.Metadata.Id))
        {
            deck.Metadata.Id = Guid.NewGuid().ToString("N");
        }

        deck.Metadata.UpdatedAt = DateTime.UtcNow;
        var file = Path.Combine(_storageDir, $"{deck.Metadata.Id}.json");
        var json = JsonSerializer.Serialize(deck, JsonOptions);
        await File.WriteAllTextAsync(file, json);
        return deck;
    }

    public Task<bool> DeleteDeckAsync(string id)
    {
        var file = Path.Combine(_storageDir, $"{id}.json");
        if (File.Exists(file))
        {
            File.Delete(file);
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    public async Task EnsureDefaultDeckExistsAsync()
    {
        var files = Directory.GetFiles(_storageDir, "*.json");
        if (files.Length > 0) return;

        // Create Default Starter Deck
        var defaultDeck = CreateDefaultStarterDeck();
        await SaveDeckAsync(defaultDeck);
    }

    public static Deck CreateDefaultStarterDeck()
    {
        var deck = new Deck
        {
            Metadata = new DeckMetadata
            {
                Id = "default-deck",
                Name = "Quick Controls",
                Description = "Default NestDeck V3 Starter Deck",
                Author = "NestDeck"
            },
            Settings = new DeckSettings
            {
                Grid = new GridConfig { Columns = 5, Rows = 3, Gap = 12 }
            }
        };

        var page = new DeckPage
        {
            Id = "page-1",
            Title = "Main Controls",
            Items = new List<DeckItem>
            {
                // Row 0
                new()
                {
                    Position = new ItemPosition { Col = 0, Row = 0 },
                    Display = new ItemDisplay
                    {
                        Title = "Stream",
                        Subtitle = "OBS",
                        Icon = new ItemIcon { Type = "lucide", Name = "radio", Color = "#ef4444" },
                        BackgroundColor = "#271010"
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "obs", Data = "toggle_stream" }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 1, Row = 0 },
                    Display = new ItemDisplay
                    {
                        Title = "Record",
                        Subtitle = "OBS",
                        Icon = new ItemIcon { Type = "lucide", Name = "circle-dot", Color = "#f97316" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "obs", Data = "toggle_record" }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 2, Row = 0 },
                    Display = new ItemDisplay
                    {
                        Title = "Mute Mic",
                        Subtitle = "Toggle",
                        Icon = new ItemIcon { Type = "lucide", Name = "mic-off", Color = "#eab308" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "Ctrl", "Shift", "M" } }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 3, Row = 0 },
                    Display = new ItemDisplay
                    {
                        Title = "Deafen",
                        Subtitle = "Discord",
                        Icon = new ItemIcon { Type = "lucide", Name = "headphones", Color = "#818cf8" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "Ctrl", "Shift", "D" } }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 4, Row = 0 },
                    Display = new ItemDisplay
                    {
                        Title = "Screenshot",
                        Subtitle = "Snip",
                        Icon = new ItemIcon { Type = "lucide", Name = "scissors", Color = "#38bdf8" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "Win", "Shift", "S" } }
                        }
                    }
                },

                // Row 1
                new()
                {
                    Position = new ItemPosition { Col = 0, Row = 1 },
                    Display = new ItemDisplay
                    {
                        Title = "Browser",
                        Subtitle = "Chrome",
                        Icon = new ItemIcon { Type = "lucide", Name = "globe", Color = "#4ade80" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "launch", Data = "https://google.com" }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 1, Row = 1 },
                    Display = new ItemDisplay
                    {
                        Title = "Play/Pause",
                        Subtitle = "Media",
                        Icon = new ItemIcon { Type = "lucide", Name = "play", Color = "#22d3ee" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "MediaPlayPause" } }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 2, Row = 1 },
                    Display = new ItemDisplay
                    {
                        Title = "Next Track",
                        Subtitle = "Media",
                        Icon = new ItemIcon { Type = "lucide", Name = "skip-forward", Color = "#22d3ee" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "MediaNextTrack" } }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 3, Row = 1 },
                    Display = new ItemDisplay
                    {
                        Title = "Volume -",
                        Subtitle = "Down",
                        Icon = new ItemIcon { Type = "lucide", Name = "volume-1", Color = "#a78bfa" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "VolumeDown" } }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 4, Row = 1 },
                    Display = new ItemDisplay
                    {
                        Title = "Volume +",
                        Subtitle = "Up",
                        Icon = new ItemIcon { Type = "lucide", Name = "volume-2", Color = "#a78bfa" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "VolumeUp" } }
                        }
                    }
                },

                // Row 2
                new()
                {
                    Position = new ItemPosition { Col = 0, Row = 2 },
                    Display = new ItemDisplay
                    {
                        Title = "Terminal",
                        Subtitle = "CLI",
                        Icon = new ItemIcon { Type = "lucide", Name = "terminal", Color = "#f43f5e" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "launch", Data = "cmd.exe" }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 1, Row = 2 },
                    Display = new ItemDisplay
                    {
                        Title = "Lock PC",
                        Subtitle = "Security",
                        Icon = new ItemIcon { Type = "lucide", Name = "lock", Color = "#e11d48" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "Win", "L" } }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 2, Row = 2 },
                    Display = new ItemDisplay
                    {
                        Title = "Task Mgr",
                        Subtitle = "System",
                        Icon = new ItemIcon { Type = "lucide", Name = "activity", Color = "#fb923c" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "Ctrl", "Shift", "Escape" } }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 3, Row = 2 },
                    Display = new ItemDisplay
                    {
                        Title = "Editor",
                        Subtitle = "Web",
                        Icon = new ItemIcon { Type = "lucide", Name = "sliders", Color = "#6366f1" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "launch", Data = "http://127.0.0.1:5200/editor" }
                        }
                    }
                },
                new()
                {
                    Position = new ItemPosition { Col = 4, Row = 2 },
                    Display = new ItemDisplay
                    {
                        Title = "Mute Master",
                        Subtitle = "Audio",
                        Icon = new ItemIcon { Type = "lucide", Name = "volume-x", Color = "#ef4444" }
                    },
                    Triggers = new ItemTriggers
                    {
                        OnTap = new List<ActionStep>
                        {
                            new() { Type = "hotkey", Keys = new List<string> { "VolumeMute" } }
                        }
                    }
                }
            }
        };

        deck.Pages.Add(page);
        return deck;
    }
}
