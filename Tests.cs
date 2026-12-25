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
        var choices = Shortcut.Choices().ToArray();
        Console.WriteLine("Dropdown keys: " + choices.Length);
        Check(choices.Select(Shortcut.Name).Distinct().Count() == choices.Length, "Unique key names");
        Check(choices.All(k => Shortcut.Parse(Shortcut.Serialize(new[] { k })).Single() == k),
            "All dropdown choices survive saving and loading");
        Check(choices.All(k => {
            var recorder = new Recorder();
            return !recorder.Feed(k, true) && recorder.Feed(k, false) && recorder.Chord.Single() == k;
        }), "All choices accepted by recorder");
        Check(Enumerable.Range(1, 13).All(i => choices.Contains(Keys.F1 + i - 1)), "F1 through F13");
        Check(choices.Contains(Keys.NumPad0) && choices.Contains(Keys.VolumeUp)
            && choices.Contains(Keys.OemPeriod) && choices.Contains(Keys.Scroll), "Keys beyond function row");
        Check(Enumerable.Range(125, 11).All(code => {
            var key = (Keys)code;
            var rec = new Recorder();
            rec.Feed(Keys.ControlKey, true);
            rec.Feed(key, true);
            rec.Feed(key, false);
            return !rec.Feed(Keys.ControlKey, false) && rec.Rejected && rec.Chord.Count == 0
                && !choices.Contains(key) && Shortcut.Build(new[] { key }).Length == 0
                && Shortcut.Parse("ControlKey+" + key).Single() == Keys.F13
                && Shortcut.Parse(code.ToString()).Single() == Keys.F13;
        }), "Reject F14 through F24 in dropdown, chords, settings and playback");
        Check(Shortcut.FromMessage(13, 0x1000000) == Shortcut.NumpadEnter
            && Shortcut.FromMessage(13, 0) == Keys.Enter
            && Shortcut.Build(new[] { Shortcut.NumpadEnter })[0].Flags == 1, "Separate Enter keys");
        Check(Shortcut.FromMessage(17, 0x1000000) == Keys.RControlKey
            && Shortcut.FromMessage(16, 54 << 16) == Keys.RShiftKey, "Modifier sides");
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


