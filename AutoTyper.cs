using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

public class MainForm : Form
{
    static readonly int[][] Speeds = { new[]{0,1,3}, new[]{5,5,10}, new[]{15,20,40}, new[]{40,40,80} };
    TextBox box = new TextBox();
    NumericUpDown delay = new NumericUpDown();
    ComboBox speed = new ComboBox();
    CheckBox enter = new CheckBox(), indent = new CheckBox(), tabs = new CheckBox();
    Button start = new Button(), stop = new Button(), clear = new Button();
    Label status = new Label();
    ProgressBar bar = new ProgressBar();
    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    int left;
    Typer typer;
    NotifyIcon tray = new NotifyIcon();
    bool allowShow, quitting;
    StopWatcher watcher = new StopWatcher();
    DateTime stoppedAt = DateTime.MinValue;
    string cfg = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt");

    public MainForm()
    {
        Text = "Auto Typer";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(720, 540);
        MinimumSize = new Size(620, 420);
        StartPosition = FormStartPosition.CenterScreen;

        box.Multiline = true; box.MaxLength = 0; box.AcceptsTab = true; box.WordWrap = false;
        box.ScrollBars = ScrollBars.Both; box.Font = new Font("Consolas", 11); box.Dock = DockStyle.Fill;
        box.KeyDown += (s, e) => { if (e.Control && e.KeyCode == Keys.A) { box.SelectAll(); e.SuppressKeyPress = true; } };

        delay.Minimum = 1; delay.Maximum = 60; delay.Value = 5; delay.Width = 60;
        speed.DropDownStyle = ComboBoxStyle.DropDownList; speed.Width = 250;
        speed.Items.AddRange(new object[] { "Fast (apps on this PC)", "Normal", "Teams / remote desktop", "Extra safe (slow connection)" });
        speed.SelectedIndex = 2;
        enter.Text = "Press Enter at the end";
        indent.Text = "Undo editor auto-indent";
        tabs.Text = "Tabs to 2 spaces";
        start.Text = "Start (Ctrl+Enter)"; stop.Text = "Stop"; clear.Text = "Clear"; stop.Enabled = false;

        FlowLayoutPanel row1 = Row(Lbl("Start after (seconds):"), delay, Lbl("Speed:"), speed);
        FlowLayoutPanel row2 = Row(enter, indent, tabs);
        FlowLayoutPanel row3 = Row(start, stop, clear);
        status.AutoSize = true; status.Margin = new Padding(3, 6, 3, 6);
        bar.Dock = DockStyle.Fill; bar.Height = 12;

        TableLayoutPanel t = new TableLayoutPanel();
        t.Dock = DockStyle.Fill; t.Padding = new Padding(10); t.ColumnCount = 1;
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (int i = 0; i < 5; i++) t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(box, 0, 0); t.Controls.Add(row1, 0, 1); t.Controls.Add(row2, 0, 2);
        t.Controls.Add(bar, 0, 3); t.Controls.Add(status, 0, 4); t.Controls.Add(row3, 0, 5);
        Controls.Add(t);

        status.Text = "Quick way: copy text, click the target window, press Ctrl+Alt+V. Any key or click stops.";
        start.Click += (s, e) => Begin();
        stop.Click += (s, e) => { if (typer != null) typer.Stop = true; if (timer.Enabled) Done("Stopped by you."); };
        clear.Click += (s, e) => { box.Clear(); box.Focus(); };
        timer.Interval = 1000; timer.Tick += Tick;
        allowShow = !File.Exists(cfg);     // the window opens by itself only on the first run
        LoadCfg();
        SetupTray();
        FormClosing += (s, e) =>
        {
            SaveCfg();
            if (e.CloseReason == CloseReason.UserClosing && !quitting) { e.Cancel = true; Hide(); return; }
            if (typer != null) typer.Stop = true;
            tray.Visible = false;
        };
    }

