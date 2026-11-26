namespace NestDeck.Cast.Models;

public class CastDevice
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = "Google Nest Hub";
    public string Model { get; set; } = "Google Nest Hub";
    public string IpAddress { get; set; } = string.Empty;
    public int Port { get; set; } = 8009;
    public DateTime LastSeen { get; set; } = DateTime.UtcNow;

    public override string ToString() => $"{Name} ({Model}) - {IpAddress}:{Port}";
}
