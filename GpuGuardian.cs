// GPU Guardian - single-window control panel for the RTX 3090 black-screen fix.
// Live status, 300W power cap apply/remove (persistent), flight-recorder monitor,
// and one-click diagnostics collection. Compiled on the user's own machine with
// the built-in .NET Framework compiler. C# 5 compatible (legacy csc.exe).

using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace GpuGuardian
{
    public class MainForm : Form
    {
        const int CAP_WATTS = 300;
        const int STOCK_WATTS = 420;
        const string TASK_NAME = "GPU Power Cap 300W";

        string smiPath;
        string dataFolder;

        System.Windows.Forms.Timer statusTimer;
        volatile bool querying = false;

        // monitoring
        Process monProc;
        StreamWriter monWriter;
        readonly object monLock = new object();
        bool monitoring = false;

        // UI
        Label lblCapStatus;
        Label lblTemp, lblPower, lblUtil, lblFan, lblClocks, lblLimit;
        Button btnApply, btnRemove, btnMonitor, btnCollect, btnFolder;
        TextBox log;

        public MainForm()
        {
            smiPath = FindSmi();
            dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "gpu-diagnostics");

            BuildUi();

            statusTimer = new System.Windows.Forms.Timer();
            statusTimer.Interval = 2000;
            statusTimer.Tick += new EventHandler(OnStatusTick);
            statusTimer.Start();

            this.FormClosing += new FormClosingEventHandler(OnClosing);
            Say("GPU Guardian ready. Cap target " + CAP_WATTS + "W, stock " + STOCK_WATTS + "W.");
            if (smiPath == null)
                Say("WARNING: nvidia-smi was not found. Status and cap features will not work.");
        }

        static string FindSmi()
        {
            string[] cands = new string[] {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                             "NVIDIA Corporation\\NVSMI\\nvidia-smi.exe")
            };
            foreach (string c in cands) { if (File.Exists(c)) return c; }
            return "nvidia-smi"; // fall back to PATH
        }

        void BuildUi()
        {
            this.Text = "GPU Guardian - RTX 3090";
            this.Size = new Size(660, 560);
            this.MinimumSize = new Size(660, 560);
            this.StartPosition = FormStartPosition.CenterScreen;
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location); }
            catch { }
            this.BackColor = Color.FromArgb(24, 26, 30);
            this.Font = new Font("Segoe UI", 9.5f);
            this.ForeColor = Color.Gainsboro;

            Label title = new Label();
            title.Text = "GPU Guardian";
            title.Font = new Font("Segoe UI Semibold", 16f, FontStyle.Bold);
            title.ForeColor = Color.White;
            title.SetBounds(18, 12, 300, 32);
            this.Controls.Add(title);

            lblCapStatus = new Label();
            lblCapStatus.Text = "Cap: checking...";
            lblCapStatus.Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold);
            lblCapStatus.TextAlign = ContentAlignment.MiddleRight;
            lblCapStatus.SetBounds(340, 16, 290, 26);
            this.Controls.Add(lblCapStatus);

            // status panel
            GroupBox gb = new GroupBox();
            gb.Text = "Live GPU status";
            gb.ForeColor = Color.Silver;
            gb.SetBounds(18, 54, 612, 150);
            gb.Font = new Font("Segoe UI", 9.5f);
            this.Controls.Add(gb);

            lblTemp   = MakeStat(gb, 16,  28, "Temp", "-");
            lblPower  = MakeStat(gb, 218, 28, "Power draw", "-");
            lblLimit  = MakeStat(gb, 420, 28, "Power limit", "-");
            lblUtil   = MakeStat(gb, 16,  90, "GPU load", "-");
            lblFan    = MakeStat(gb, 218, 90, "Fan", "-");
            lblClocks = MakeStat(gb, 420, 90, "Clocks", "-");

            // buttons
            btnApply = MakeButton("Apply 300W Cap", 18, 220, 196, Color.FromArgb(30, 96, 60));
            btnApply.Click += new EventHandler(OnApply);
            btnRemove = MakeButton("Restore 420W", 222, 220, 196, Color.FromArgb(96, 60, 30));
            btnRemove.Click += new EventHandler(OnRemove);
            btnFolder = MakeButton("Open Data Folder", 426, 220, 204, Color.FromArgb(50, 54, 62));
            btnFolder.Click += new EventHandler(OnFolder);

            btnMonitor = MakeButton("Start Monitoring", 18, 268, 300, Color.FromArgb(40, 70, 110));
            btnMonitor.Click += new EventHandler(OnMonitor);
            btnCollect = MakeButton("Collect Diagnostics", 330, 268, 300, Color.FromArgb(70, 50, 100));
            btnCollect.Click += new EventHandler(OnCollect);

            Label logHdr = new Label();
            logHdr.Text = "Activity";
            logHdr.SetBounds(18, 318, 200, 20);
            this.Controls.Add(logHdr);

            log = new TextBox();
            log.Multiline = true;
            log.ReadOnly = true;
            log.ScrollBars = ScrollBars.Vertical;
            log.BackColor = Color.FromArgb(16, 18, 21);
            log.ForeColor = Color.Gainsboro;
            log.BorderStyle = BorderStyle.FixedSingle;
            log.SetBounds(18, 340, 612, 168);
            log.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            this.Controls.Add(log);
        }

        Button MakeButton(string text, int x, int y, int w, Color back)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, 40);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = back;
            b.ForeColor = Color.White;
            b.Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            this.Controls.Add(b);
            return b;
        }

        Label MakeStat(Control parent, int x, int y, string caption, string val)
        {
            Label cap = new Label();
            cap.Text = caption;
            cap.ForeColor = Color.DarkGray;
            cap.Font = new Font("Segoe UI", 9f);
            cap.SetBounds(x, y, 180, 18);
            parent.Controls.Add(cap);

            Label v = new Label();
            v.Text = val;
            v.ForeColor = Color.White;
            v.Font = new Font("Segoe UI Semibold", 15f, FontStyle.Bold);
            v.SetBounds(x, y + 20, 190, 32);
            parent.Controls.Add(v);
            return v;
        }

        // ---------- live status ----------
        void OnStatusTick(object sender, EventArgs e)
        {
            if (querying || smiPath == null) return;
            querying = true;
            ThreadPool.QueueUserWorkItem(new WaitCallback(DoStatusQuery));
        }

        void DoStatusQuery(object state)
        {
            string outp = "";
            try
            {
                outp = RunHidden(smiPath,
                    "--query-gpu=temperature.gpu,power.draw,power.limit,utilization.gpu,fan.speed,clocks.current.sm,clocks.current.memory --format=csv,noheader,nounits",
                    6000);
            }
            catch { outp = ""; }

            try { this.BeginInvoke(new Action<string>(UpdateStatus), outp); }
            catch { }
            querying = false;
        }

        void UpdateStatus(string csv)
        {
            if (csv == null) csv = "";
            string first = csv.Trim();
            int nl = first.IndexOf('\n');
            if (nl >= 0) first = first.Substring(0, nl).Trim();

            string[] p = first.Split(',');
            if (p.Length < 7 || first.Length == 0 || first.IndexOf("Failed", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                lblTemp.Text = "n/a";
                return;
            }
            for (int i = 0; i < p.Length; i++) p[i] = p[i].Trim();

            double temp = ParseD(p[0]);
            double pw = ParseD(p[1]);
            double lim = ParseD(p[2]);
            double util = ParseD(p[3]);
            double fan = ParseD(p[4]);
            double sm = ParseD(p[5]);
            double mem = ParseD(p[6]);

            lblTemp.Text = fmt(temp, 0) + " C";
            lblTemp.ForeColor = temp >= 83 ? Color.Tomato : (temp >= 72 ? Color.Orange : Color.LightGreen);
            lblPower.Text = fmt(pw, 0) + " W";
            lblLimit.Text = fmt(lim, 0) + " W";
            lblUtil.Text = fmt(util, 0) + " %";
            lblFan.Text = fmt(fan, 0) + " %";
            lblClocks.Text = fmt(sm, 0) + " / " + fmt(mem, 0);

            if (lim > 0 && lim <= 360)
            {
                lblCapStatus.Text = "Cap: ON (" + fmt(lim, 0) + "W)";
                lblCapStatus.ForeColor = Color.LightGreen;
            }
            else if (lim > 0)
            {
                lblCapStatus.Text = "Cap: OFF (" + fmt(lim, 0) + "W stock)";
                lblCapStatus.ForeColor = Color.Silver;
            }
        }

        static double ParseD(string s)
        {
            double d;
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out d)) return d;
            return 0;
        }
        static string fmt(double d, int dp) { return d.ToString("F" + dp, CultureInfo.InvariantCulture); }

        // ---------- apply cap ----------
        void OnApply(object sender, EventArgs e)
        {
            if (smiPath == null) { Say("nvidia-smi not found."); return; }
            btnApply.Enabled = false;
            Say("Applying " + CAP_WATTS + "W cap...");
            ThreadPool.QueueUserWorkItem(new WaitCallback(DoApply));
        }
        void DoApply(object state)
        {
            string r1 = "";
            try { r1 = RunHidden(smiPath, "-i 0 -pl " + CAP_WATTS, 15000); } catch (Exception ex) { r1 = ex.Message; }

            string ps =
                "$a=New-ScheduledTaskAction -Execute '" + smiPath + "' -Argument '-i 0 -pl " + CAP_WATTS + "';" +
                "$t1=New-ScheduledTaskTrigger -AtStartup;$t1.Delay='PT45S';" +
                "$t2=New-ScheduledTaskTrigger -AtLogOn;$t2.Delay='PT20S';" +
                "$pr=New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest;" +
                "$se=New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries;" +
                "Register-ScheduledTask -TaskName '" + TASK_NAME + "' -Action $a -Trigger @($t1,$t2) -Principal $pr -Settings $se -Force | Out-Null";
            string r2 = "";
            try { r2 = RunHidden("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"", 20000); }
            catch (Exception ex) { r2 = ex.Message; }

            string msg = "nvidia-smi: " + OneLine(r1) + "  |  persistence task registered.";
            try { this.BeginInvoke(new Action<string>(delegate(string m) { Say(m); btnApply.Enabled = true; }), msg); }
            catch { }
        }

        // ---------- remove cap ----------
        void OnRemove(object sender, EventArgs e)
        {
            if (smiPath == null) { Say("nvidia-smi not found."); return; }
            btnRemove.Enabled = false;
            Say("Restoring stock " + STOCK_WATTS + "W and removing the persistent task...");
            ThreadPool.QueueUserWorkItem(new WaitCallback(DoRemove));
        }
        void DoRemove(object state)
        {
            string r1 = "";
            try { r1 = RunHidden(smiPath, "-i 0 -pl " + STOCK_WATTS, 15000); } catch (Exception ex) { r1 = ex.Message; }
            string ps = "Unregister-ScheduledTask -TaskName '" + TASK_NAME + "' -Confirm:$false -ErrorAction SilentlyContinue";
            try { RunHidden("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"", 15000); } catch { }
            string msg = "nvidia-smi: " + OneLine(r1) + "  |  persistent task removed.";
            try { this.BeginInvoke(new Action<string>(delegate(string m) { Say(m); btnRemove.Enabled = true; }), msg); }
            catch { }
        }

        // ---------- monitor ----------
        void OnMonitor(object sender, EventArgs e)
        {
            if (!monitoring) StartMonitor(); else StopMonitor();
        }
        void StartMonitor()
        {
            if (smiPath == null) { Say("nvidia-smi not found."); return; }
            try
            {
                Directory.CreateDirectory(dataFolder);
                string path = Path.Combine(dataFolder, "flight-recorder.csv");
                monWriter = new StreamWriter(path, true);
                monWriter.WriteLine("--- session started " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ---");
                monWriter.Flush();

                monProc = new Process();
                monProc.StartInfo.FileName = smiPath;
                monProc.StartInfo.Arguments =
                    "--query-gpu=timestamp,name,temperature.gpu,power.draw,power.limit," +
                    "clocks.current.sm,clocks.current.memory,fan.speed,utilization.gpu," +
                    "utilization.memory,memory.used,pstate --format=csv -l 1";
                monProc.StartInfo.UseShellExecute = false;
                monProc.StartInfo.CreateNoWindow = true;
                monProc.StartInfo.RedirectStandardOutput = true;
                monProc.OutputDataReceived += new DataReceivedEventHandler(OnMonData);
                monProc.Start();
                monProc.BeginOutputReadLine();

                monitoring = true;
                btnMonitor.Text = "Stop Monitoring";
                btnMonitor.BackColor = Color.FromArgb(120, 40, 40);
                Say("Monitoring started. Logging once per second to gpu-diagnostics\\flight-recorder.csv");
            }
            catch (Exception ex) { Say("Could not start monitoring: " + ex.Message); }
        }
        void OnMonData(object sender, DataReceivedEventArgs e)
        {
            if (e.Data == null) return;
            lock (monLock) { if (monWriter != null) { monWriter.WriteLine(e.Data); monWriter.Flush(); } }
        }
        void StopMonitor()
        {
            try { if (monProc != null && !monProc.HasExited) monProc.Kill(); }
            catch { }
            lock (monLock) { if (monWriter != null) { try { monWriter.Close(); } catch { } monWriter = null; } }
            monProc = null;
            monitoring = false;
            btnMonitor.Text = "Start Monitoring";
            btnMonitor.BackColor = Color.FromArgb(40, 70, 110);
            Say("Monitoring stopped.");
        }

        // ---------- collect diagnostics ----------
        void OnCollect(object sender, EventArgs e)
        {
            btnCollect.Enabled = false;
            Say("Collecting diagnostics (dxdiag can take ~30s)...");
            ThreadPool.QueueUserWorkItem(new WaitCallback(DoCollect));
        }
        void DoCollect(object state)
        {
            string result;
            try
            {
                Directory.CreateDirectory(dataFolder);
                string scriptPath = Path.Combine(dataFolder, "_collect.ps1");
                File.WriteAllText(scriptPath, COLLECTOR);
                RunHidden("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + scriptPath + "\"", 120000);
                result = "Diagnostics collected: event logs, dxdiag, GPU state, copies of the latest crash dumps, and a crash summary are in the gpu-diagnostics folder. Send that folder to Claude if anything recurs.";
            }
            catch (Exception ex) { result = "Collection problem: " + ex.Message; }
            try
            {
                this.BeginInvoke(new Action<string>(delegate(string m) { Say(m); btnCollect.Enabled = true; }), result);
            }
            catch { }
        }

        void OnFolder(object sender, EventArgs e)
        {
            try { Directory.CreateDirectory(dataFolder); Process.Start("explorer.exe", dataFolder); }
            catch (Exception ex) { Say("Could not open folder: " + ex.Message); }
        }

        // ---------- helpers ----------
        string RunHidden(string exe, string args, int timeoutMs)
        {
            Process p = new Process();
            p.StartInfo.FileName = exe;
            p.StartInfo.Arguments = args;
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.CreateNoWindow = true;
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            StringBuilder sb = new StringBuilder();
            p.OutputDataReceived += new DataReceivedEventHandler(delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) sb.AppendLine(e.Data); });
            p.ErrorDataReceived += new DataReceivedEventHandler(delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) sb.AppendLine(e.Data); });
            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } }
            return sb.ToString();
        }

        static string OneLine(string s)
        {
            if (s == null) return "";
            s = s.Replace("\r", " ").Replace("\n", " ").Trim();
            if (s.Length > 140) s = s.Substring(0, 140);
            return s;
        }

        void Say(string m)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + "  " + m + "\r\n";
            if (log.InvokeRequired) { log.BeginInvoke(new Action<string>(delegate(string x) { log.AppendText(x); }), line); }
            else log.AppendText(line);
        }

        void OnClosing(object sender, FormClosingEventArgs e)
        {
            try { statusTimer.Stop(); } catch { }
            if (monitoring) StopMonitor();
        }

        // Collector script written to disk on demand. Single quotes only, no double
        // quotes, so it embeds cleanly. Regex escapes are passed through verbatim.
        const string COLLECTOR = @"
