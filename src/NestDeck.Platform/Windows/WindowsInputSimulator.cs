using System.Runtime.InteropServices;

namespace NestDeck.Platform.Windows;

public class WindowsInputSimulator : IInputSimulator
{
    private const int INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUT
    {
        [FieldOffset(0)]
        public int type;
        [FieldOffset(8)]
        public KEYBDINPUT ki;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private static readonly Dictionary<string, ushort> KeyMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Ctrl", 0x11 },
        { "Control", 0x11 },
        { "LCtrl", 0xA2 },
        { "RCtrl", 0xA3 },
        { "Shift", 0x10 },
        { "LShift", 0xA0 },
        { "RShift", 0xA1 },
        { "Alt", 0x12 },
        { "LAlt", 0xA4 },
        { "RAlt", 0xA5 },
        { "Win", 0x5B },
        { "Windows", 0x5B },
        { "LWin", 0x5B },
        { "RWin", 0x5C },
        { "Enter", 0x0D },
        { "Return", 0x0D },
        { "Escape", 0x1B },
        { "Esc", 0x1B },
        { "Space", 0x20 },
        { "Tab", 0x09 },
        { "Backspace", 0x08 },
        { "Delete", 0x2E },
        { "Insert", 0x2D },
        { "Home", 0x24 },
        { "End", 0x23 },
        { "PageUp", 0x21 },
        { "PageDown", 0x22 },
        { "Up", 0x26 },
        { "Down", 0x28 },
        { "Left", 0x25 },
        { "Right", 0x27 },
        { "CapsLock", 0x14 },
        { "PrintScreen", 0x2C },

        // Media Keys
        { "VolumeMute", 0xAD },
        { "VolumeDown", 0xAE },
        { "VolumeUp", 0xAF },
        { "MediaNextTrack", 0xB0 },
        { "MediaPrevTrack", 0xB1 },
        { "MediaStop", 0xB2 },
        { "MediaPlayPause", 0xB3 }
    };

    static WindowsInputSimulator()
    {
        // 0-9
        for (int i = 0; i <= 9; i++)
        {
            KeyMap[i.ToString()] = (ushort)(0x30 + i);
        }

        // A-Z
        for (char c = 'A'; c <= 'Z'; c++)
        {
            KeyMap[c.ToString()] = (ushort)c;
        }

        // F1-F24
        for (int i = 1; i <= 24; i++)
        {
            KeyMap[$"F{i}"] = (ushort)(0x6F + i);
        }
    }

    public Task SendHotkeyAsync(IEnumerable<string> keys)
    {
        var keyList = keys.ToList();
        if (keyList.Count == 0) return Task.CompletedTask;

        var vks = new List<ushort>();
        foreach (var k in keyList)
        {
            if (KeyMap.TryGetValue(k.Trim(), out var vk))
            {
                vks.Add(vk);
            }
        }

        if (vks.Count == 0) return Task.CompletedTask;

        var inputSize = Marshal.SizeOf<INPUT>();
        var inputs = new List<INPUT>();

        // Key Downs (in order)
        foreach (var vk in vks)
        {
            inputs.Add(new INPUT
            {
                type = INPUT_KEYBOARD,
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    dwFlags = IsExtendedKey(vk) ? KEYEVENTF_EXTENDEDKEY : 0
                }
            });
        }

        // Key Ups (in reverse order)
        for (int i = vks.Count - 1; i >= 0; i--)
        {
            var vk = vks[i];
            inputs.Add(new INPUT
            {
                type = INPUT_KEYBOARD,
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    dwFlags = (IsExtendedKey(vk) ? KEYEVENTF_EXTENDEDKEY : 0) | KEYEVENTF_KEYUP
                }
            });
        }

        SendInput((uint)inputs.Count, inputs.ToArray(), inputSize);
        return Task.CompletedTask;
    }

    public Task SendTextAsync(string text)
    {
        // Reserved for text simulation
        return Task.CompletedTask;
    }

    private static bool IsExtendedKey(ushort vk)
    {
        return vk is 0xAD or 0xAE or 0xAF or 0xB0 or 0xB1 or 0xB2 or 0xB3 or 0x24 or 0x23 or 0x21 or 0x22 or 0x26 or 0x28 or 0x25 or 0x27 or 0x2D or 0x2E;
    }
}