    // ---- Runs in the tray, next to the clock ----
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    void SetupTray()
    {
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { Icon = SystemIcons.Application; }
        ToolStripMenuItem auto = new ToolStripMenuItem("Start with Windows");
        auto.Click += (s, e) => ToggleAutoStart();
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add("Open Auto Typer", null, (s, e) => ShowWindow());
        menu.Items.Add(auto);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (s, e) => Quit());
        menu.Opening += (s, e) => auto.Checked = AutoStart();
        tray.Icon = Icon;
        tray.Text = "Auto Typer - Ctrl+Alt+V types the copied text";
        tray.ContextMenuStrip = menu;
        tray.MouseDoubleClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowWindow(); };
        tray.Visible = true;
    }

    // Keeps the window hidden at start but still creates it, so the hotkey works.
    protected override void SetVisibleCore(bool value)
    {
        if (value && !allowShow)
        {
            if (!IsHandleCreated) CreateHandle();
            value = false;
        }
        base.SetVisibleCore(value);
    }

    void ShowWindow()
    {
        allowShow = true;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    void Quit()
    {
        quitting = true;
        if (typer != null) typer.Stop = true;
        SaveCfg();
        tray.Visible = false;
        Application.Exit();
    }

    static string RunValue() { return "\"" + Application.ExecutablePath + "\""; }

    static bool AutoStart()
    {
        using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey))
            return k != null && RunValue().Equals(k.GetValue("AutoTyper") as string, StringComparison.OrdinalIgnoreCase);
    }

    void ToggleAutoStart()
    {
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey))
                if (AutoStart()) k.DeleteValue("AutoTyper", false); else k.SetValue("AutoTyper", RunValue());
        }
        catch (Exception ex) { tray.ShowBalloonTip(4000, "Auto Typer", ex.Message, ToolTipIcon.Warning); }
    }

    static Label Lbl(string s) { Label l = new Label(); l.Text = s; l.AutoSize = true; l.Margin = new Padding(3, 7, 3, 0); return l; }
    static FlowLayoutPanel Row(params Control[] c)
    {
        FlowLayoutPanel p = new FlowLayoutPanel(); p.AutoSize = true; p.Dock = DockStyle.Fill;
        foreach (Control x in c) if (x is Button || x is CheckBox) x.AutoSize = true;
        p.Controls.AddRange(c); return p;
    }

    protected override bool ProcessCmdKey(ref Message m, Keys k)
    {
        if (k == (Keys.Control | Keys.Enter)) { if (start.Enabled) Begin(); return true; }
        return base.ProcessCmdKey(ref m, k);
    }

    void Begin()
    {
        if (box.TextLength == 0) { status.Text = "Paste some text first."; return; }
        start.Enabled = false; stop.Enabled = true; bar.Value = 0;
        fromHotkey = false;
        left = (int)delay.Value;
        Text = left + "... Auto Typer";
        WindowState = FormWindowState.Minimized;
        timer.Start();
    }

    // Ctrl+Alt+V anywhere: type the copied text into the window in front.
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    bool fromHotkey;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!RegisterHotKey(Handle, 1, 0x4003, 0x56))   // Ctrl + Alt + no-repeat, V
        {
            status.Text = "Ctrl+Alt+V is used by another program.";
            tray.ShowBalloonTip(4000, "Auto Typer", status.Text, ToolTipIcon.Warning);
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312) { Hotkey(); return; }
        if (m.Msg == ShowMsg) { ShowWindow(); return; }
        base.WndProc(ref m);
    }

    void Hotkey()
    {
        if (!start.Enabled) return;     // already typing or counting down
        if ((DateTime.Now - stoppedAt).TotalMilliseconds < 1000) return;   // these keys were pressed to stop
        fromHotkey = true;
        string text = "";
        try { text = Clipboard.GetText(); } catch (Exception) { }
        text = text.TrimEnd('\r', '\n');   // never run the last line by accident
        IntPtr target = Typer.GetForegroundWindow();
        if (text.Length == 0) { Done("Nothing to type: copy some text first."); return; }
        if (target == Handle || target == IntPtr.Zero) { Done("Click into the target window, then press Ctrl+Alt+V."); return; }
        start.Enabled = false; stop.Enabled = true; bar.Value = 0;
        TypeInto(text, target);
    }

    void Tick(object s, EventArgs e)
    {
        if (--left > 0) { Text = left + "... Auto Typer"; return; }
        timer.Stop();
        IntPtr target = Typer.GetForegroundWindow();
        if (target == Handle || target == IntPtr.Zero) { Done("Click into the target window during the countdown."); return; }
        TypeInto(box.Text, target);
    }

    void TypeInto(string text, IntPtr target)
    {
        if (tabs.Checked) text = text.Replace("\t", "  ");
        if (enter.Checked) text += "\n";
        int[] sp = Speeds[speed.SelectedIndex];
        typer = new Typer { CharDelay = sp[0], Hold = sp[1], ShiftDelay = sp[2], UndoAutoIndent = indent.Checked };
        Text = "Typing... Auto Typer";
        int last = -1;
        typer.Progress = (d, n) =>
        {
            int p = (int)(100L * d / n);
            if (p == last) return;
            last = p;
            Ui(() => bar.Value = p);
        };
        Typer ty = typer;
        watcher.Start(() => { ty.Stop = true; stoppedAt = DateTime.Now; });
        Thread th = new Thread(() =>
        {
            string msg; bool ok = false;
            try
            {
                int n = ty.Run(text, target);
                ok = true;
                msg = "Done: " + n + " characters typed.";
                if (ty.UnicodeCount > 0)
                    msg += " " + ty.UnicodeCount + " are not on the English keyboard and may be missing in a remote window.";
            }
            catch (Exception ex) { msg = ex.Message; }
            Ui(() => Done(msg, ok));
        });
        th.IsBackground = true;
        th.Start();
    }

    void Ui(Action a) { try { BeginInvoke(a); } catch (InvalidOperationException) { } }

    void Done(string msg, bool ok = false)
    {
        timer.Stop(); watcher.End(); typer = null;
        start.Enabled = true; stop.Enabled = false;
        Text = "Auto Typer"; status.Text = msg;
        if (!fromHotkey) WindowState = FormWindowState.Normal;
        else if (!ok) { Text = "Auto Typer - " + msg; tray.ShowBalloonTip(4000, "Auto Typer", msg, ToolTipIcon.Warning); }
    }

    // Only the options are saved, never the text.
    void SaveCfg()
    {
        try { File.WriteAllText(cfg, string.Join(",", (int)delay.Value, speed.SelectedIndex, enter.Checked ? 1 : 0, indent.Checked ? 1 : 0, tabs.Checked ? 1 : 0)); }
        catch (Exception) { }
    }
    void LoadCfg()
    {
        try
        {
            string[] v = File.ReadAllText(cfg).Split(',');
            delay.Value = int.Parse(v[0]); speed.SelectedIndex = int.Parse(v[1]);
            enter.Checked = v[2] == "1"; indent.Checked = v[3] == "1"; tabs.Checked = v[4] == "1";
        }
        catch (Exception) { }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    static readonly int ShowMsg = RegisterWindowMessage("AutoTyper.ShowWindow");

    [STAThread]
    static void Main()
    {
        bool first;
        using (Mutex one = new Mutex(true, "AutoTyper.SingleInstance", out first))
        {
            if (!first)     // already in the tray: open its window instead of a second copy
            {
                AllowSetForegroundWindow(-1);
                PostMessage((IntPtr)0xFFFF, ShowMsg, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
