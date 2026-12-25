using System;
using System.Linq;
using System.Windows.Forms;

internal static class Tests
{
    private static void Check(bool passed, string name)
    {
        if (!passed) { Console.Error.WriteLine("FAIL " + name); Environment.Exit(1); }
        Console.WriteLine("PASS " + name);
    }

    private static void Main()
    {
        var chord = new Recorder();
        Check(!chord.Feed(Keys.ControlKey, true) && !chord.Feed(Keys.ShiftKey, true)
            && !chord.Feed(Keys.M, true) && !chord.Feed(Keys.M, true)
            && !chord.Feed(Keys.ControlKey, false) && !chord.Feed(Keys.M, false)
            && chord.Feed(Keys.ShiftKey, false), "Finish only after all keys released");
        Check(Shortcut.Display(chord.Chord) == "Ctrl + Shift + M", "Ignore key repeat");
        var keys = Shortcut.Parse(string.Join("+", chord.Chord));
        Check(keys.SequenceEqual(chord.Chord), "Settings round trip");
        var events = Shortcut.Build(keys);
        Check(events.Select(e => (Keys)e.Code).SequenceEqual(keys.Concat(keys.Reverse()))
            && events.Take(3).All(e => (e.Flags & 2) == 0)
            && events.Skip(3).All(e => (e.Flags & 2) == 2), "Reverse key release order");
        Check(Shortcut.Parse("F24").Single() == Keys.F24, "Legacy preset");
        Check(Shortcut.Parse("broken").Single() == Keys.F13, "Invalid settings fallback");
        Check(Shortcut.Build(new[] { Keys.Left })[0].Flags == 1, "Extended arrow key");
        var single = new Recorder();
        Check(!single.Feed(Keys.Escape, true) && single.Feed(Keys.Escape, false), "Single key");
        byte[] report = { 13, 2, 3, 0, 3, 1 };
        Check(Receiver.Decode(report, 0, 6) == true, "Mute");
        report[5] = 0;
        Check(Receiver.Decode(report, 0, 6) == false, "Unmute");
        report[4] = 4;
        Check(Receiver.Decode(report, 0, 6) == null && Receiver.Decode(report, 0, 5) == null,
            "Ignore unrelated or truncated reports");
    }
}