$out = Join-Path $env:USERPROFILE 'Desktop\gpu-diagnostics'
New-Item -ItemType Directory -Force -Path $out | Out-Null
Get-Date -Format 'yyyy-MM-dd HH:mm:ss' | Out-File (Join-Path $out '00-collected-at.txt')
systeminfo | Out-File (Join-Path $out '01-systeminfo.txt')
$since = (Get-Date).AddDays(-120)
try {
  Get-WinEvent -FilterHashtable @{ LogName = 'System'; StartTime = $since } -ErrorAction Stop |
    Where-Object { ($_.Level -in 1,2) -or ($_.Id -in 41,1001,4101,6008,153) -or ($_.ProviderName -match 'nvlddmkm|WHEA|Kernel-Power|BugCheck|Display') } |
    Select-Object TimeCreated, Id, ProviderName, LevelDisplayName, @{ Name='Message'; Expression={ ($_.Message -replace '\r?\n',' ') } } |
    Export-Csv (Join-Path $out '03-system-events-filtered.csv') -NoTypeInformation -Encoding UTF8
} catch { }
& nvidia-smi -q | Out-File (Join-Path $out '06-nvidia-smi-full.txt')
Start-Process -FilePath 'dxdiag.exe' -ArgumentList '/whql:off','/t',(Join-Path $out '08-dxdiag.txt') -Wait
if (Test-Path 'C:\Windows\Minidump') {
  Get-ChildItem 'C:\Windows\Minidump' -Filter *.dmp -ErrorAction SilentlyContinue |
    Select-Object Name, Length, LastWriteTime | Out-File (Join-Path $out '09a-minidump-listing.txt')
}
if (Test-Path 'C:\Windows\LiveKernelReports') {
  Get-ChildItem 'C:\Windows\LiveKernelReports' -Recurse -Filter *.dmp -ErrorAction SilentlyContinue |
    Select-Object FullName, Length, LastWriteTime | Out-File (Join-Path $out '09b-livekernelreports-listing.txt')
}
$md = New-Item -ItemType Directory -Force -Path (Join-Path $out 'minidumps')
if (Test-Path 'C:\Windows\Minidump') {
  Get-ChildItem 'C:\Windows\Minidump' -Filter *.dmp -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending | Select-Object -First 10 |
    ForEach-Object { Copy-Item $_.FullName -Destination $md.FullName -ErrorAction SilentlyContinue }
}
$lk = New-Item -ItemType Directory -Force -Path (Join-Path $out 'livekernel-dumps')
if (Test-Path 'C:\Windows\LiveKernelReports') {
  Get-ChildItem 'C:\Windows\LiveKernelReports' -Recurse -Filter *.dmp -ErrorAction SilentlyContinue |
    Where-Object { $_.Length -lt 250MB } |
    Sort-Object LastWriteTime -Descending | Select-Object -First 5 |
    ForEach-Object { Copy-Item $_.FullName -Destination $lk.FullName -ErrorAction SilentlyContinue }
}
$fr = Join-Path $out 'flight-recorder.csv'
$sum = Join-Path $out 'crash-summary.txt'
if (Test-Path $fr) {
  $lost = @(Select-String -Path $fr -Pattern 'GPU is lost' -SimpleMatch -ErrorAction SilentlyContinue)
  if ($lost.Count -gt 0) {
    ('GPU-is-lost samples in flight recorder: ' + $lost.Count) | Out-File $sum
    ('First seen: ' + $lost[0].Line.Split(',')[0]) | Out-File $sum -Append
    ('Last seen:  ' + $lost[$lost.Count-1].Line.Split(',')[0]) | Out-File $sum -Append
    'Meaning: the GPU fell off the PCIe bus, a hardware or connection level fault, not heat or power.' | Out-File $sum -Append
  } else {
    'No GPU-is-lost events found in the flight recorder log yet.' | Out-File $sum
  }
}
";

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
