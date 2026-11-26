namespace NestDeck.Platform;

public interface IInputSimulator
{
    Task SendHotkeyAsync(IEnumerable<string> keys);
    Task SendTextAsync(string text);
}

public interface IPlatformService
{
    string PlatformName { get; }
    Task ExecuteActionAsync(string type, string? data, string? extraData, IEnumerable<string>? keys, int? durationMs);
    Task OpenUrlOrAppAsync(string target, string? arguments = null);
    Task SendHotkeyAsync(IEnumerable<string> keys);
    Task PlaySoundAsync(string? soundNameOrPath);
}
