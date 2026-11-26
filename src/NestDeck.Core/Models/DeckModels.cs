using System.Text.Json.Serialization;

namespace NestDeck.Core.Models;

public class Deck
{
    [JsonPropertyName("schemaVersion")]
    public string SchemaVersion { get; set; } = "3.0.0";

    [JsonPropertyName("metadata")]
    public DeckMetadata Metadata { get; set; } = new();

    [JsonPropertyName("settings")]
    public DeckSettings Settings { get; set; } = new();

    [JsonPropertyName("pages")]
    public List<DeckPage> Pages { get; set; } = new();
}

public class DeckMetadata
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("name")]
    public string Name { get; set; } = "New Deck";

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("author")]
    public string Author { get; set; } = "LocalUser";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0.0";

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class DeckSettings
{
    [JsonPropertyName("grid")]
    public GridConfig Grid { get; set; } = new();

    [JsonPropertyName("theme")]
    public ThemeConfig Theme { get; set; } = new();

    [JsonPropertyName("gestures")]
    public GesturesConfig Gestures { get; set; } = new();
}

public class GridConfig
{
    [JsonPropertyName("columns")]
    public int Columns { get; set; } = 5;

    [JsonPropertyName("rows")]
    public int Rows { get; set; } = 3;

    [JsonPropertyName("gap")]
    public int Gap { get; set; } = 12;
}

public class ThemeConfig
{
    [JsonPropertyName("backgroundColor")]
    public string BackgroundColor { get; set; } = "#121214";

    [JsonPropertyName("accentColor")]
    public string AccentColor { get; set; } = "#6366f1";

    [JsonPropertyName("fontFamily")]
    public string FontFamily { get; set; } = "Inter, sans-serif";

    [JsonPropertyName("buttonCornerRadius")]
    public int ButtonCornerRadius { get; set; } = 14;
}

public class GesturesConfig
{
    [JsonPropertyName("swipeUp")]
    public string? SwipeUp { get; set; } = "open_volume_mixer";

    [JsonPropertyName("swipeDown")]
    public string? SwipeDown { get; set; } = "open_deck_selector";

    [JsonPropertyName("swipeLeft")]
    public string? SwipeLeft { get; set; } = "next_page";

    [JsonPropertyName("swipeRight")]
    public string? SwipeRight { get; set; } = "prev_page";
}

public class DeckPage
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("title")]
    public string Title { get; set; } = "Page 1";

    [JsonPropertyName("items")]
    public List<DeckItem> Items { get; set; } = new();
}

public class DeckItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("type")]
    public string Type { get; set; } = "button"; // button, slider, widget

    [JsonPropertyName("position")]
    public ItemPosition Position { get; set; } = new();

    [JsonPropertyName("display")]
    public ItemDisplay Display { get; set; } = new();

    [JsonPropertyName("triggers")]
    public ItemTriggers Triggers { get; set; } = new();

    [JsonPropertyName("widgetConfig")]
    public Dictionary<string, object>? WidgetConfig { get; set; }

    [JsonPropertyName("sliderConfig")]
    public Dictionary<string, object>? SliderConfig { get; set; }
}

public class ItemPosition
{
    [JsonPropertyName("col")]
    public int Col { get; set; }

    [JsonPropertyName("row")]
    public int Row { get; set; }

    [JsonPropertyName("colSpan")]
    public int ColSpan { get; set; } = 1;

    [JsonPropertyName("rowSpan")]
    public int RowSpan { get; set; } = 1;
}

public class ItemDisplay
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("subtitle")]
    public string Subtitle { get; set; } = string.Empty;

    [JsonPropertyName("icon")]
    public ItemIcon? Icon { get; set; }

    [JsonPropertyName("backgroundColor")]
    public string BackgroundColor { get; set; } = "#1e1e24";

    [JsonPropertyName("activeBackgroundColor")]
    public string? ActiveBackgroundColor { get; set; }

    [JsonPropertyName("badgeBinding")]
    public string? BadgeBinding { get; set; }
}

public class ItemIcon
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "lucide"; // lucide, svg, image

    [JsonPropertyName("name")]
    public string Name { get; set; } = "circle";

    [JsonPropertyName("color")]
    public string Color { get; set; } = "#ffffff";

    [JsonPropertyName("activeColor")]
    public string? ActiveColor { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }
}

public class ItemTriggers
{
    [JsonPropertyName("onTap")]
    public List<ActionStep> OnTap { get; set; } = new();

    [JsonPropertyName("onLongPress")]
    public List<ActionStep>? OnLongPress { get; set; }
}

public class ActionStep
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "hotkey"; // hotkey, launch, url, delay, sound, obs, deck_page, volume

    [JsonPropertyName("data")]
    public string? Data { get; set; }

    [JsonPropertyName("extraData")]
    public string? ExtraData { get; set; }

    [JsonPropertyName("keys")]
    public List<string>? Keys { get; set; }

    [JsonPropertyName("durationMs")]
    public int? DurationMs { get; set; }

    [JsonPropertyName("target")]
    public string? Target { get; set; }
}
