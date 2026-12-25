using System;
using System.Collections.Generic;
using System.Linq;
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

    internal static bool Valid(Keys key)
    {
        return (int)key >= 8 && (int)key < 255 && key != Keys.Packet &&
            key != Keys.ProcessKey && Enum.IsDefined(typeof(Keys), key);
    }

    internal static Keys[] Parse(string text)
    {
        var keys = new List<Keys>();
        foreach (string part in text.Trim().Split('+'))
        {
            Keys key;
            if (!Enum.TryParse(part.Trim(), out key) || !Valid(key) || keys.Contains(key))
                return new[] { Keys.F13 };
            keys.Add(key);
        }
        return keys.ToArray();
    }

    internal static string Display(IEnumerable<Keys> keys)
    {
        return string.Join(" + ", keys.Select(key => {
            switch (key)
            {
                case Keys.ControlKey: return "Ctrl";
                case Keys.Menu: return "Alt";
                case Keys.ShiftKey: return "Shift";
                case Keys.LWin: return "Left Win";
                case Keys.RWin: return "Right Win";
                case Keys.Return: return "Enter";
                default: return key >= Keys.D0 && key <= Keys.D9
                    ? ((int)key - (int)Keys.D0).ToString() : key.ToString();
            }
        }));
    }

    private static bool Extended(Keys key, uint scan)
    {
        switch (key)
        {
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
        var events = new Input[keys.Length * 2];
        for (int i = 0; i < keys.Length; ++i)
        {
            uint scan = MapVirtualKey((uint)keys[i], 4);
            var item = new Input {
                Type = 1, Code = (ushort)keys[i], Scan = (ushort)(scan & 255),
                Flags = Extended(keys[i], scan) ? 1u : 0u
            };
            events[i] = item;
            item.Flags |= 2;
            events[events.Length - 1 - i] = item;
        }
        return events;
    }

    internal static bool Send(Keys[] keys)
    {
        // Never release a key the user was already holding.
        var events = Build(keys.Where(k => GetAsyncKeyState((int)k) >= 0).ToArray());
        if (events.Length == 0) return false;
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

    internal bool Feed(Keys key, bool down)
    {
        if (!Shortcut.Valid(key)) return false;
        if (down)
        {
            held.Add(key);
            if (!Chord.Contains(key)) Chord.Add(key);
            return false;
        }
        return held.Remove(key) && held.Count == 0;
    }
}

