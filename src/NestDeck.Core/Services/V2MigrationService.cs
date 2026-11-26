using NestDeck.Core.Models;

namespace NestDeck.Core.Services;

public class V2MigrationService
{
    private static readonly Dictionary<int, string> WinVkMap = new()
    {
        { 8, "Backspace" },
        { 9, "Tab" },
        { 13, "Enter" },
        { 16, "Shift" },
        { 17, "Ctrl" },
        { 18, "Alt" },
        { 19, "Pause" },
        { 20, "CapsLock" },
        { 27, "Escape" },
        { 32, "Space" },
        { 33, "PageUp" },
        { 34, "PageDown" },
        { 35, "End" },
        { 36, "Home" },
        { 37, "Left" },
        { 38, "Up" },
        { 39, "Right" },
        { 40, "Down" },
        { 44, "PrintScreen" },
        { 45, "Insert" },
        { 46, "Delete" },
        { 91, "Win" },
        { 92, "Win" },
        { 93, "ContextMenu" }
    };

    static V2MigrationService()
    {
        // 0-9
        for (int i = 48; i <= 57; i++) WinVkMap[i] = ((char)i).ToString();
        // A-Z
        for (int i = 65; i <= 90; i++) WinVkMap[i] = ((char)i).ToString();
        // F1-F12
        for (int i = 112; i <= 123; i++) WinVkMap[i] = $"F{i - 111}";
    }

    public static string ConvertVkCode(int vk)
    {
        return WinVkMap.TryGetValue(vk, out var name) ? name : $"VK_{vk}";
    }

    public static ActionStep ConvertV2Action(V2Action v2)
    {
        var step = new ActionStep();

        switch (v2.ActionType?.Trim())
        {
            case "SendKeystroke":
                step.Type = "hotkey";
                var keys = new List<string>();

                // Parse Modifiers from ExtraData
                if (!string.IsNullOrWhiteSpace(v2.ExtraData))
                {
                    foreach (var part in v2.ExtraData.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (int.TryParse(part.Trim(), out int vk))
                        {
                            keys.Add(ConvertVkCode(vk));
                        }
                    }
                }

                // Parse Keys from Data
                if (!string.IsNullOrWhiteSpace(v2.Data))
                {
                    foreach (var part in v2.Data.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (int.TryParse(part.Trim(), out int vk))
                        {
                            keys.Add(ConvertVkCode(vk));
                        }
                    }
                }

                step.Keys = keys.Distinct().ToList();
                break;

            case "ActivateProcess":
                step.Type = "launch";
                step.Data = v2.Data;
                step.Target = "process";
                break;

            case "Run":
                step.Type = "launch";
                step.Data = v2.Data;
                step.ExtraData = v2.ExtraData;
                break;

            case "Wait":
                step.Type = "delay";
                if (int.TryParse(v2.Data, out int ms)) step.DurationMs = ms;
                else step.DurationMs = 200;
                break;

            case "playAudio":
            case "AudioPlay":
                step.Type = "sound";
                step.Data = v2.Data;
                break;

            case "OBSCommand":
                step.Type = "obs";
                step.Data = v2.Data;
                step.ExtraData = v2.ExtraData;
                break;

            case "Deck":
                step.Type = "deck_page";
                step.Data = v2.Data;
                break;

            default:
                step.Type = "unknown";
                step.Data = v2.Data;
                step.ExtraData = v2.ExtraData;
                break;
        }

        return step;
    }

    public static Deck ConvertV2Deck(V2DeckExport v2Deck)
    {
        var deck = new Deck
        {
            Metadata = new DeckMetadata
            {
                Name = v2Deck.Name ?? "Imported V2 Deck",
                Description = "Migrated automatically from NestDeck V2 format"
            }
        };

        var page = new DeckPage
        {
            Title = "Main"
        };

        foreach (var btn in v2Deck.Buttons)
        {
            var item = new DeckItem
            {
                Type = "button",
                Position = new ItemPosition
                {
                    Col = Math.Clamp(btn.Col, 0, 4),
                    Row = Math.Clamp(btn.Row, 0, 2),
                    ColSpan = 1,
                    RowSpan = 1
                },
                Display = new ItemDisplay
                {
                    Title = btn.Title ?? string.Empty,
                    Subtitle = btn.Subtitle ?? string.Empty,
                    Icon = new ItemIcon
                    {
                        Type = "lucide",
                        Name = MapV2Icon(btn.Icon)
                    }
                }
            };

            foreach (var act in btn.Actions)
            {
                item.Triggers.OnTap.Add(ConvertV2Action(act));
            }

            page.Items.Add(item);
        }

        deck.Pages.Add(page);
        return deck;
    }

    private static string MapV2Icon(string? v2Icon)
    {
        if (string.IsNullOrWhiteSpace(v2Icon)) return "square";
        var lower = v2Icon.ToLowerInvariant();
        if (lower.Contains("obs") || lower.Contains("stream")) return "radio";
        if (lower.Contains("mic") || lower.Contains("mute")) return "mic";
        if (lower.Contains("vol") || lower.Contains("audio") || lower.Contains("sound")) return "volume-2";
        if (lower.Contains("play") || lower.Contains("music")) return "play";
        if (lower.Contains("chrome") || lower.Contains("browser")) return "globe";
        if (lower.Contains("game") || lower.Contains("pad")) return "gamepad-2";
        if (lower.Contains("folder")) return "folder";
        return "square";
    }
}
