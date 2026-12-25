using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal sealed class CloudMuteKey : Form, IMessageFilter
{
    private readonly Receiver receiver = new Receiver();
    private readonly NotifyIcon tray = new NotifyIcon();
    private readonly System.Windows.Forms.Timer scan = new System.Windows.Forms.Timer { Interval = 2000 };
    private readonly Label status = new Label(), binding = new Label(), feedback = new Label();
    private readonly Button record = new Button(), save = new Button(), cancel = new Button();
    private readonly CheckBox enabled = new CheckBox();
    private readonly Keys[] choices = System.Linq.Enumerable.ToArray(Shortcut.Choices());
    private readonly ComboBox presets = new ComboBox();
    private readonly string settings = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CloudMuteKey", "key.txt");
    private Keys[] active = new[] { Keys.F13 };
    private Keys[] pending;
    private Recorder recorder;

    private void Place(Control control, string text, int x, int y, int w, int h)
    {
        control.Text = text;
        control.SetBounds(x, y, w, h);
        Controls.Add(control);
    }

    internal CloudMuteKey()
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Cloud Mute Key";
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(570, 326);
        BackColor = Color.White;
        Icon = SystemIcons.Application;
        Place(new Label { Font = new Font(Font, FontStyle.Bold) },
            "HyperX Cloud III S Wireless", 20, 18, 285, 26);
        Place(status, "Checking USB receiver...", 20, 46, 450, 26);
        status.ForeColor = Color.Teal;
        Place(enabled, "Enable keybind", 407, 15, 150, 30);
        enabled.Checked = true;
        binding.Font = new Font("Segoe UI", 15, FontStyle.Bold);
        binding.AutoEllipsis = true;
        Place(binding, "", 20, 85, 530, 42);
        Place(record, "Record shortcut", 20, 138, 150, 37);
        presets.DropDownStyle = ComboBoxStyle.DropDownList;
        Place(presets, "", 180, 142, 190, 31);
        presets.AccessibleName = "Choose a key";
        presets.DropDownWidth = 260;
        presets.MaxDropDownItems = 16;
        presets.IntegralHeight = false;
        presets.DropDownHeight = 320;
        presets.Items.Add("Choose a key");
        foreach (Keys key in choices) presets.Items.Add(Shortcut.Name(key));
        presets.SelectedIndex = 0;
        Place(save, "Save", 383, 138, 76, 37);
        Place(cancel, "Cancel", 469, 138, 81, 37);
        Place(feedback, "", 20, 193, 530, 55);
        Place(new Label { ForeColor = Color.DimGray }, "Closing exits the app.", 20, 273, 240, 30);
        var hide = new Button();
        Place(hide, "Hide to tray", 412, 264, 138, 38);

        string initial = "Each mute or unmute sends one shortcut.";
        try
        {
            var saved = Shortcut.Load(settings);
            if (saved == null)
            {
                enabled.Checked = false;
                initial = "Invalid shortcut. Output paused. Choose a shortcut, save it and enable output.";
            }
            else active = saved;
        }
        catch (FileNotFoundException) { } // First launch
        catch (DirectoryNotFoundException) { }
        catch (IOException) { enabled.Checked = false; initial = "Cannot read settings. Output paused."; }
        catch (UnauthorizedAccessException) { enabled.Checked = false; initial = "Cannot access settings. Output paused."; }
        record.Click += delegate {
            pending = null;
            recorder = new Recorder();
            RefreshBinding("Press the shortcut together, then release all keys. Click Cancel to stop.");
        };
        presets.SelectionChangeCommitted += delegate {
            if (presets.SelectedIndex == 0) return;
            pending = new[] { choices[presets.SelectedIndex - 1] };
            presets.SelectedIndex = 0;
            RefreshBinding("Click Save to apply this shortcut.");
        };
        save.Click += delegate { SaveBinding(); };
        cancel.Click += delegate { ResetEditor("Shortcut unchanged."); };
        enabled.CheckedChanged += delegate { RefreshBinding(enabled.Checked ? "Output enabled." : "Output paused."); };
        Deactivate += delegate { if (recorder != null) ResetEditor("Recording canceled on focus loss."); };
        hide.Click += delegate { ResetEditor("Ready."); Hide(); };

        tray.Icon = Icon;
        tray.ContextMenuStrip = new ContextMenuStrip();
        tray.ContextMenuStrip.Items.Add("Open", null, delegate { Restore(); });
        tray.ContextMenuStrip.Items.Add("Exit", null, delegate { Close(); });
        tray.DoubleClick += delegate { Restore(); };
        receiver.Changed += OnMute;
        scan.Tick += delegate { status.Text = receiver.Scan(Handle); };
        Shown += delegate {
            Application.AddMessageFilter(this);
            tray.Visible = true;
            status.Text = receiver.Scan(Handle);
            scan.Start();
        };
        FormClosed += delegate {
            Application.RemoveMessageFilter(this);
            scan.Dispose();
            tray.Visible = false;
            tray.Dispose();
        };
        RefreshBinding(initial);
    }

    private void Restore()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void RefreshBinding(string message)
    {
        bool recording = recorder != null;
        binding.Text = recording ? "Listening..." : Shortcut.Display(pending ?? active);
        save.Enabled = pending != null;
        cancel.Enabled = recording || pending != null;
        record.Enabled = presets.Enabled = !recording;
        feedback.Text = message;
        string label = "Cloud Mute Key - " + (cancel.Enabled || !enabled.Checked
            ? "Paused" : Shortcut.Display(active));
        tray.Text = label.Substring(0, Math.Min(label.Length, 63));
    }

    private void ResetEditor(string message)
    {
        recorder = null;
        pending = null;
        RefreshBinding(message);
    }

    private void SaveBinding()
    {
        if (pending == null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(settings));
            File.WriteAllText(settings, Shortcut.Serialize(pending));
        }
        catch (IOException) { feedback.Text = "Could not write settings. Try again."; return; }
        catch (UnauthorizedAccessException) { feedback.Text = "Access denied saving settings."; return; }
        active = pending;
        ResetEditor(enabled.Checked ? "Shortcut saved." : "Saved. Check Enable keybind to resume.");
    }

    public bool PreFilterMessage(ref Message message)
    {
        // Only this app's focused recording UI sees keyboard messages.
        if (recorder == null || !ContainsFocus) return false;
        bool down = message.Msg == 0x100 || message.Msg == 0x104;
        if (!down && message.Msg != 0x101 && message.Msg != 0x105) return false;
        long code = message.WParam.ToInt64();
        Keys key = code >= 0 && code < 256
            ? Shortcut.FromMessage((int)code, message.LParam.ToInt64()) : Keys.None;
        if (recorder.Feed(key, down))
        {
            pending = recorder.Chord.ToArray();
            recorder = null;
            RefreshBinding("Click Save to apply, or Cancel to keep your previous shortcut.");
        }
        else if (recorder.Rejected)
            ResetEditor("Use up to 8 keys and function keys through F13. Shortcut unchanged.");
        else if (recorder.Chord.Count > 0) binding.Text = Shortcut.Display(recorder.Chord);
        return true;
    }

    private void OnMute(bool muted)
    {
        if (!enabled.Checked || recorder != null || pending != null) return;
        feedback.Text = (muted ? "Muted" : "Unmuted") + " at " + DateTime.Now.ToLongTimeString()
            + (Shortcut.Send(active) ? "   /   Sent " + Shortcut.Display(active) : "   /   Skipped. Release held keys or check app permissions.");
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0xff && receiver != null) receiver.Receive(message.LParam);
        base.WndProc(ref message);
    }

    [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();

    [STAThread]
    private static void Main()
    {
        bool first;
        using (var mutex = new Mutex(true, @"Local\CloudMuteKey_02CC", out first))
        {
            if (!first) { MessageBox.Show("Cloud Mute Key is running. Open it from the system tray."); return; }
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.Run(new CloudMuteKey());
        }
    }
}
