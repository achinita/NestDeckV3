using System.Text.Json.Serialization;

namespace NestDeck.Core.Models;

public class V2Action
{
    [JsonPropertyName("ActionType")]
    public string ActionType { get; set; } = string.Empty;

    [JsonPropertyName("Data")]
    public string? Data { get; set; }

    [JsonPropertyName("ExtraData")]
    public string? ExtraData { get; set; }
}

public class V2Button
{
    [JsonPropertyName("Title")]
    public string? Title { get; set; }

    [JsonPropertyName("Subtitle")]
    public string? Subtitle { get; set; }

    [JsonPropertyName("Icon")]
    public string? Icon { get; set; }

    [JsonPropertyName("Col")]
    public int Col { get; set; }

    [JsonPropertyName("Row")]
    public int Row { get; set; }

    [JsonPropertyName("Actions")]
    public List<V2Action> Actions { get; set; } = new();
}

public class V2DeckExport
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Buttons")]
    public List<V2Button> Buttons { get; set; } = new();
}
