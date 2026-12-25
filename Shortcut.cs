using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class Shortcut
{
    // INPUT is 40 bytes on x64, including the full native union.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    internal struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public ushort Code;
        [FieldOffset(10)] public ushort Scan;
        [FieldOffset(12)] public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern uint SendInput(uint count, Input[] events, int size);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mode);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    // Windows uses VK_RETURN for both Enter keys. Preserve the extended bit.
    internal const Keys NumpadEnter = (Keys)0x100d;

    internal static Keys FromMessage(int code, long flags)
    {
        bool extended = (flags & 0x1000000) != 0;
        switch ((Keys)code)
        {
            case Keys.Return: return extended ? NumpadEnter : Keys.Return;
            case Keys.ShiftKey: return ((flags >> 16) & 255) == 54 ? Keys.RShiftKey : Keys.LShiftKey;
            case Keys.ControlKey: return extended ? Keys.RControlKey : Keys.LControlKey;
            case Keys.Menu: return extended ? Keys.RMenu : Keys.LMenu;
            default: return (Keys)code;
        }
    }

    internal static IEnumerable<Keys> Choices()
    {
        var all = Enum.GetValues(typeof(Keys)).Cast<Keys>().Concat(new[] { NumpadEnter });
        return all.Where(Valid).Distinct().OrderBy(k => {
            if (k >= Keys.A && k <= Keys.Z) return 0;
            if (k >= Keys.D0 && k <= Keys.D9) return 1;
            if (k >= Keys.F1 && k <= Keys.F13) return 2;
            if (k == NumpadEnter || (k >= Keys.NumPad0 && k <= Keys.Divide)) return 3;
            return 4;
        }).ThenBy(k => k >= Keys.F1 && k <= Keys.F13 ? ((int)k).ToString("D3") : Name(k));
    }

    internal static bool Valid(Keys key)
    {
        if (key == NumpadEnter) return true;
        if (key >= Keys.F14 && key <= Keys.F24) return false;
        return (int)key >= 8 && (int)key < 255 && key != Keys.Packet &&
            key != Keys.ProcessKey && Enum.IsDefined(typeof(Keys), key);
    }

    // A saved setting is one chord, never an arbitrary sequence or numeric enum.
    internal const int MaxKeys = 8;
    private const int MaxBytes = 512;

    internal static Keys[] Load(string path)
    {
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (stream.Length > MaxBytes) return null;
            using (var reader = new StreamReader(stream))
            {
                var buffer = new char[MaxBytes + 1];
                int length = reader.ReadBlock(buffer, 0, buffer.Length);
                return Parse(new string(buffer, 0, length));
            }
        }
    }

    internal static Keys[] Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxBytes) return null;
        var keys = new List<Keys>();
        foreach (string part in text.Trim().Split('+'))
        {
            if (keys.Count >= MaxKeys) return null;
            Keys key;
            string token = part.Trim();
            if (token == "NumpadEnter") key = NumpadEnter;
            else if (!Enum.IsDefined(typeof(Keys), token) || !Enum.TryParse(token, out key))
                return null;
            if (!Valid(key) || keys.Contains(key)) return null;
            keys.Add(key);
        }
        return keys.ToArray();
    }

    private static bool ValidChord(Keys[] keys)
    {
        return keys != null && keys.Length > 0 && keys.Length <= MaxKeys &&
            keys.All(Valid) && keys.Distinct().Count() == keys.Length;
    }
    internal static string Serialize(IEnumerable<Keys> keys)
    {
        return string.Join("+", keys.Select(k => k == NumpadEnter ? "NumpadEnter" : k.ToString()));
    }

    internal static string Display(IEnumerable<Keys> keys)
    {
        return string.Join(" + ", keys.Select(Name));
    }

    internal static string Name(Keys key)
    {
        switch (key)
        {
            case Keys.ControlKey: return "Ctrl";
            case Keys.Menu: return "Alt";
            case Keys.ShiftKey: return "Shift";
            case Keys.LControlKey: return "Left Ctrl";
            case Keys.RControlKey: return "Right Ctrl";
            case Keys.LShiftKey: return "Left Shift";
            case Keys.RShiftKey: return "Right Shift";
            case Keys.LMenu: return "Left Alt";
            case Keys.RMenu: return "Right Alt";
            case Keys.LWin: return "Left Win";
            case Keys.RWin: return "Right Win";
            case Keys.Return: return "Enter";
            case Keys.Apps: return "Menu";
            case Keys.Back: return "Backspace";
            case Keys.Capital: return "Caps Lock";
            case Keys.PageUp: return "Page Up";
            case Keys.PageDown: return "Page Down";
            case Keys.PrintScreen: return "Print Screen";
            case Keys.Scroll: return "Scroll Lock";
            case Keys.NumLock: return "Num Lock";
            case NumpadEnter: return "Numpad Enter";
            case Keys.Add: return "Numpad +";
            case Keys.Subtract: return "Numpad -";
            case Keys.Multiply: return "Numpad *";
            case Keys.Divide: return "Numpad /";
            case Keys.Decimal: return "Numpad Decimal";
            case Keys.Separator: return "Numpad Separator";
            case Keys.Oem1: return "Semicolon (;)";
            case Keys.Oem2: return "Slash (/)";
            case Keys.Oem3: return "Grave / Tilde";
            case Keys.Oem4: return "Left bracket ([)";
            case Keys.Oem5: return @"Backslash (\)";
            case Keys.Oem6: return "Right bracket (])";
            case Keys.Oem7: return "Apostrophe (')";
            case Keys.Oem102: return "ISO extra key";
            case Keys.Oemcomma: return "Comma (,)";
            case Keys.OemPeriod: return "Period (.)";
            case Keys.OemMinus: return "Minus (-)";
            case Keys.Oemplus: return "Equals (= / +)";
            default:
                if (key >= Keys.D0 && key <= Keys.D9) return ((int)key - (int)Keys.D0).ToString();
                if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                    return "Numpad " + ((int)key - (int)Keys.NumPad0);
                return System.Text.RegularExpressions.Regex.Replace(key.ToString(), "([a-z])([A-Z])", "$1 $2");
        }
    }

    private static Keys VirtualKey(Keys key)
    {
        return key == NumpadEnter ? Keys.Return : key;
    }
    private static bool Extended(Keys key, uint scan)
    {
        switch (key)
        {
            case NumpadEnter:
            case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
            case Keys.Home: case Keys.End: case Keys.PageUp: case Keys.PageDown:
            case Keys.Insert: case Keys.Delete: case Keys.Divide: case Keys.NumLock:
            case Keys.RControlKey: case Keys.RMenu: case Keys.PrintScreen:
            case Keys.LWin: case Keys.RWin: case Keys.Apps:
                return true;
            default:
                return ((scan >> 8) & 255) == 0xe0;
        }
    }

    internal static Input[] Build(Keys[] keys)
    {
        if (!ValidChord(keys)) return new Input[0];
        var events = new Input[keys.Length * 2];
        for (int i = 0; i < keys.Length; ++i)
        {
            Keys vk = VirtualKey(keys[i]);
            uint scan = MapVirtualKey((uint)vk, 4);
            var item = new Input {
                Type = 1, Code = (ushort)vk, Scan = (ushort)(scan & 255),
                Flags = Extended(keys[i], scan) ? 1u : 0u
            };
            events[i] = item;
            item.Flags |= 2;
            events[events.Length - 1 - i] = item;
        }
        return events;
    }

    internal static bool CanSend(Keys[] keys, Func<Keys, bool> isDown)
    {
        // An extra modifier can turn a harmless key into a different command.
        // Skipping the whole chord also avoids releasing a physically held key.
        var modifiers = new[] { Keys.ControlKey, Keys.Menu, Keys.ShiftKey, Keys.LWin, Keys.RWin };
        return ValidChord(keys) && !modifiers.Any(isDown) && !keys.Select(VirtualKey).Any(isDown);
    }

    internal static bool Send(Keys[] keys)
    {
        if (!CanSend(keys, key => GetAsyncKeyState((int)key) < 0)) return false;
        var events = Build(keys);
        uint sent = SendInput((uint)events.Length, events, 40);
        if (sent == events.Length) return true;
        if (sent > 0)
        {
            int held = Math.Min((int)sent, events.Length - (int)sent);
            var releases = events.Skip(events.Length - held).ToArray();
            SendInput((uint)held, releases, 40);
        }
        return false;
    }
}

// One overlapping chord. Ignore auto-repeat and finish on the last key-up.
internal sealed class Recorder
{
    private readonly HashSet<Keys> held = new HashSet<Keys>();
    internal readonly List<Keys> Chord = new List<Keys>();

    internal bool Rejected { get; private set; }

    internal bool Feed(Keys key, bool down)
    {
        if (Rejected) return false;
        if (!Shortcut.Valid(key) || (Chord.Count >= Shortcut.MaxKeys && !Chord.Contains(key)))
        {
            if (down) { Rejected = true; Chord.Clear(); held.Clear(); }
            return false;
        }
        if (down)
        {
            held.Add(key);
            if (!Chord.Contains(key)) Chord.Add(key);
            return false;
        }
        return held.Remove(key) && held.Count == 0;
    }
}
