// CorbolZ - l'ipotesi di Riemann in un piano cartesiano multidimensionale, con un assistente IA.
// Le scene (superfici, curve, punti in 3D e 4D più il colore) sono JSON: le scrivono le viste pronte, l'assistente o l'utente.
// Il taccuino tiene il filo del ragionamento e distingue teoremi, verifiche numeriche, congetture e lacune.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Corbol;

namespace CorbolZ
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SetCurrentProcessExplicitAppUserModelID(string id);

        public const string AppUserModelId = "CorbolZ.App";
        static ApplicationContext context;

        [STAThread]
        static int Main(string[] args)
        {
            Settings.Load();
            L.Set(Settings.Get("lang", "auto"));
            // comandi per le prove (CorbolZ-cli.exe)
            if (args.Length > 0 && args[0] == "/test") return Tests.Run();
            if (args.Length > 1 && args[0] == "/calc")
            {
                try { Console.WriteLine(Expr.Format(Expr.Constant(args[1]))); return 0; }
                catch (Exception ex) { Console.WriteLine(ex.Message); return 1; }
            }
            if (args.Length > 1 && args[0] == "/ask") return AskCommand(args[1], args.Length > 2 ? args[2] : "plane");
            if (args.Length > 2 && args[0] == "/render") return RenderCommand(args[1], args[2], args.Length > 3 ? args[3] : null);
            if (Path.GetFileNameWithoutExtension(Application.ExecutablePath).EndsWith("-cli"))
            {
                Console.WriteLine("CorbolZ-cli /test | /calc formula | /render vista|all|file.json uscita | /ask domanda [vista]   (da PowerShell o cmd: Git Bash cambia gli argomenti con la barra)");
                return 2;
            }
            try { SetProcessDPIAware(); } catch { }
            try { SetCurrentProcessExplicitAppUserModelID(AppUserModelId); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) =>
                MessageBox.Show(L.T("Si è verificato un errore:", "An error occurred:") + "\n" + e.Exception.Message, "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            StartLink();
            context = new ApplicationContext(new MainForm(args.FirstOrDefault(a => !a.StartsWith("/"))));
            Application.Run(context);
            return 0;
        }

        // Comandi dalle altre app Corbol (CorbolLink.cs): ask <domanda> la manda all'assistente matematico
        static void StartLink()
        {
            Corbol.Link.Start("CorbolZ", L.T);
            Corbol.Link.Handle("ask", delegate (List<string> a)
            {
                if (a.Count == 0) throw new Exception("ask: missing question");
                var f = context.MainForm as MainForm;
                if (f == null) throw new Exception("CorbolZ: no window");
                if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal;
                f.Activate();
                return f.AskFromLink(string.Join("\n", a)) ? "ok" : "busy: the assistant is still working on the current tab";
            });
            // scene <titolo> <scena JSON>: una scena completa in una scheda nuova (la mappa della memoria, da CorbolPrompt)
            Corbol.Link.Handle("scene", delegate (List<string> a)
            {
                if (a.Count < 2) throw new Exception(L.T("Mancano il titolo o la scena", "The title or the scene is missing"));
                return Front().OpenScene(a[0], a[1]);
            });
            // table <titolo> <tabella>: i dati in una scheda nuova; open <file .csv/.tsv/.corbolz>; get: i dati della scena come CSV
            Corbol.Link.Handle("table", delegate (List<string> a)
            {
                if (a.Count == 0) throw new Exception(L.T("Manca la tabella", "The table is missing"));
                return Front().OpenTable(a.Count > 1 ? a[0] : null, a[a.Count - 1]);
            });
            Corbol.Link.Handle("open", delegate (List<string> a)
            {
                var f = Front();
                foreach (var p in a) if (p.Trim().Length > 0) f.OpenFile(p);
                return "ok";
            });
            Corbol.Link.Handle("get", delegate (List<string> a)
            {
                var f = Front();
                if (f.PrivateScene) throw new Exception(L.T("La scena è privata: non si manda alle altre app", "The scene is private: it is not sent to other apps"));
                return f.DataCsv();
            });
            Corbol.Link.Ready();
        }

        static MainForm Front()
        {
            var f = context.MainForm as MainForm;
            if (f == null) throw new Exception("CorbolZ: no window");
            if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal;
            f.Activate();
            return f;
        }

        // Disegna una vista pronta (id, "all") o un file di scena in un PNG, senza finestra
        static int RenderCommand(string what, string output, string snapshot)
        {
            var list = what == "all" ? Preset.All().Select(p => new KeyValuePair<string, object>(p.Id, p.Scene())).ToList()
                     : Preset.Find(what) != null ? new List<KeyValuePair<string, object>> { new KeyValuePair<string, object>(what, Preset.Find(what).Scene()) }
                     : what.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) || what.EndsWith(".tsv", StringComparison.OrdinalIgnoreCase)
                       ? new List<KeyValuePair<string, object>> { new KeyValuePair<string, object>("table", TableData.ToScene(Path.GetFileNameWithoutExtension(what), TableData.ReadFile(what))) }
                     : new List<KeyValuePair<string, object>> { new KeyValuePair<string, object>("file", AiJson.Json.DeserializeObject(File.ReadAllText(what, Encoding.UTF8))) };
            int bad = 0;
            foreach (var kv in list)
            {
                var sw = Stopwatch.StartNew();
                try
                {
                    var b = SceneBuilder.Build(kv.Value, CancellationToken.None);
                    long t1 = sw.ElapsedMilliseconds;
                    var v = new View4D();
                    v.Measure(new System.Windows.Size(1280, 800));
                    v.Arrange(new System.Windows.Rect(0, 0, 1280, 800));
                    v.SetScene(b, false);
                    v.UpdateLayout();
                    string file = what == "all" ? Path.Combine(output, kv.Key + ".png") : output;
                    using (var bmp = v.CurrentImage(1)) bmp.Save(file, ImageFormat.Png);
                    if (snapshot != null) File.WriteAllBytes(snapshot, v.Snapshot(640, b.RangesText()));
                    Console.WriteLine(kv.Key + ": " + b.Points + " punti, calcolo " + t1 + " ms, totale " + sw.ElapsedMilliseconds + " ms, " + b.RangesText());
                    if (kv.Key == "table") Console.WriteLine(TableData.ToCsv(b));
                }
                catch (Exception ex) { bad++; Console.WriteLine(kv.Key + ": ERRORE " + ex.Message); }
            }
            return bad;
        }

        // Una domanda all'assistente senza finestra (con la vista pronta indicata come scena): stampa risposta, conti e scena
        static int AskCommand(string question, string preset)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string missing;
            var provider = AiSettings.Create(out missing);
            if (provider == null) { Console.WriteLine(missing); return 1; }
            var req = new AiRequest { System = Prompt.System() };
            string text = "Current scene (JSON):\n" + AiJson.Json.Serialize(Preset.Find(preset).Scene()) + "\nNotebook: " + AiJson.Json.Serialize(Step.Starter().Select(s => (object)s.ToJson(false)).ToList()) + "\nUser request:\n" + question;
            req.Messages.Add(new AiMessage("user", text));
            for (int round = 0; round < 5; round++)
            {
                var sw = Stopwatch.StartNew();
                var res = provider.Run(req, null, CancellationToken.None);
                if (!res.Ok) { Console.WriteLine(res.Error); return 1; }
                var r = AssistantParse.Parse(res.Text);
                Console.WriteLine("--- " + sw.Elapsed.TotalSeconds.ToString("0") + " s, JSON: " + r.IsJson + "\n" + r.Say);
                foreach (var s in r.Steps) Console.WriteLine("passo: " + AiJson.Json.Serialize(s));
                if (r.Scene != null)
                    try { Console.WriteLine("scena: " + SceneBuilder.Build(r.Scene, CancellationToken.None).Points + " punti\n" + JsonPretty.Format(r.Scene)); }
                    catch (Exception ex) { Console.WriteLine("scena NON valida: " + ex.Message + "\n" + JsonPretty.Format(r.Scene)); }
                if (r.PresetId != null) Console.WriteLine("vista: " + r.PresetId);
                if (r.Compute.Count == 0) return 0;
                string results = AssistantParse.RunCompute(r.Compute, CancellationToken.None);
                Console.WriteLine("conti:\n" + results);
                req.Messages.Add(new AiMessage("assistant", res.Text));
                req.Messages.Add(new AiMessage("user", "Results of the computations you asked for:\n" + results + "\nNow answer the user's request using these results."));
            }
            return 0;
        }

        public static void SetMainForm(Form f) { context.MainForm = f; }
    }

    // Impostazioni in %APPDATA%\CorbolZ\settings.txt, righe "chiave=valore"
    static class Settings
    {
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CorbolZ");
        static readonly string Path_ = Path.Combine(Dir, "settings.txt");
        static readonly Dictionary<string, string> values = new Dictionary<string, string>();

        public static void Load()
        {
            try
            {
                if (!File.Exists(Path_)) return;
                foreach (var ln in File.ReadAllLines(Path_, Encoding.UTF8))
                {
                    int i = ln.IndexOf('=');
                    if (i > 0) values[ln.Substring(0, i).Trim()] = ln.Substring(i + 1).Trim();
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(Path_, values.OrderBy(kv => kv.Key).Select(kv => kv.Key + "=" + kv.Value), new UTF8Encoding(false));
            }
            catch { }
        }

        public static string Get(string key, string def) { string v; return values.TryGetValue(key, out v) ? v : def; }
        public static void Remove(string key) { values.Remove(key); }
        public static int Get(string key, int def) { int v; return int.TryParse(Get(key, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def; }
        public static bool Get(string key, bool def) { string v = Get(key, ""); return v == "1" ? true : v == "0" ? false : def; }
        public static void Set(string key, string v) { values[key] = v ?? ""; }
        public static void Set(string key, int v) { values[key] = v.ToString(CultureInfo.InvariantCulture); }
        public static void Set(string key, bool v) { values[key] = v ? "1" : "0"; }
    }

    class MainForm : Form
    {
        // --- interfaccia ---
        readonly View4D view = new View4D();
        readonly ElementHost host = new ElementHost { Dock = DockStyle.Fill };
        readonly SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel2, SplitterWidth = 6 };
        readonly ToolStrip tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(6, 3, 6, 3), RenderMode = ToolStripRenderMode.System };
        readonly StatusStrip status = new StatusStrip { SizingGrip = true };
        readonly ToolStripStatusLabel stZeros = new ToolStripStatusLabel(), stInfo = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray }, stWarn = new ToolStripStatusLabel { ForeColor = Color.Firebrick };
        readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        readonly TabStrip docTabs = new TabStrip { Dock = DockStyle.Top };
        readonly ContextMenuStrip tabMenu = new ContextMenuStrip(), listMenu = new ContextMenuStrip();
        readonly TableLayoutPanel sliders = new TableLayoutPanel { Dock = DockStyle.Bottom, ColumnCount = 4, Height = 0, BackColor = Color.FromArgb(245, 247, 250), Padding = new Padding(8, 2, 8, 2) };
        readonly Panel chatBox = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(6), BackColor = Color.White };
        // le viste della scena, se ne ha più di una (la mappa della memoria: cervello in 3D o piatta)
        readonly FlowLayoutPanel viewBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false, Visible = false, BackColor = Color.FromArgb(245, 247, 250), Padding = new Padding(8, 5, 8, 5) };
        readonly TextBox input = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, AcceptsReturn = false };
        readonly Button btSend = new Button(), btStop = new Button(), btMic = new Button(), btAttach = new Button(), btNewChat = new Button();
        readonly Label lbAttach = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 0, ForeColor = Color.SteelBlue, Cursor = Cursors.Hand };
        readonly Label lbPick = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 0, AutoEllipsis = true, ForeColor = Color.FromArgb(40, 90, 190), Cursor = Cursors.Hand };
        readonly Label lbBusy = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 0, ForeColor = Color.DimGray };
        readonly Label lbService = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 28, AutoEllipsis = true, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft };
        readonly TextBox code = new TextBox { Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill, Font = new Font("Consolas", 10.5f), AcceptsTab = true, AcceptsReturn = true, MaxLength = 0 };
        readonly TreeView presetTree = new TreeView { Dock = DockStyle.Fill, HideSelection = false, FullRowSelect = true, ShowLines = false, ItemHeight = 30, Font = new Font("Segoe UI", 10.5f) };
        readonly RichTextBox presetText = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font("Segoe UI", 10.5f) };
        readonly StepView stepList = new StepView { Dock = DockStyle.Fill };
        readonly TextBox calcIn = new TextBox { Dock = DockStyle.Top, Font = new Font("Consolas", 12f) };
        readonly RichTextBox calcOut = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Font = new Font("Consolas", 11f) };
        readonly ToolStripButton tbUndo = new ToolStripButton(), tbRedo = new ToolStripButton();
        ToolStripButton tbSpin, tbDark;
        ToolStripDropDownButton moreButton;
        readonly ToolStripMenuItem mUpdAvail = new ToolStripMenuItem { Visible = false };
        TabPage pageChat, pageSteps;
        readonly ToolTip tips = new ToolTip();
        readonly System.Windows.Forms.Timer busyTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        readonly System.Windows.Forms.Timer animTimer = new System.Windows.Forms.Timer { Interval = 60 };
        readonly System.Windows.Forms.Timer spinTimer = new System.Windows.Forms.Timer { Interval = 40 };

        // --- stato ---
        List<Project> Projects { get { return docTabs.Docs; } }
        Project cur;
        readonly List<byte[]> attachments = new List<byte[]>();
        readonly List<string> attachmentNames = new List<string>();
        string localStatus;
        bool filling;                    // si sta riempiendo l'interfaccia: gli eventi dei controlli non contano
        PickInfo pick;

        class SliderRow { public SceneParam P; public TrackBar Bar; public Label Value; public Button Play; public int Steps, Dir = 1; public bool Playing; }
        readonly List<SliderRow> rows = new List<SliderRow>();
        readonly TrackBar[] rotBars = new TrackBar[3];
        readonly Label[] rotLabels = new Label[3];

        static string AutosavePath { get { return Path.Combine(Settings.Dir, "autosave.corbolz"); } }

        public MainForm(string open)
        {
            Text = "CorbolZ";
            Font = new Font("Segoe UI", 10f);
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;
            Size = new Size(Math.Max(1000, Settings.Get("win.w", 1400)), Math.Max(650, Settings.Get("win.h", 880)));
            StartPosition = FormStartPosition.CenterScreen;
            if (Settings.Get("win.max", false)) WindowState = FormWindowState.Maximized;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            host.Child = view;
            view.Dark = Settings.Get("view.dark", true);
            BuildToolbar();
            BuildPanels();

            status.Items.AddRange(new ToolStripItem[] { stZeros, stInfo, stWarn });
            split.Panel1.Controls.Add(host);
            split.Panel1.Controls.Add(sliders);
            split.Panel1.Controls.Add(viewBar);
            split.Panel2.Controls.Add(tabs);
            Controls.Add(split);
            Controls.Add(docTabs);
            Controls.Add(tools);
            Controls.Add(status);

            docTabs.TabSelected += Activate;
            docTabs.TabCloseRequested += p => CloseTab(p);
            docTabs.NewRequested += delegate { NewProject(true); };
            docTabs.Reordered += delegate { Autosave(); };
            docTabs.TabContextMenu += ShowTabMenu;
            docTabs.ListRequested += ShowTabList;

            cur = NewTabProject();
            Projects.Add(cur);
            docTabs.Active = cur;
            chatBox.Controls.Add(cur.Chat);

            view.Picked += OnPicked;
            view.Rotated4 += SyncRot;
            animTimer.Tick += delegate { Animate(); };
            spinTimer.Tick += delegate { Spin(); };
            busyTimer.Tick += delegate { UpdateBusy(); };
            Load += delegate
            {
                split.SplitterDistance = Math.Max(300, split.Width - Math.Max(380, Settings.Get("win.panel", 480)));
                bool restored = RestoreAutosave();
                if (open != null) OpenFile(open);
                if (!restored && open == null) StartProject(cur);
                FillAll();
                input.Focus();
                CheckZeros();
                Updater.Available += OnUpdateAvailable;
                if (Updater.Version != null) OnUpdateAvailable();
                else Updater.CheckIfDue(this);
            };
            FormClosed += delegate { Updater.Available -= OnUpdateAvailable; };
            FormClosing += OnClosing;
            KeyDown += OnKeyDown;
            Action<string> onLocal = st => { try { BeginInvoke((Action)(() => { localStatus = st; UpdateBusy(); })); } catch { } };
            LocalAi.Instance.StatusChanged += onLocal;
            FormClosed += delegate { LocalAi.Instance.StatusChanged -= onLocal; };
            UpdateTitle();
            UpdateUndo();
        }

        void OnUpdateAvailable()
        {
            if (Updater.Version == null) return;
            mUpdAvail.Text = L.F("Aggiorna a CorbolZ {0}…", "Update to CorbolZ {0}…", Updater.Version);
            mUpdAvail.Visible = true;
            moreButton.ForeColor = Color.DarkOrange;
            moreButton.ToolTipText = L.F("È disponibile CorbolZ {0}", "CorbolZ {0} is available", Updater.Version);
            Say(cur, "CorbolZ", L.F("È disponibile CorbolZ {0}: menu in alto a destra → Aggiorna.", "CorbolZ {0} is available: menu at the top right → Update.", Updater.Version), Color.DarkOrange);
        }

        // Il controllo in piccolo di RH, all'avvio: zeri trovati sulla retta contro N(T)
        void CheckZeros()
        {
            stZeros.Text = L.T("Calcolo gli zeri…", "Computing zeros…");
            ThreadPool.QueueUserWorkItem(delegate
            {
                Zeros.Get(2000);
                int n = Zeros.VerifiedCount, all = Zeros.Count;
                double t = Zeros.VerifiedT;
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        stZeros.Text = n == all ? L.F("✓ primi {0} zeri sulla retta (t < {1:0}), il conto N(T) torna", "✓ first {0} zeros on the line (t < {1:0}), N(T) matches", n, t)
                                                : L.F("{0} zeri trovati, {1} verificati con N(T)", "{0} zeros found, {1} verified with N(T)", all, n);
                        stZeros.ToolTipText = L.T("Zeri trovati come cambi di segno di Z(t), confrontati con il numero di zeri di tutta la striscia dato dall'argomento di ζ. In doppia precisione: un indizio, non una dimostrazione.",
                                                  "Zeros found as sign changes of Z(t), compared with the number of zeros in the whole strip from the argument of ζ. Double precision: evidence, not a proof.");
                        stZeros.ForeColor = n == all ? Color.SeaGreen : Color.DarkOrange;
                    }));
                }
                catch { }
            });
        }

        // --- costruzione dell'interfaccia ---

        ToolStripButton Tool(string text, string tip, EventHandler click)
        {
            var b = new ToolStripButton(text) { DisplayStyle = ToolStripItemDisplayStyle.Text, ToolTipText = tip };
            b.Click += click;
            tools.Items.Add(b);
            return b;
        }

        void BuildToolbar()
        {
            tools.Font = new Font("Segoe UI", 10f);
            Tool(L.T("Nuovo", "New"), L.T("Nuovo foglio in una scheda nuova (Ctrl+N)", "New sheet in a new tab (Ctrl+N)"), delegate { NewProject(true); });
            Tool(L.T("Apri…", "Open…"), L.T("Apri un foglio CorbolZ o una scena JSON (Ctrl+O)", "Open a CorbolZ sheet or a JSON scene (Ctrl+O)"), delegate { OpenDialog(); });
            Tool(L.T("Salva", "Save"), L.T("Salva scena, taccuino e conversazione (Ctrl+S)", "Save scene, notebook and conversation (Ctrl+S)"), delegate { Save(cur, false); });
            Tool(L.T("Salva con nome…", "Save as…"), L.T("Salva con un altro nome (Ctrl+Maiusc+S)", "Save under another name (Ctrl+Shift+S)"), delegate { Save(cur, true); });
            tools.Items.Add(new ToolStripSeparator());
            tbUndo.Text = L.T("Annulla", "Undo"); tbUndo.ToolTipText = L.T("Torna alla scena precedente (Ctrl+Z)", "Back to the previous scene (Ctrl+Z)");
            tbRedo.Text = L.T("Ripeti", "Redo"); tbRedo.ToolTipText = "Ctrl+Y";
            tbUndo.Click += delegate { Undo(); };
            tbRedo.Click += delegate { Redo(); };
            tools.Items.Add(tbUndo);
            tools.Items.Add(tbRedo);
            tools.Items.Add(new ToolStripSeparator());
            Tool(L.T("Prospettiva", "Perspective"), "1", delegate { view.SetView(View4D.View.Iso); });
            Tool(L.T("Fronte", "Front"), "2", delegate { view.SetView(View4D.View.Front); });
            Tool(L.T("Alto", "Top"), "3", delegate { view.SetView(View4D.View.Top); });
            Tool(L.T("Destra", "Right"), "4", delegate { view.SetView(View4D.View.Right); });
            Tool(L.T("Inquadra", "Fit"), L.T("Inquadra tutto (doppio clic sulla vista)", "Fit everything (double-click the view)"), delegate { view.ZoomToFit(); });
            tbSpin = Tool(L.T("Gira", "Spin"), L.T("Fa girare la scena; se ha la quarta dimensione, ruota in 4D (G)", "Spins the scene; if it has a fourth dimension, rotates in 4D (G)"), delegate { ToggleSpin(); });
            tbDark = Tool(L.T("Sfondo scuro", "Dark background"), L.T("Sfondo scuro o chiaro", "Dark or light background"), delegate
            {
                view.Dark = tbDark.Checked = !view.Dark;
                Settings.Set("view.dark", view.Dark);
                Settings.Save();
            });
            tbDark.Checked = view.Dark;
            tools.Items.Add(new ToolStripSeparator());
            Tool(L.T("Copia immagine", "Copy image"), L.T("Copia la vista negli appunti", "Copy the view to the clipboard"), delegate { using (var b = view.CurrentImage(1.5)) Clipboard.SetImage(b); });
            Tool(L.T("Salva immagine…", "Save image…"), L.T("Salva la vista in PNG", "Save the view as PNG"), delegate { SaveImage(); });

            var more = moreButton = new ToolStripDropDownButton("⋯") { Alignment = ToolStripItemAlignment.Right, ShowDropDownArrow = false, ToolTipText = L.T("Altro", "More") };
            more.DropDownItems.Add(L.T("Assistente IA…", "AI assistant…"), null, delegate { AiSettingsForm.ShowFor(this); UpdateService(); });
            more.DropDownItems.Add(Corbol.Link.OpenInMenu(L.T("Manda i dati a", "Send the data to"), null, () =>
                cur != null && cur.Built != null ? new Corbol.LinkContent(cur.Title, TableData.ToCsv(cur.Built), "table") : new Corbol.LinkContent("", "", "none")));
            more.DropDownItems.Add(Corbol.Link.OpenInMenu(L.T("App Corbol", "Corbol apps"), null));
            var lang = new ToolStripMenuItem("Lingua / Language");
            var auto = new ToolStripMenuItem(L.T("Automatica (lingua di Windows)", "Automatic (Windows language)")) { Checked = L.Setting == "auto" };
            auto.Click += delegate { SetLanguage("auto"); };
            lang.DropDownItems.Add(auto);
            foreach (var l in L.All())
            {
                var lc = l.Code;
                var it = new ToolStripMenuItem(l.Name) { Checked = L.Setting == lc };
                it.Click += delegate { SetLanguage(lc); };
                lang.DropDownItems.Add(it);
            }
            more.DropDownItems.Add(lang);
            more.DropDownItems.Add(new ToolStripSeparator());
            mUpdAvail.Font = new Font(mUpdAvail.Font, FontStyle.Bold);
            mUpdAvail.Click += delegate { Updater.Offer(this); };
            more.DropDownItems.Add(mUpdAvail);
            more.DropDownItems.Add(L.T("Controlla aggiornamenti", "Check for updates"), null, delegate { Updater.Check(this, true); });
            var autoUpd = new ToolStripMenuItem(L.T("Controlla automaticamente (una volta al giorno)", "Check automatically (once a day)")) { Checked = Updater.Auto, CheckOnClick = true };
            autoUpd.CheckedChanged += delegate
            {
                Updater.Auto = autoUpd.Checked;
                if (autoUpd.Checked) Updater.Check(this, false);
            };
            more.DropDownItems.Add(autoUpd);
            more.DropDownItems.Add(L.T("Guida (wiki)", "Guide (wiki)"), null, delegate { Updater.OpenUrl(AppVersion.RepoUrl + "/wiki" + (L.Code == "it" ? "" : "/English")); });
            more.DropDownItems.Add(L.T("Pagina del progetto (GitHub)", "Project page (GitHub)"), null, delegate { Updater.OpenUrl(AppVersion.RepoUrl); });
            more.DropDownItems.Add(L.T("Informazioni su CorbolZ", "About CorbolZ"), null, delegate
            {
                MessageBox.Show(this, "CorbolZ " + AppVersion.Text + "\n" + AppVersion.Copyright + "\n\n" +
                    L.T("L'ipotesi di Riemann in un piano cartesiano multidimensionale.\n\nTrascina per ruotare · Ctrl+trascina per ruotare nella quarta dimensione · tasto destro per spostare · rotellina per lo zoom · clic su un punto per leggerne le coordinate.\n\nL'ipotesi di Riemann è un problema aperto: CorbolZ la esplora, non la dimostra.",
                        "The Riemann hypothesis in a multidimensional Cartesian space.\n\nDrag to rotate · Ctrl+drag to rotate in the fourth dimension · right button to pan · wheel to zoom · click a point to read its coordinates.\n\nThe Riemann hypothesis is an open problem: CorbolZ explores it, it does not prove it."),
                    "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            tools.Items.Add(more);
        }

        Button Btn(string text, string tip, EventHandler click)
        {
            var b = new Button { Text = text, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 4) };
            if (tip != null) tips.SetToolTip(b, tip);
            b.Click += click;
            return b;
        }

        static TableLayoutPanel Bar(int cols, int rowCount, int height, params Control[] items)
        {
            var bar = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = height, ColumnCount = cols, RowCount = rowCount, Padding = new Padding(0, 6, 0, 0) };
            for (int i = 0; i < cols; i++) bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cols));
            for (int i = 0; i < rowCount; i++) bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rowCount));
            for (int i = 0; i < items.Length; i++) bar.Controls.Add(items[i], i % cols, i / cols);
            return bar;
        }

        void BuildPanels()
        {
            tabs.Font = new Font("Segoe UI", 10f);
            // --- assistente ---
            pageChat = new TabPage(L.T("Assistente", "Assistant")) { Padding = new Padding(6) };
            btSend.Text = L.T("Chiedi", "Ask");
            btStop.Text = L.T("Ferma", "Stop");
            btMic.Text = "🎤 " + L.T("Detta", "Dictate");
            btAttach.Text = "📎 " + L.T("Allega", "Attach");
            btNewChat.Text = L.T("Nuova chat", "New chat");
            tips.SetToolTip(btSend, L.T("Chiedi all'assistente (Invio; Maiusc+Invio per andare a capo)", "Ask the assistant (Enter; Shift+Enter for a new line)"));
            tips.SetToolTip(btMic, L.T("Detta la richiesta (dettatura vocale di Windows, Win+H)", "Dictate the request (Windows voice typing, Win+H)"));
            tips.SetToolTip(btAttach, L.T("Allega una foto o uno schizzo (anche con Ctrl+V)", "Attach a photo or a sketch (Ctrl+V works too)"));
            tips.SetToolTip(btNewChat, L.T("Dimentica la conversazione (scena e taccuino restano)", "Forget the conversation (scene and notebook stay)"));
            btStop.Visible = false;
            btSend.Click += delegate { Send(); };
            btStop.Click += delegate { if (cur.AiCancel != null) cur.AiCancel.Cancel(); };
            btMic.Click += delegate { Dictate(); };
            btAttach.Click += delegate { Attach(); };
            btNewChat.Click += delegate { if (cur.AiCancel != null) return; cur.History.Clear(); cur.Chat.Clear(); Welcome(cur); };
            lbAttach.Click += delegate { attachments.Clear(); attachmentNames.Clear(); UpdateAttach(); };
            lbPick.Click += delegate { OnPicked(null); };
            input.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && !e.Shift) { e.SuppressKeyPress = true; Send(); } };
            var bottom = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 52, ColumnCount = 4, RowCount = 1, Padding = new Padding(0, 6, 0, 0) };
            for (int i = 0; i < 4; i++) bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            foreach (var b in new[] { btAttach, btMic, btNewChat, btSend, btStop }) { b.Dock = DockStyle.Fill; b.Margin = new Padding(0, 0, 6, 0); }
            btSend.Margin = btStop.Margin = new Padding(0);
            btSend.Font = btStop.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            var sendBox = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            sendBox.Controls.Add(btSend);
            sendBox.Controls.Add(btStop);
            bottom.Controls.Add(btAttach, 0, 0); bottom.Controls.Add(btMic, 1, 0); bottom.Controls.Add(btNewChat, 2, 0); bottom.Controls.Add(sendBox, 3, 0);
            var inputPanel = new Panel { Dock = DockStyle.Bottom, Height = 110, Padding = new Padding(0, 6, 0, 0) };
            inputPanel.Controls.Add(input);
            input.Font = new Font("Segoe UI", 11f);
            pageChat.Controls.Add(chatBox);
            pageChat.Controls.Add(lbBusy);
            pageChat.Controls.Add(inputPanel);
            pageChat.Controls.Add(lbAttach);
            pageChat.Controls.Add(lbPick);
            pageChat.Controls.Add(bottom);
            pageChat.Controls.Add(lbService);
            lbService.SendToBack();
            lbBusy.BringToFront(); chatBox.BringToFront();
            UpdateService();
            Activated += delegate { UpdateService(); };

            // --- viste pronte ---
            var pageViews = new TabPage(L.T("Viste", "Views")) { Padding = new Padding(6) };
            string group = null;
            TreeNode gn = null;
            foreach (var p in Preset.All())
            {
                if (p.Group != group) { group = p.Group; gn = presetTree.Nodes.Add(group.ToUpper()); gn.ForeColor = Color.DimGray; }
                gn.Nodes.Add(new TreeNode(p.Title) { Tag = p });
            }
            presetTree.ExpandAll();
            presetTree.AfterSelect += (s, e) =>
            {
                var p = e.Node.Tag as Preset;
                if (filling) return;
                if (p == null) return;
                ShowPresetText(p);
                if (e.Action != TreeViewAction.Unknown) LoadPreset(p);
            };
            var viewSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 6 };
            viewSplit.Panel1.Controls.Add(presetTree);
            var ptBox = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Padding = new Padding(8) };
            ptBox.Controls.Add(presetText);
            viewSplit.Panel2.Controls.Add(ptBox);
            pageViews.Controls.Add(viewSplit);
            viewSplit.SizeChanged += delegate { try { if (viewSplit.Height > 200) viewSplit.SplitterDistance = (int)(viewSplit.Height * 0.62); } catch { } };

            // --- taccuino ---
            pageSteps = new TabPage(L.T("Taccuino", "Notebook")) { Padding = new Padding(6) };
            var stepHelp = new Label
            {
                Dock = DockStyle.Top, Height = 72, ForeColor = Color.DimGray,
                Text = L.T("Il filo del ragionamento, un passo alla volta. Ogni passo dice che cosa vale davvero. Doppio clic: mostra la sua scena.", "The thread of the reasoning, one step at a time. Each step states what it is really worth. Double-click: show its scene.")
            };
            stepList.Opened += delegate { ShowStepScene(); };
            var critic = Btn(L.T("Cerca la falla (IA)", "Find the flaw (AI)"), L.T("L'assistente controlla il ragionamento passo per passo e cerca lacune ed errori", "The assistant checks the reasoning step by step, looking for gaps and errors"), delegate { AskCritic(); });
            critic.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            pageSteps.Controls.Add(stepList);
            pageSteps.Controls.Add(stepHelp);
            pageSteps.Controls.Add(Bar(2, 3, 126,
                critic,
                Btn(L.T("Mostra la scena", "Show scene"), L.T("Apre la scena legata al passo", "Opens the scene linked to the step"), delegate { ShowStepScene(); }),
                Btn(L.T("Nuovo passo…", "New step…"), L.T("Aggiunge un passo a mano, con la scena attuale se vuoi", "Adds a step by hand, with the current scene if you like"), delegate { EditStep(null); }),
                Btn(L.T("Modifica…", "Edit…"), null, delegate { if (SelectedStep() != null) EditStep(SelectedStep()); }),
                Btn(L.T("Elimina", "Delete"), null, delegate { DeleteStep(); }),
                Btn(L.T("Esporta (Markdown)…", "Export (Markdown)…"), L.T("Salva il taccuino come testo", "Save the notebook as text"), delegate { ExportSteps(); })));
            stepList.BringToFront();

            // --- calcolatrice ---
            var pageCalc = new TabPage(L.T("Calcola", "Calculate")) { Padding = new Padding(6) };
            var calcHelp = new Label
            {
                Dock = DockStyle.Top, Height = 70, ForeColor = Color.DimGray,
                Text = L.T("Scrivi una formula e premi Invio. Esempi:  zeta(0.5+14.1347i)   count(0,1,0.5,100)   g(1000)   psiN(1000,500)-psi(1000)   rootdh(0.8+85.7i)",
                           "Type a formula and press Enter. Examples:  zeta(0.5+14.1347i)   count(0,1,0.5,100)   g(1000)   psiN(1000,500)-psi(1000)   rootdh(0.8+85.7i)")
            };
            calcIn.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Calc(); } };
            var calcGap = new Panel { Dock = DockStyle.Top, Height = 8 };
            pageCalc.Controls.Add(calcOut);
            pageCalc.Controls.Add(calcGap);
            pageCalc.Controls.Add(calcIn);
            pageCalc.Controls.Add(calcHelp);
            calcOut.BringToFront();

            // --- scena (JSON) ---
            var pageCode = new TabPage("JSON") { Padding = new Padding(6) };
            var codeHelp = new Label
            {
                Dock = DockStyle.Top, Height = 48, ForeColor = Color.DimGray,
                Text = L.T("La scena com'è descritta. Puoi cambiarla a mano e premere Applica (Ctrl+Invio).", "The scene as described. You can edit it by hand and press Apply (Ctrl+Enter).")
            };
            code.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && e.Control) { e.SuppressKeyPress = true; ApplyCode(); } };
            pageCode.Controls.Add(code);
            pageCode.Controls.Add(codeHelp);
            pageCode.Controls.Add(Bar(2, 1, 48, Btn(L.T("Copia", "Copy"), null, delegate { if (code.Text.Length > 0) Clipboard.SetText(code.Text); }), Btn(L.T("Applica", "Apply"), null, delegate { ApplyCode(); })));
            code.BringToFront();

            tabs.TabPages.AddRange(new[] { pageChat, pageViews, pageSteps, pageCalc, pageCode });
        }

        // --- cursori dei parametri e della quarta dimensione ---

        static int StepsOf(SceneParam p) { return (int)Math.Max(1, Math.Min(4000, Math.Round((p.Max - p.Min) / p.Step))); }

        void FillSliders()
        {
            var ps = cur.Built != null ? cur.Built.Params : new List<SceneParam>();
            bool w = cur.Built != null && cur.Built.HasW;
            // stessi parametri: si aggiornano solo i valori (altrimenti il cursore sfuggirebbe da sotto il mouse)
            bool same = rows.Count == ps.Count && (rotBars[0] != null) == w && rows.Select(r => r.P.Name + r.P.Min + r.P.Max + r.P.Step + r.P.Label).SequenceEqual(ps.Select(p => p.Name + p.Min + p.Max + p.Step + p.Label));
            if (same)
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    rows[i].P = ps[i];
                    if (!rows[i].Bar.Capture && !rows[i].Playing && !cur.BuildPending) SetRow(rows[i], ps[i].Value);
                }
                SyncRot();
                return;
            }
            animTimer.Stop();
            filling = true;
            sliders.SuspendLayout();
            foreach (Control c in sliders.Controls.Cast<Control>().ToList()) c.Dispose();
            sliders.Controls.Clear();
            sliders.RowStyles.Clear(); sliders.ColumnStyles.Clear();
            rows.Clear();
            for (int i = 0; i < 3; i++) { rotBars[i] = null; rotLabels[i] = null; }
            sliders.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230 * DeviceDpiScale));
            sliders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            sliders.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90 * DeviceDpiScale));
            sliders.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48 * DeviceDpiScale));
            int rowH = (int)(36 * DeviceDpiScale), n = 0;
            foreach (var p in ps)
            {
                var row = new SliderRow { P = p, Steps = StepsOf(p) };
                row.Bar = NewBar(row.Steps);
                row.Value = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
                row.Play = new Button { Text = "▶", Dock = DockStyle.Fill, Margin = new Padding(2) };
                tips.SetToolTip(row.Play, L.T("Anima il parametro", "Animate the parameter"));
                SetRow(row, p.Value);
                var r = row;
                row.Bar.MouseDown += delegate { PushUndo(cur); };
                row.Bar.ValueChanged += delegate { if (!filling) ParamChanged(r); };
                row.Play.Click += delegate
                {
                    r.Playing = !r.Playing;
                    r.Play.Text = r.Playing ? "■" : "▶";
                    if (r.Playing) { PushUndo(cur); animTimer.Start(); }
                    else if (!code.Focused) UpdateCode(cur);
                };
                AddRow(n++, p.Label, row.Bar, row.Value, row.Play, rowH);
                rows.Add(row);
            }
            if (w)
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    rotBars[i] = NewBar(360);
                    rotLabels[i] = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = Color.FromArgb(200, 110, 0) };
                    rotBars[i].ValueChanged += delegate
                    {
                        if (filling) return;
                        var r4 = view.Rot4;
                        r4[k] = rotBars[k].Value - 180;
                        rotLabels[k].Text = r4[k].ToString("0") + "°";
                        view.Rot4 = r4;
                    };
                    AddRow(n++, L.F("Rotazione 4D, piano {0}", "4D rotation, plane {0}", new[] { "XW", "YW", "ZW" }[i]), rotBars[i], rotLabels[i], null, rowH);
                }
            sliders.RowCount = Math.Max(1, n);
            sliders.Height = n == 0 ? 0 : n * rowH + 6;
            sliders.ResumeLayout(true);
            filling = false;
            SyncRot();
        }

        float DeviceDpiScale { get { using (var g = CreateGraphics()) return g.DpiX / 96f; } }

        static TrackBar NewBar(int steps)
        {
            return new TrackBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = steps, TickStyle = TickStyle.None, LargeChange = Math.Max(1, steps / 20), AutoSize = false, Margin = new Padding(0, 4, 0, 0) };
        }

        void AddRow(int n, string label, TrackBar bar, Label value, Button play, int rowH)
        {
            sliders.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));
            sliders.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 0, n);
            sliders.Controls.Add(bar, 1, n);
            sliders.Controls.Add(value, 2, n);
            if (play != null) sliders.Controls.Add(play, 3, n);
        }

        void SetRow(SliderRow r, double value)
        {
            bool was = filling;
            filling = true;
            r.Bar.Value = (int)Math.Max(0, Math.Min(r.Steps, Math.Round((value - r.P.Min) / (r.P.Max - r.P.Min) * r.Steps)));
            r.Value.Text = r.P.ValueText;
            filling = was;
        }

        void ParamChanged(SliderRow r)
        {
            double v = r.P.Min + (r.P.Max - r.P.Min) * r.Bar.Value / r.Steps;
            v = Math.Round(v, 9);
            r.P.Value = v;
            r.Value.Text = r.P.ValueText;
            var l = AiJson.Get(cur.Scene, "params") as System.Collections.IList;
            if (l == null) return;
            foreach (var o in l)
            {
                var d = o as IDictionary<string, object>;
                if (d != null && AiJson.Str(d, "name") == r.P.Name) { d["value"] = v; break; }
            }
            if (!PrivateScene) cur.Dirty = true;   // la mappa della memoria si guarda soltanto: niente "da salvare"
            UpdateTitle();
            Rebuild(cur);
        }

        void Animate()
        {
            var playing = rows.Where(r => r.Playing).ToList();
            if (playing.Count == 0) { animTimer.Stop(); return; }
            if (cur.Building) return;   // si va al passo con cui la scena si costruisce
            foreach (var r in playing)
            {
                int d = Math.Max(1, r.Steps / 200) * r.Dir, v = r.Bar.Value + d;
                if (v > r.Steps) { v = r.Steps; r.Dir = -1; }
                if (v < 0) { v = 0; r.Dir = 1; }
                r.Bar.Value = v;
            }
        }

        void StopAnimations()
        {
            bool was = rows.Any(r => r.Playing);
            foreach (var r in rows) { r.Playing = false; r.Play.Text = "▶"; }
            animTimer.Stop();
            if (was && !code.Focused) UpdateCode(cur);
        }

        void SyncRot()
        {
            if (rotBars[0] == null) return;
            bool was = filling;
            filling = true;
            var r4 = view.Rot4;
            for (int i = 0; i < 3; i++)
            {
                double a = View4D.Wrap(r4[i]);
                rotBars[i].Value = (int)Math.Max(0, Math.Min(360, Math.Round(a + 180)));
                rotLabels[i].Text = a.ToString("0") + "°";
            }
            filling = was;
        }

        void ToggleSpin()
        {
            tbSpin.Checked = !tbSpin.Checked;
            if (tbSpin.Checked) spinTimer.Start(); else spinTimer.Stop();
        }

        void Spin()
        {
            if (view.Scene == null) return;
            var c = view.Camera;
            if (view.Scene.HasW)
            {
                var r = view.Rot4;
                r[0] = View4D.Wrap(r[0] + 0.5); r[2] = View4D.Wrap(r[2] + 1.0);
                view.Rot4 = r;
                SyncRot();
            }
            else view.OrbitBy(0.6);
        }

        // --- scena ---

        // Costruisce in background e, se riesce, mostra. done(null) = riuscito, done(errore) = la scena di prima resta
        void Build(Project p, object scene, bool keepView, Action<string> done)
        {
            int gen = ++p.BuildGen;
            if (p.BuildCancel != null) p.BuildCancel.Cancel();
            var cts = p.BuildCancel = new CancellationTokenSource();
            cts.CancelAfter(90000);
            p.Building = true;
            p.BuildPending = false;
            if (p == cur) stInfo.Text = L.T("Calcolo della scena…", "Computing the scene…");
            docTabs.Invalidate();
            var prev = keepView ? p.Built : null;
            var sw = Stopwatch.StartNew();
            ThreadPool.QueueUserWorkItem(delegate
            {
                BuiltScene b = null;
                string err = null;
                try { b = SceneBuilder.Build(scene, cts.Token, prev); }
                catch (OperationCanceledException) { err = L.T("la scena è troppo pesante: più di 90 secondi di calcolo", "the scene is too heavy: more than 90 seconds of computation"); }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (gen != p.BuildGen) return;
                        p.Building = false;
                        docTabs.Invalidate();
                        if (err == null)
                        {
                            p.Built = b;
                            p.Seconds = sw.Elapsed.TotalSeconds;
                            if (p == cur)
                            {
                                bool first = view.Scene == null;
                                view.SetScene(b, keepView && !first);
                                FillSliders();
                                FillViews();
                            }
                            else if (!keepView) p.Camera = null;
                        }
                        if (p == cur) ShowStats();
                        if (done != null) done(err);
                        if (p.BuildPending && err == null) { p.BuildPending = false; Rebuild(p); }
                    }));
                }
                catch { }
            });
        }

        // La stessa scena con altri valori dei parametri: se un calcolo è in corso se ne fa un altro alla fine
        void Rebuild(Project p)
        {
            if (p.Building) { p.BuildPending = true; return; }
            // la copia: l'interfaccia può cambiare i parametri mentre si calcola
            object copy = AiJson.Parse(AiJson.Json.Serialize(p.Scene));
            Build(p, copy, true, err =>
            {
                stWarn.Text = p == cur && err != null ? err : "";
                if (p == cur && !p.BuildPending && !code.Focused && !rows.Any(r => r.Playing)) UpdateCode(p);   // mentre si anima no: alla fine
            });
        }

        // Nuova scena nella scheda p (con annulla)
        void SetScene(Project p, object scene, string name, Action<string> done)
        {
            if (p == cur) StopAnimations();
            Build(p, scene, false, err =>
            {
                if (err == null)
                {
                    PushUndo(p);
                    p.Scene = scene;
                    if (!string.IsNullOrEmpty(name)) p.Name = SafeName(name);
                    p.Dirty = true;
                    if (p == cur) { OnPicked(null); FillViews(); }
                    UpdateCode(p);
                    UpdateTitle();
                    Autosave();
                }
                if (p == cur) stWarn.Text = "";
                if (done != null) done(err);
            });
        }

        void LoadPreset(Preset ps)
        {
            var p = cur;
            if (p.AiCancel != null) { stWarn.Text = L.T("L'assistente sta lavorando: aspetta o premi Ferma.", "The assistant is working: wait or press Stop."); return; }
            SetScene(p, ps.Scene(), p.Name.Length == 0 || Preset.All().Any(x => x.Title == p.Name) || Preset.All().Any(x => SafeName(x.Title) == p.Name) ? ps.Title : null, err =>
            {
                if (err != null) MessageBox.Show(this, err, "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            });
        }

        void ShowPresetText(Preset p)
        {
            presetText.Clear();
            presetText.SelectionFont = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            presetText.AppendText(p.Title + "\n\n");
            presetText.SelectionFont = new Font("Segoe UI", 10.5f);
            presetText.AppendText(p.Text);
            presetText.SelectionStart = 0;
            presetText.ScrollToCaret();
        }

        void ShowStats()
        {
            var b = cur.Built;
            if (cur.Building) { stInfo.Text = L.T("Calcolo della scena…", "Computing the scene…"); return; }
            if (b == null) { stInfo.Text = ""; return; }
            stInfo.Text = pick != null ? pick.Text(b) : L.F("{0} punti · {1} dimensioni + colore · calcolata in {2:0.0} s", "{0} points · {1} dimensions + colour · computed in {2:0.0} s", b.Points, b.HasW ? 4 : 3, cur.Seconds);
        }

        // I pulsanti delle viste, quando la scena ne ha più di una
        void FillViews()
        {
            var names = SceneBuilder.ViewNames(cur.Scene);
            int shown = SceneBuilder.Shown(cur.Scene);
            viewBar.SuspendLayout();
            if (!viewBar.Controls.Cast<Control>().Select(c => c.Text).SequenceEqual(names))
            {
                foreach (var c in viewBar.Controls.Cast<Control>().ToList()) c.Dispose();
                for (int i = 0; i < names.Count; i++)
                {
                    int k = i;
                    // AutoCheck spento: il pulsante si accende quando la vista c'è davvero
                    var b = new RadioButton { Text = names[i], Appearance = Appearance.Button, AutoCheck = false, AutoSize = true, FlatStyle = FlatStyle.System, Padding = new Padding(8, 2, 8, 2), Margin = new Padding(0, 0, 6, 0), TabStop = false };
                    b.Click += delegate { ShowView(k); };
                    viewBar.Controls.Add(b);
                }
            }
            for (int i = 0; i < viewBar.Controls.Count; i++) ((RadioButton)viewBar.Controls[i]).Checked = i == shown;
            viewBar.Visible = names.Count > 1;
            viewBar.ResumeLayout();
        }

        // Cambia solo come si guarda la scena: niente annulla e la scheda non diventa "da salvare"
        void ShowView(int k)
        {
            var p = cur;
            var scene = p.Scene as IDictionary<string, object>;
            if (scene == null || p.AiCancel != null || k == SceneBuilder.Shown(scene)) return;
            var copy = new Dictionary<string, object>(scene);
            copy["show"] = k;
            StopAnimations();
            Build(p, copy, false, err =>
            {
                if (err == null && p.Scene == scene)
                {
                    bool typed = p == cur ? code.Modified : p.CodeModified;
                    p.Scene = copy;
                    if (!typed) UpdateCode(p);
                }
                if (p != cur) return;
                stWarn.Text = err ?? "";
                OnPicked(null);
                FillViews();
            });
        }

        // Un punto con la sua scheda: domanda e risposta nel riquadro dell'assistente. Solo da leggere: non entrano
        // nella conversazione (History), quindi con la prossima richiesta non partono.
        void SayCard(Project p, PickInfo pi)
        {
            var c = pi.Card;
            if (c == null || c.Length < 2) return;
            tabs.SelectedTab = pageChat;
            if (p.LastCard != null && p.LastCard.SequenceEqual(c) && p.Chat.TextLength == p.LastCardEnd) return;   // ancora lo stesso punto
            Say(p, "● " + c[0], c[1], Color.FromArgb(40, 90, 190));
            if (c.Length > 2 && !string.IsNullOrEmpty(c[2]))
            {
                p.Chat.SelectionColor = Color.Gray;
                p.Chat.AppendText(c[2] + "\n");
                p.Chat.ScrollToCaret();
            }
            p.LastCard = c;
            p.LastCardEnd = p.Chat.TextLength;
        }

        void OnPicked(PickInfo pi)
        {
            pick = pi;
            if (pi != null) SayCard(cur, pi);
            lbPick.Height = pi != null ? 26 : 0;
            lbPick.Text = pi != null ? L.T("Punto: ", "Point: ") + pi.Text(cur.Built) + L.T("   (clic per toglierlo)", "   (click to clear)") : "";
            ShowStats();
        }

        void UpdateCode(Project p)
        {
            string t = p.Scene == null ? "" : JsonPretty.Format(p.Scene).Replace("\n", "\r\n");
            if (p == cur) { code.Text = t; code.Modified = false; }
            else { p.CodeText = t; p.CodeModified = false; }
        }

        void ApplyCode()
        {
            object scene;
            try { scene = AiJson.Json.DeserializeObject(code.Text); }
            catch (Exception ex) { MessageBox.Show(this, L.T("JSON non valido:", "Invalid JSON:") + "\n" + ex.Message, "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            var p = cur;
            if (p.AiCancel != null) { stWarn.Text = L.T("L'assistente sta lavorando: aspetta o premi Ferma.", "The assistant is working: wait or press Stop."); return; }
            SetScene(p, scene, null, err =>
            {
                if (err != null) { if (p == cur) MessageBox.Show(this, err, "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                p.History.Add(new AiMessage("user", "(I edited the scene JSON by hand; the current scene below includes my changes.)"));
                p.History.Add(new AiMessage("assistant", "OK."));
            });
        }

        void SaveImage()
        {
            using (var dlg = new SaveFileDialog { Filter = "PNG (*.png)|*.png", FileName = SafeName(cur.Title) + ".png", InitialDirectory = LastDir() })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { using (var b = view.CurrentImage(2)) b.Save(dlg.FileName, ImageFormat.Png); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        // --- calcolatrice ---

        CancellationTokenSource calcCancel;

        void Calc()
        {
            string f = calcIn.Text.Trim();
            if (f.Length == 0) return;
            if (calcCancel != null) calcCancel.Cancel();
            var cts = calcCancel = new CancellationTokenSource();
            cts.CancelAfter(60000);
            calcIn.SelectAll();
            ThreadPool.QueueUserWorkItem(delegate
            {
                string res;
                var sw = Stopwatch.StartNew();
                Expr.Token = cts.Token;
                try { res = Expr.Format(Expr.Constant(f)); }
                catch (OperationCanceledException) { res = L.T("interrotto (troppo lungo)", "stopped (too long)"); }
                catch (AggregateException ex) { res = ex.Flatten().InnerExceptions[0].Message; }
                catch (Exception ex) { res = ex.Message; }
                finally { Expr.Token = CancellationToken.None; }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        calcOut.SelectionStart = calcOut.TextLength;
                        calcOut.SelectionColor = Color.DimGray;
                        calcOut.AppendText(f + "\n");
                        calcOut.SelectionColor = Color.Black;
                        calcOut.AppendText("  = " + res + (sw.ElapsedMilliseconds > 500 ? "   (" + (sw.ElapsedMilliseconds / 1000.0).ToString("0.0") + " s)" : "") + "\n\n");
                        calcOut.ScrollToCaret();
                    }));
                }
                catch { }
            });
        }

        // --- taccuino ---

        Step SelectedStep() { return stepList.SelectedIndex >= 0 && stepList.SelectedIndex < cur.Steps.Count ? cur.Steps[stepList.SelectedIndex] : null; }

        void FillSteps()
        {
            if (cur == null) return;
            stepList.SetSteps(cur.Steps);
            if (pageSteps != null) pageSteps.Text = L.T("Taccuino", "Notebook") + (cur.Steps.Count > 0 ? " (" + cur.Steps.Count + ")" : "");
        }

        void ShowStepScene()
        {
            var s = SelectedStep();
            if (s == null) return;
            if (s.Scene == null) { stInfo.Text = L.T("Questo passo non ha una scena.", "This step has no scene."); return; }
            if (cur.AiCancel != null) return;
            var p = cur;
            SetScene(p, AiJson.Parse(AiJson.Json.Serialize(s.Scene)), null, err => { if (err != null && p == cur) stWarn.Text = err; });
        }

        void EditStep(Step s)
        {
            bool isNew = s == null;
            using (var f = new Form
            {
                Text = isNew ? L.T("Nuovo passo", "New step") : L.T("Modifica passo", "Edit step"), StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(620, 470),
                MinimumSize = new Size(480, 400), ShowInTaskbar = false, MaximizeBox = false, MinimizeBox = false, Font = Font, BackColor = Color.White
            })
            {
                var lay = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(14) };
                lay.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130)); lay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                foreach (float h in new[] { 36f, 0f, 36f, 36f, 36f, 48f }) lay.RowStyles.Add(h > 0 ? new RowStyle(SizeType.Absolute, h) : new RowStyle(SizeType.Percent, 100));
                var title = new TextBox { Dock = DockStyle.Fill, Text = isNew ? "" : s.Title };
                var text = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true, Text = isNew ? "" : s.Text.Replace("\r", "").Replace("\n", "\r\n") };
                var stat = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (var x in Step.Statuses) stat.Items.Add(Step.StatusText(x));
                stat.SelectedIndex = Array.IndexOf(Step.Statuses, isNew ? "idea" : s.Status);
                var dh = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
                dh.Items.Add(L.T("superata: non varrebbe per D–H", "passed: would not apply to D–H")); dh.Items.Add(L.T("non superata: varrebbe anche per D–H", "failed: would also apply to D–H")); dh.Items.Add(L.T("non si applica", "not applicable"));
                dh.SelectedIndex = Array.IndexOf(Step.DhValues, isNew ? "na" : s.Dh);
                var sc = new CheckBox { Dock = DockStyle.Fill, Text = L.T("Lega la scena che si vede ora", "Link the scene now on screen"), Checked = isNew, Enabled = cur.Scene != null };
                Action<int, string, Control> add = (r, l, c) => { lay.Controls.Add(new Label { Text = l, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, r); lay.Controls.Add(c, 1, r); };
                add(0, L.T("Titolo", "Title"), title); add(1, L.T("Testo", "Text"), text); add(2, L.T("Che cos'è", "What it is"), stat); add(3, L.T("Prova D–H", "D–H test"), dh); add(4, "", sc);
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Size = new Size(96, 34) };
                var cancel = new Button { Text = L.T("Annulla", "Cancel"), DialogResult = DialogResult.Cancel, Size = new Size(96, 34) };
                var fl = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
                fl.Controls.Add(cancel); fl.Controls.Add(ok);
                lay.Controls.Add(fl, 1, 5);
                f.Controls.Add(lay);
                f.AcceptButton = null; f.CancelButton = cancel;
                if (f.ShowDialog(this) != DialogResult.OK || title.Text.Trim().Length == 0) return;
                PushUndo(cur);
                if (isNew)
                {
                    int n = 1;
                    while (cur.Steps.Any(x => x.Id == "p" + n)) n++;
                    s = new Step { Id = "p" + n };
                    cur.Steps.Add(s);
                }
                s.Title = title.Text.Trim(); s.Text = text.Text.Replace("\r", "").Trim();
                s.Status = Step.Statuses[stat.SelectedIndex]; s.Dh = Step.DhValues[dh.SelectedIndex];
                if (sc.Checked && cur.Scene != null) s.Scene = AiJson.Parse(AiJson.Json.Serialize(cur.Scene));
                StepsChanged(cur);
            }
        }

        void StepsChanged(Project p)
        {
            p.Dirty = true;
            if (p == cur) FillSteps();
            UpdateTitle();
            Autosave();
        }

        void DeleteStep()
        {
            var s = SelectedStep();
            if (s == null) return;
            PushUndo(cur);
            cur.Steps.Remove(s);
            StepsChanged(cur);
        }

        void ExportSteps()
        {
            using (var dlg = new SaveFileDialog { Filter = "Markdown (*.md)|*.md", FileName = SafeName(cur.Title) + ".md", InitialDirectory = LastDir() })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                var sb = new StringBuilder("# " + cur.Title + "\n\n");
                int n = 1;
                foreach (var s in cur.Steps)
                {
                    sb.Append("## ").Append(n++).Append(". ").Append(s.Title).Append("\n\n**").Append(Step.StatusText(s.Status)).Append("**\n\n").Append(s.Text).Append("\n\n");
                    string dh = Step.DhText(s.Dh);
                    if (dh.Length > 0) sb.Append("*").Append(dh).Append("*\n\n");
                }
                try { File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(false)); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        void AskCritic()
        {
            if (cur.AiCancel != null) return;
            tabs.SelectedTab = pageChat;
            input.Text = L.T("Controlla il taccuino passo per passo come un revisore severo: quali passi non seguono dai precedenti, quali varrebbero anche per Davenport–Heilbronn, qual è l'anello più debole? Fai i conti che servono e aggiorna lo stato dei passi.",
                             "Check the notebook step by step like a strict referee: which steps do not follow from the previous ones, which would also apply to Davenport–Heilbronn, what is the weakest link? Run the checks you need and update the status of the steps.");
            Send();
        }

        // --- chat ---

        void UpdateService()
        {
            lbService.Text = L.F("Servizio: {0}", "Service: {0}", AiSettings.Describe());
            UpdateWebDot();
        }

        // Ricerca su internet attiva: pallino verde sulla scheda Assistente (e nel suggerimento del servizio)
        void UpdateWebDot()
        {
            bool web = AiSettings.WebActive;
            if (web && tabs.ImageList == null)
            {
                int d = (int)Math.Round(10 * DeviceDpi / 96.0);
                tabs.ImageList = new ImageList { ImageSize = new Size(d, d), ColorDepth = ColorDepth.Depth32Bit };
                tabs.ImageList.Images.Add(AiWeb.Dot(d));
            }
            pageChat.ImageIndex = web ? 0 : -1;
            tips.SetToolTip(lbService, web ? AiWeb.Tip : "");
        }

        void Welcome(Project p)
        {
            Say(p, L.T("Assistente", "Assistant"), L.T(
                "Ciao! Esploriamo insieme l'ipotesi di Riemann, in 3 e 4 dimensioni. Per esempio:\n" +
                "• «fammi vedere cosa succede a ζ vicino al primo zero»\n" +
                "• «confronta ζ e Davenport–Heilbronn tra t = 80 e t = 90»\n" +
                "• «quanti zeri ci sono tra t = 0 e t = 1000? sono tutti sulla retta?»\n" +
                "• «ho un'idea: …, dove sbaglio?»\n" +
                "Disegno le scene, faccio i conti per controllarmi e tengo il taccuino nella scheda Taccuino. L'ipotesi è aperta dal 1859: un grafico può suggerire o smentire, non dimostrare. Ti dirò sempre che cosa è un teorema e che cosa no.",
                "Hi! Let's explore the Riemann hypothesis together, in 3 and 4 dimensions. For example:\n" +
                "• \"show me what happens to ζ near the first zero\"\n" +
                "• \"compare ζ and Davenport–Heilbronn between t = 80 and t = 90\"\n" +
                "• \"how many zeros are there between t = 0 and t = 1000? are they all on the line?\"\n" +
                "• \"I have an idea: …, where am I wrong?\"\n" +
                "I draw scenes, run checks on myself and keep the notebook in the Notebook tab. The hypothesis has been open since 1859: a picture can suggest or refute, not prove. I will always tell you what is a theorem and what is not."), Color.SeaGreen);
            if (AiSettings.WebActive) Say(p, L.T("Assistente", "Assistant"), AiWeb.Welcome, Color.Gray);
        }

        void Say(Project p, string who, string text, Color color)
        {
            var chat = p.Chat;
            chat.SelectionStart = chat.TextLength;
            chat.SelectionLength = 0;
            if (chat.TextLength > 0) chat.AppendText("\n");
            chat.SelectionFont = new Font(chat.Font, FontStyle.Bold);
            chat.SelectionColor = color;
            chat.AppendText(who + "\n");
            chat.SelectionFont = chat.Font;
            chat.SelectionColor = Color.Black;
            chat.AppendText((text ?? "").Trim() + "\n");
            chat.SelectionStart = chat.TextLength;
            chat.ScrollToCaret();
        }

        // Domanda arrivata da un'altra app Corbol: come se l'utente l'avesse scritta
        public bool AskFromLink(string text)
        {
            if (cur.AiCancel != null) return false;
            input.Text = text;
            attachments.Clear(); attachmentNames.Clear(); UpdateAttach();
            Send();
            return true;
        }

        void Send()
        {
            if (cur.AiCancel != null) return;
            string text = input.Text.Trim();
            if (text.Length == 0 && attachments.Count == 0) return;
            if (text.Length == 0) text = L.T("Guarda l'immagine allegata.", "Look at the attached image.");
            Say(cur, L.T("Tu", "You") + (attachmentNames.Count > 0 ? "  + " + string.Join(", ", attachmentNames) : ""), text, Color.SteelBlue);
            input.Clear();
            cur.AutoFixes = 0;
            cur.ComputeRounds = 0;
            var imgs = new List<byte[]>(attachments);
            attachments.Clear(); attachmentNames.Clear(); UpdateAttach();
            Ask(cur, text, imgs, false);
        }

        // auto = messaggio dell'app (risultati dei conti, errore della scena), non dell'utente
        void Ask(Project p, string userText, List<byte[]> images, bool auto)
        {
            string missing;
            var provider = AiSettings.Create(out missing);
            if (provider == null)
            {
                Say(p, L.T("Assistente", "Assistant"), missing + " " + L.T("Configuralo dal menu in alto a destra → Assistente IA.", "Set it up from the menu at the top right → AI assistant."), Color.Firebrick);
                return;
            }
            var sb = new StringBuilder();
            bool hidden = SceneBuilder.IsPrivate(p.Scene);
            sb.Append(SceneBuilder.ForAi(p.Scene, p.Built));
            if (p == cur && p.Built != null && p.Built.HasW)
            {
                var r4 = view.Rot4;
                sb.AppendFormat(CultureInfo.InvariantCulture, "Current 4D rotation (degrees): XW {0:0}, YW {1:0}, ZW {2:0}\n", r4[0], r4[1], r4[2]);
            }
            if (p == cur && pick != null && !hidden) sb.Append("Point clicked by the user: ").Append(pick.ForAi()).Append('\n');
            sb.Append("Zeros computed: ").Append(Zeros.Count).Append(", verified with N(T): ").Append(Zeros.VerifiedCount).Append('\n');
            if (p.Steps.Count > 0) sb.Append("Notebook: ").Append(AiJson.Json.Serialize(p.Steps.Select(s => (object)s.ToJson(false)).ToList())).Append('\n');
            sb.Append(auto ? "\nMessage from the app:\n" : "\nUser request:\n").Append(userText);

            var msg = new AiMessage("user", sb.ToString());
            if (p == cur && p.Built != null && !p.Building && !hidden && AiSettings.SendImage)
                try { msg.Jpegs.Add(view.Snapshot(provider is LocalAi ? 400 : 720, p.Built.RangesText())); } catch { }
            msg.Jpegs.AddRange(images);

            var req = new AiRequest { System = Prompt.System() + Corbol.Link.AiPrompt() +
                "In CorbolZ the reply is JSON: put any <corbol> tag inside the \"say\" text (with its quotes escaped as JSON requires)." };
            req.Messages.AddRange(p.History.Skip(Math.Max(0, p.History.Count - 24)));
            if (req.Messages.Count > 0 && req.Messages[0].Role != "user") req.Messages.RemoveAt(0);
            req.Messages.Add(msg);
            p.History.Add(new AiMessage("user", auto ? "[app] " + userText : userText + (images.Count > 0 ? " [" + images.Count + " image(s) attached]" : "")));

            p.AiCancel = new CancellationTokenSource();
            var token = p.AiCancel.Token;
            p.AiStart = DateTime.Now;
            var cc = AiCore.Unwrap(provider) as ClaudeCodeEngine;   // il motore vero, dentro l'anonimizzazione
            if (cc != null && cc.Web)   // ricerche su internet: si vedono nella riga di attesa
            {
                localStatus = null;
                cc.ToolUse = use => { try { BeginInvoke((Action)(() => { if (p.AiCancel != null) { localStatus = AiWeb.Note(use).Trim('(', ')'); if (p == cur) UpdateBusy(); } })); } catch { } };
            }
            RefreshBusy();
            ThreadPool.QueueUserWorkItem(delegate
            {
                AiResult res;
                try { res = provider.Run(req, null, token); }
                catch (Exception ex) { res = new AiResult { Error = ex.Message }; }
                try { BeginInvoke((Action)(() => OnAnswer(p, res))); } catch { }
            });
        }

        void OnAnswer(Project p, AiResult res)
        {
            p.AiCancel = null;
            RefreshBusy();
            if (!Projects.Contains(p)) return;
            string who = L.T("Assistente", "Assistant");
            if (res.Cancelled)
            {
                Say(p, who, L.T("(fermato)", "(stopped)"), Color.Gray);
                p.History.Add(new AiMessage("assistant", "(stopped by the user)"));
                return;
            }
            if (!res.Ok)
            {
                Say(p, who, res.Error, Color.Firebrick);
                p.History.Add(new AiMessage("assistant", "(error: " + res.Error + ")"));
                return;
            }
            var r = AssistantParse.Parse(res.Text);
            string cleanSay;
            var links = Corbol.Link.TakeActions(r.Say, out cleanSay);
            r.Say = cleanSay;
            string say = string.IsNullOrEmpty(r.Say) ? (r.Scene != null ? L.T("Ecco la scena.", "Here is the scene.") : "…") : r.Say;
            Say(p, who, say, Color.SeaGreen);
            Corbol.Link.RunActions(this, links, (x, txt, ok) => { if (Projects.Contains(p)) Say(p, "CorbolZ", Corbol.Link.Note(x, txt, ok), ok ? Color.Gray : Color.DarkOrange); });
            object scene = r.Scene;
            if (scene == null && !string.IsNullOrEmpty(r.PresetId))
            {
                var ps = Preset.Find(r.PresetId);
                if (ps != null) scene = ps.Scene();
            }
            p.History.Add(new AiMessage("assistant", say + (r.Compute.Count > 0 ? "\n[compute: " + string.Join("; ", r.Compute) + "]" : "") + (scene != null ? "\n[scene updated]" : "") + (r.Steps.Count > 0 ? "\n[notebook updated: " + string.Join(", ", r.Steps.Select(x => AiJson.Str(x, "id"))) + "]" : "")));

            if (scene == null) { ApplySteps(p, r, p.Scene); AfterAnswer(p, r, null); return; }
            string newName = !string.IsNullOrEmpty(r.Name) ? r.Name : r.Scene == null ? AiJson.Str(scene, "title") : null;
            SetScene(p, scene, newName, err =>
            {
                if (!Projects.Contains(p)) return;
                ApplySteps(p, r, err == null ? scene : p.Scene);
                AfterAnswer(p, r, err == null ? null : "The scene you sent does not build: " + err + "\nThe failing scene was:\n" + AiJson.Json.Serialize(scene) + "\nFix it and send it complete.", err);
            });
        }

        void AfterAnswer(Project p, AssistantReply r, string fix, string err = null)
        {
            if (fix != null)
            {
                Say(p, "CorbolZ", L.T("La scena non si costruisce: ", "The scene does not build: ") + err + (p.AutoFixes < 2 ? "\n" + L.T("Chiedo all'assistente di correggerla…", "Asking the assistant to fix it…") : ""), Color.DarkOrange);
                if (p.AutoFixes >= 2) fix = null;
                p.AutoFixes++;
                if (fix == null && r.Compute.Count == 0) return;
            }
            if (r.Compute.Count == 0)
            {
                if (fix != null) Ask(p, fix, new List<byte[]>(), true);
                return;
            }
            if (p.ComputeRounds >= 4)
            {
                Say(p, "CorbolZ", L.T("Troppi giri di conti di fila: mi fermo qui. Scrivi «continua» per andare avanti.", "Too many rounds of computation in a row: stopping here. Write \"continue\" to go on."), Color.DarkOrange);
                return;
            }
            p.ComputeRounds++;
            var cts = p.AiCancel = new CancellationTokenSource();
            cts.CancelAfter(180000);
            p.AiStart = DateTime.Now;
            p.Computing = true;
            RefreshBusy();
            ThreadPool.QueueUserWorkItem(delegate
            {
                string results = null;
                Expr.Token = cts.Token;
                try { results = AssistantParse.RunCompute(r.Compute, cts.Token); }
                catch (OperationCanceledException) { }
                finally { Expr.Token = CancellationToken.None; }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        p.Computing = false;
                        p.AiCancel = null;
                        RefreshBusy();
                        if (!Projects.Contains(p)) return;
                        if (results == null) { Say(p, "CorbolZ", L.T("(conti interrotti)", "(computations stopped)"), Color.Gray); p.History.Add(new AiMessage("user", "[app] (computations stopped)")); p.History.Add(new AiMessage("assistant", "OK.")); return; }
                        Say(p, L.T("Conti", "Computations"), results, Color.FromArgb(120, 90, 190));
                        Ask(p, "Results of the computations you asked for:\n" + results + (fix != null ? "\n" + fix : "") + "\nNow answer the user's request using these results.", new List<byte[]>(), true);
                    }));
                }
                catch { }
            });
        }

        // I passi del taccuino mandati dall'assistente
        void ApplySteps(Project p, AssistantReply r, object scene)
        {
            if (r.Steps.Count == 0 && r.RemoveSteps.Count == 0) return;
            PushUndo(p);
            foreach (var id in r.RemoveSteps) p.Steps.RemoveAll(s => s.Id == id && s.Id != "goal");
            foreach (var o in r.Steps)
            {
                string id = AiJson.Str(o, "id") ?? "";
                var ex = id.Length > 0 ? p.Steps.FirstOrDefault(s => s.Id == id) : null;
                var n = Step.FromJson(o);
                bool wantScene = AiJson.Get(o, "scene") is bool && (bool)AiJson.Get(o, "scene");
                if (ex == null)
                {
                    if (n.Title.Length == 0) continue;
                    if (id.Length == 0) { int k = 1; while (p.Steps.Any(s => s.Id == "a" + k)) k++; n.Id = "a" + k; }
                    ex = n;
                    ex.Scene = null;
                    p.Steps.Add(ex);
                }
                else
                {
                    if (n.Title.Length > 0) ex.Title = n.Title;
                    if (n.Text.Length > 0) ex.Text = n.Text;
                    if (AiJson.Str(o, "status") != null) ex.Status = n.Status;
                    if (AiJson.Str(o, "dh") != null) ex.Dh = n.Dh;
                }
                // l'obiettivo resta aperto: non lo chiude l'assistente
                if (ex.Id == "goal") ex.Status = "gap";
                if (wantScene && scene != null) ex.Scene = AiJson.Parse(AiJson.Json.Serialize(scene));
            }
            StepsChanged(p);
        }

        void RefreshBusy()
        {
            bool busy = cur.AiCancel != null;
            btSend.Visible = !busy;
            btStop.Visible = busy;
            lbBusy.Height = busy ? 26 : 0;
            if (Projects.Any(x => x.AiCancel != null)) busyTimer.Start(); else busyTimer.Stop();
            UpdateBusy();
            docTabs.Invalidate();
        }

        void UpdateBusy()
        {
            int s = (int)(DateTime.Now - cur.AiStart).TotalSeconds;
            string what = cur.Computing ? L.T("CorbolZ sta facendo i conti…", "CorbolZ is computing…") : localStatus ?? L.T("L'assistente sta ragionando…", "The assistant is thinking…");
            lbBusy.Text = what + " " + (s >= 60 ? (s / 60) + " min " + (s % 60).ToString("00") + " s" : s + " s");
        }

        void Attach()
        {
            using (var dlg = new OpenFileDialog { Filter = L.T("Immagini", "Images") + "|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff", Multiselect = true })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                foreach (var f in dlg.FileNames)
                    try
                    {
                        using (var img = Image.FromFile(f)) attachments.Add(ToJpeg(img, 1280));
                        attachmentNames.Add(Path.GetFileName(f));
                    }
                    catch (Exception ex) { MessageBox.Show(this, Path.GetFileName(f) + ": " + ex.Message, "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                UpdateAttach();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Tab) || keyData == (Keys.Control | Keys.PageDown)) { NextTab(1); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab) || keyData == (Keys.Control | Keys.PageUp)) { NextTab(-1); return true; }
            if (keyData == (Keys.Control | Keys.W) || keyData == (Keys.Control | Keys.F4)) { CloseTab(cur); return true; }
            if (keyData == (Keys.Control | Keys.V) && input.Focused && Clipboard.ContainsImage())
            {
                using (var img = Clipboard.GetImage())
                {
                    attachments.Add(ToJpeg(img, 1280));
                    attachmentNames.Add(L.T("immagine incollata", "pasted image"));
                }
                UpdateAttach();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void UpdateAttach()
        {
            lbAttach.Height = attachments.Count > 0 ? 26 : 0;
            lbAttach.Text = L.T("Allegati: ", "Attached: ") + string.Join(", ", attachmentNames) + "   " + L.T("(clic per togliere)", "(click to remove)");
        }

        static byte[] ToJpeg(Image img, int max)
        {
            double k = Math.Min(1.0, (double)max / Math.Max(img.Width, img.Height));
            int w = Math.Max(1, (int)(img.Width * k)), h = Math.Max(1, (int)(img.Height * k));
            using (var bmp = new Bitmap(w, h))
            using (var g = Graphics.FromImage(bmp))
            using (var ms = new MemoryStream())
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(img, 0, 0, w, h);
                var enc = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                var ps = new EncoderParameters(1);
                ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
                bmp.Save(ms, enc, ps);
                return ms.ToArray();
            }
        }

        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int flags, IntPtr extra);

        void Dictate()
        {
            input.Focus();
            input.SelectionStart = input.TextLength;
            const byte LWin = 0x5B, H = 0x48;
            const int KeyUp = 2;
            keybd_event(LWin, 0, 0, IntPtr.Zero);
            keybd_event(H, 0, 0, IntPtr.Zero);
            keybd_event(H, 0, KeyUp, IntPtr.Zero);
            keybd_event(LWin, 0, KeyUp, IntPtr.Zero);
        }

        // --- annulla / ripeti ---

        static string Snap(Project p)
        {
            return AiJson.Json.Serialize(new Dictionary<string, object> { { "name", p.Name }, { "scene", p.Scene }, { "steps", p.Steps.Select(s => (object)s.ToJson(true)).ToList() } });
        }

        void Restore(string snap)
        {
            var o = AiJson.Parse(snap);
            if (o == null) return;
            var p = cur;
            StopAnimations();
            p.Name = AiJson.Str(o, "name") ?? "";
            p.Scene = AiJson.Get(o, "scene");
            ReadSteps(p, o);
            p.Dirty = true;
            FillSteps();
            UpdateCode(p);
            UpdateTitle();
            UpdateUndo();
            if (p.Scene != null) Build(p, AiJson.Parse(AiJson.Json.Serialize(p.Scene)), false, err => { if (err != null && p == cur) stWarn.Text = err; });
        }

        static void ReadSteps(Project p, object o)
        {
            var l = AiJson.Get(o, "steps") as System.Collections.IList;
            p.Steps.Clear();
            if (l != null) foreach (var x in l) if (x is IDictionary<string, object>) p.Steps.Add(Step.FromJson(x));
        }

        void PushUndo(Project p)
        {
            p.Undo.Add(Snap(p));
            if (p.Undo.Count > 60) p.Undo.RemoveAt(0);
            p.Redo.Clear();
            UpdateUndo();
        }

        void Undo()
        {
            var p = cur;
            if (p.Undo.Count == 0 || p.AiCancel != null) return;
            p.Redo.Add(Snap(p));
            var s = p.Undo[p.Undo.Count - 1];
            p.Undo.RemoveAt(p.Undo.Count - 1);
            Restore(s);
        }

        void Redo()
        {
            var p = cur;
            if (p.Redo.Count == 0 || p.AiCancel != null) return;
            p.Undo.Add(Snap(p));
            var s = p.Redo[p.Redo.Count - 1];
            p.Redo.RemoveAt(p.Redo.Count - 1);
            Restore(s);
        }

        void UpdateUndo() { tbUndo.Enabled = cur.Undo.Count > 0; tbRedo.Enabled = cur.Redo.Count > 0; }

        // --- schede ---

        void UpdateTitle()
        {
            Text = (cur.Dirty && cur.Scene != null ? "● " : "") + cur.Title + " - CorbolZ";
            docTabs.Invalidate();
        }

        static string SafeName(string s)
        {
            s = s.Replace(": ", " – ").Replace("|", "");
            foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '-');
            s = s.Trim().Trim('.');
            return s.Length > 60 ? s.Substring(0, 60).Trim() : s;
        }

        RichTextBox NewChat()
        {
            return new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, DetectUrls = false, Font = new Font("Segoe UI", 10.5f) };
        }

        Project NewTabProject()
        {
            int n = 1;
            while (Projects.Any(x => x.FilePath == null && x.Name.Length == 0 && x.UntitledNo == n)) n++;
            return new Project { Chat = NewChat(), UntitledNo = n };
        }

        // Un foglio nuovo: la prima vista e il taccuino di partenza
        void StartProject(Project p)
        {
            p.Steps.AddRange(Step.Starter());
            Welcome(p);
            var ps = Preset.Find("plane");
            p.Name = SafeName(ps.Title);
            p.Scene = ps.Scene();
            UpdateCode(p);
            Build(p, ps.Scene(), false, err => { if (err != null) Say(p, "CorbolZ", err, Color.Firebrick); });
            if (p == cur) FillSteps();
        }

        void Activate(Project p)
        {
            if (p == cur || !Projects.Contains(p)) return;
            StopAnimations();
            if (cur != null && Projects.Contains(cur))
            {
                cur.CodeText = code.Text; cur.CodeModified = code.Modified;
                cur.InputText = input.Text;
                if (cur.Built != null && view.Scene == cur.Built) cur.Camera = view.Camera;
            }
            cur = p;
            docTabs.Active = p;
            docTabs.EnsureVisible(p);
            FillAll();
        }

        void FillAll()
        {
            var p = cur;
            chatBox.Controls.Clear();
            chatBox.Controls.Add(p.Chat);
            p.Chat.SelectionStart = p.Chat.TextLength;
            p.Chat.ScrollToCaret();
            code.Text = p.CodeText.Length > 0 || p.Scene == null ? p.CodeText : JsonPretty.Format(p.Scene).Replace("\n", "\r\n");
            code.Modified = p.CodeModified;
            input.Text = p.InputText;
            input.SelectionStart = input.TextLength;
            pick = null; lbPick.Height = 0;
            stWarn.Text = "";
            view.SetScene(p.Built, false);
            if (p.Camera != null && p.Built != null) view.Camera = p.Camera;
            FillSliders();
            FillViews();
            FillSteps();
            if (p.Built == null && p.Scene != null && !p.Building) Build(p, AiJson.Parse(AiJson.Json.Serialize(p.Scene)), false, err => { if (err != null && p == cur) stWarn.Text = err; });
            ShowStats();
            UpdateTitle();
            UpdateUndo();
            RefreshBusy();
        }

        void NewProject(bool start)
        {
            var p = NewTabProject();
            Projects.Insert(Projects.IndexOf(cur) + 1, p);
            if (start) StartProject(p);
            Activate(p);
            input.Focus();
            Autosave();
        }

        bool CloseTab(Project p)
        {
            if (!Projects.Contains(p)) return true;
            if (p.AiCancel != null)
            {
                Activate(p);
                if (MessageBox.Show(this, L.T("L'assistente sta ancora lavorando su questa scheda. Fermarlo e chiuderla?", "The assistant is still working on this tab. Stop it and close the tab?"),
                                    "CorbolZ", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
            }
            if (p.Dirty && p.Scene != null)
            {
                Activate(p);
                var r = MessageBox.Show(this, L.F("Salvare «{0}» prima di chiuderlo?", "Save “{0}” before closing it?", p.Title), "CorbolZ", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return false;
                if (r == DialogResult.Yes && !Save(p, false)) return false;
            }
            if (p.AiCancel != null) p.AiCancel.Cancel();
            if (p.BuildCancel != null) p.BuildCancel.Cancel();
            p.BuildGen++;
            p.Building = false;
            int i = Projects.IndexOf(p);
            if (Projects.Count == 1)
            {
                var n = NewTabProject();
                Projects.Add(n);
                StartProject(n);
            }
            if (p == cur) Activate(Projects[i + 1 < Projects.Count ? i + 1 : i - 1]);
            Projects.Remove(p);
            p.Chat.Dispose();
            RefreshBusy();
            Autosave();
            return true;
        }

        void CloseMany(List<Project> list) { foreach (var p in list) if (!CloseTab(p)) break; }

        void NextTab(int step)
        {
            if (Projects.Count < 2) return;
            Activate(Projects[(Projects.IndexOf(cur) + step + Projects.Count) % Projects.Count]);
        }

        void ShowTabMenu(Project p, Point pt)
        {
            tabMenu.Items.Clear();
            tabMenu.Items.Add(L.T("Chiudi", "Close"), null, delegate { CloseTab(p); });
            var others = tabMenu.Items.Add(L.T("Chiudi le altre schede", "Close other tabs"), null, delegate { CloseMany(Projects.Where(x => x != p).ToList()); });
            others.Enabled = Projects.Count > 1;
            tabMenu.Items.Add(new ToolStripSeparator());
            tabMenu.Items.Add(L.T("Nuova scheda", "New tab"), null, delegate { NewProject(true); });
            var dup = tabMenu.Items.Add(L.T("Duplica la scheda", "Duplicate the tab"), null, delegate
            {
                var n = NewTabProject();
                n.Scene = AiJson.Parse(AiJson.Json.Serialize(p.Scene));
                n.Name = SafeName(p.Title + " 2");
                foreach (var s in p.Steps) n.Steps.Add(Step.FromJson(AiJson.Parse(AiJson.Json.Serialize(s.ToJson(true)))));
                Welcome(n);
                Projects.Insert(Projects.IndexOf(p) + 1, n);
                Activate(n);
                Autosave();
            });
            dup.Enabled = p.Scene != null;
            var folder = tabMenu.Items.Add(L.T("Apri la cartella del file", "Open containing folder"), null, delegate { try { Process.Start("explorer.exe", "/select,\"" + p.FilePath + "\""); } catch { } });
            folder.Enabled = p.FilePath != null;
            tabMenu.Show(docTabs, pt);
        }

        void ShowTabList()
        {
            listMenu.Items.Clear();
            foreach (var d in Projects)
            {
                var p = d;
                var mi = new ToolStripMenuItem(d.Title.Replace("&", "&&"), null, delegate { Activate(p); }) { Checked = d == cur };
                listMenu.Items.Add(mi);
            }
            listMenu.Show(docTabs, docTabs.ListMenuLocation, ToolStripDropDownDirection.BelowLeft);
        }

        // --- file ---

        static string LastDir()
        {
            string d = Settings.Get("lastDir", "");
            return d.Length > 0 && Directory.Exists(d) ? d : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        static Dictionary<string, object> ToJson(Project p)
        {
            return new Dictionary<string, object>
            {
                { "app", "CorbolZ" }, { "version", 1 }, { "name", p.Name }, { "scene", p.Scene },
                { "steps", p.Steps.Select(s => (object)s.ToJson(true)).ToList() },
                { "chat", p.History.Skip(Math.Max(0, p.History.Count - 60)).Select(m => (object)new Dictionary<string, object> { { "role", m.Role }, { "text", m.Text } }).ToList() }
            };
        }

        void FromJson(Project p, object o)
        {
            p.Scene = AiJson.Get(o, "scene") as IDictionary<string, object>;
            if (p.Scene == null && AiJson.Get(o, "objects") != null) p.Scene = o;   // una scena JSON "nuda"
            p.Name = AiJson.Str(o, "name") ?? "";
            ReadSteps(p, o);
            p.History.Clear(); p.Chat.Clear();
            var chat = AiJson.Get(o, "chat") as System.Collections.IList;
            if (chat != null)
                foreach (var m in chat)
                {
                    string role = AiJson.Str(m, "role"), text = AiJson.Str(m, "text") ?? "";
                    if (role != "user" && role != "assistant") continue;
                    p.History.Add(new AiMessage(role, text));
                    if (text.StartsWith("(I ") || text == "OK.") continue;
                    if (text.StartsWith("[app] ")) Say(p, "CorbolZ", text.Substring(6), Color.Gray);
                    else Say(p, role == "user" ? L.T("Tu", "You") : L.T("Assistente", "Assistant"), text, role == "user" ? Color.SteelBlue : Color.SeaGreen);
                }
            if (p.History.Count == 0) Welcome(p);
            p.CodeText = p.Scene == null ? "" : JsonPretty.Format(p.Scene).Replace("\n", "\r\n");
        }

        void OpenDialog()
        {
            using (var dlg = new OpenFileDialog { Filter = L.T("Fogli CorbolZ", "CorbolZ sheets") + " (*.corbolz;*.json)|*.corbolz;*.json|" + L.T("Tabelle di dati", "Data tables") + " (*.csv;*.tsv)|*.csv;*.tsv", Multiselect = true, InitialDirectory = LastDir() })
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    foreach (var f in dlg.FileNames) OpenFile(f);
        }

        // Una tabella (CSV, TSV, Markdown) da un'altra app o da un file: i suoi numeri in una scheda nuova
        public string OpenTable(string title, string text)
        {
            if (string.IsNullOrWhiteSpace(title)) title = L.T("Dati", "Data");
            var scene = TableData.ToScene(title.Trim(), text);
            var p = NewTabProject();
            p.Name = SafeName(title);
            p.Scene = scene;
            p.Dirty = true;
            p.Steps.AddRange(Step.Starter());
            Projects.Insert(Projects.IndexOf(cur) + 1, p);
            Activate(p);
            Autosave();
            var rows = AiJson.Get(scene, "objects", 0, "data", "rows") as System.Collections.IList;
            return L.F("Disegnata la tabella ({0} righe)", "Table plotted ({0} rows)", rows == null ? 0 : rows.Count);
        }

        // Una scena completa da un'altra app. Una scena privata con lo stesso titolo prende il posto di quella di prima.
        public string OpenScene(string title, string json)
        {
            object scene;
            try { scene = AiJson.Json.DeserializeObject(json); }
            catch (Exception ex) { throw new Exception(L.T("JSON non valido:", "Invalid JSON:") + " " + ex.Message); }
            SceneBuilder.Build(scene, CancellationToken.None);   // una scena sbagliata dà l'errore a chi la manda
            string name = SafeName(string.IsNullOrWhiteSpace(title) ? L.T("Dati", "Data") : title.Trim());
            bool hidden = SceneBuilder.IsPrivate(scene);
            var old = hidden ? Projects.FirstOrDefault(x => x.Name == name && SceneBuilder.IsPrivate(x.Scene) && !x.Busy) : null;
            if (old != null)
            {
                if (old != cur) Activate(old);
                if (SceneBuilder.ViewNames(scene).Count > 0) ((IDictionary<string, object>)scene)["show"] = SceneBuilder.Shown(old.Scene);   // resta la vista scelta
                SetScene(old, scene, null, err => { old.Dirty = false; UpdateTitle(); });
                return "ok";
            }
            var p = NewTabProject();
            p.Name = name;
            p.Scene = scene;
            p.Dirty = !hidden;
            if (!hidden) p.Steps.AddRange(Step.Starter());
            Projects.Insert(Projects.IndexOf(cur) + 1, p);
            Activate(p);
            Autosave();
            return "ok";
        }

        public bool PrivateScene { get { return cur != null && SceneBuilder.IsPrivate(cur.Scene); } }

        // I dati della scena della scheda attiva come CSV (per CorbolCalc)
        public string DataCsv()
        {
            return cur == null ? "" : TableData.ToCsv(cur.Built);
        }

        public void OpenFile(string path)
        {
            try
            {
                string full = Path.GetFullPath(path);
                var already = Projects.FirstOrDefault(x => x.FilePath != null && string.Equals(x.FilePath, full, StringComparison.OrdinalIgnoreCase));
                if (already != null) { Activate(already); return; }
                string ext = Path.GetExtension(full).ToLowerInvariant();
                if (ext == ".csv" || ext == ".tsv")
                {
                    Settings.Set("lastDir", Path.GetDirectoryName(full));
                    OpenTable(Path.GetFileNameWithoutExtension(full), TableData.ReadFile(full));
                    return;
                }
                var o = AiJson.Json.DeserializeObject(File.ReadAllText(full, Encoding.UTF8)) as IDictionary<string, object>;
                if (o == null) throw new Exception(L.T("il file non contiene una scena", "the file does not contain a scene"));
                var p = NewTabProject();
                FromJson(p, o);
                if (p.Name.Length == 0) p.Name = Path.GetFileNameWithoutExtension(full);
                p.FilePath = full.EndsWith(".corbolz", StringComparison.OrdinalIgnoreCase) ? full : null;
                Projects.Insert(Projects.IndexOf(cur) + 1, p);
                Settings.Set("lastDir", Path.GetDirectoryName(full));
                Activate(p);
                Autosave();
            }
            catch (Exception ex) { MessageBox.Show(this, Path.GetFileName(path) + ":\n" + ex.Message, "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        bool Save(Project p, bool saveAs)
        {
            if (p.Scene == null) return true;
            string path = p.FilePath;
            if (path == null || saveAs)
                using (var dlg = new SaveFileDialog { Filter = L.T("Foglio CorbolZ", "CorbolZ sheet") + " (*.corbolz)|*.corbolz", FileName = SafeName(p.Title) + ".corbolz", InitialDirectory = LastDir() })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                    path = dlg.FileName;
                }
            try
            {
                File.WriteAllText(path, JsonPretty.Format(ToJson(p)), new UTF8Encoding(false));
                p.FilePath = path;
                p.Dirty = false;
                Settings.Set("lastDir", Path.GetDirectoryName(path));
                UpdateTitle();
                Autosave();
                return true;
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
        }

        void Autosave()
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                var saved = Projects.Where(p => p.Scene != null && !SceneBuilder.IsPrivate(p.Scene)).ToList();
                var list = saved.Select(p => { var d = ToJson(p); d["file"] = p.FilePath ?? ""; d["dirty"] = p.Dirty; return (object)d; }).ToList();
                var o = new Dictionary<string, object> { { "app", "CorbolZ" }, { "tabs", list }, { "active", Math.Max(0, saved.IndexOf(cur)) } };
                // prima su un file a parte: se l'app si chiude a metà il lavoro vecchio resta
                string tmp = AutosavePath + ".tmp";
                File.WriteAllText(tmp, AiJson.Json.Serialize(o), new UTF8Encoding(false));
                if (File.Exists(AutosavePath)) File.Replace(tmp, AutosavePath, null); else File.Move(tmp, AutosavePath);
            }
            catch { }
        }

        bool RestoreAutosave()
        {
            try
            {
                if (!File.Exists(AutosavePath)) return false;
                var o = AiJson.Parse(File.ReadAllText(AutosavePath, Encoding.UTF8));
                var l = AiJson.Get(o, "tabs") as System.Collections.IList;
                if (l == null || l.Count == 0) return false;
                int n = 0;
                foreach (var t in l)
                {
                    var p = n == 0 ? cur : NewTabProject();
                    FromJson(p, t);
                    if (p.Scene == null) continue;
                    string f = AiJson.Str(t, "file") ?? "";
                    p.FilePath = f.Length > 0 && File.Exists(f) ? f : null;
                    p.Dirty = AiJson.Get(t, "dirty") is bool && (bool)AiJson.Get(t, "dirty");
                    if (n > 0) Projects.Add(p);
                    n++;
                }
                int a = AiJson.Int(o, "active", 0);
                if (a > 0 && a < Projects.Count) { cur = Projects[a]; docTabs.Active = cur; }
                return n > 0;
            }
            catch { return false; }
        }

        void SetLanguage(string lc)
        {
            if (Projects.Any(x => x.AiCancel != null))
            {
                MessageBox.Show(this, L.T("Aspetta che l'assistente abbia finito (o premi Ferma), poi cambia la lingua.", "Wait until the assistant has finished (or press Stop), then change the language."), "CorbolZ", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            L.Set(lc);
            Settings.Set("lang", L.Setting);
            SaveWindowSettings();
            Autosave();
            var f = new MainForm(null);
            f.Show();
            Program.SetMainForm(f);
            Close();
        }

        void OnKeyDown(object s, KeyEventArgs e)
        {
            bool typing = input.Focused || code.Focused || calcIn.Focused;
            if (e.Control && !e.Shift)
            {
                switch (e.KeyCode)
                {
                    case Keys.N: NewProject(true); break;
                    case Keys.O: OpenDialog(); break;
                    case Keys.S: Save(cur, false); break;
                    case Keys.Z: if (typing) return; Undo(); break;
                    case Keys.Y: if (typing) return; Redo(); break;
                    default: return;
                }
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.Control && e.Shift && e.KeyCode == Keys.S) { Save(cur, true); e.Handled = e.SuppressKeyPress = true; }
            else if (!e.Control && !e.Alt && !typing && !(ActiveControl is TextBoxBase))
            {
                View4D.View? v = e.KeyCode == Keys.D1 ? View4D.View.Iso : e.KeyCode == Keys.D2 ? View4D.View.Front : e.KeyCode == Keys.D3 ? View4D.View.Top : e.KeyCode == Keys.D4 ? View4D.View.Right : (View4D.View?)null;
                if (v != null) { view.SetView(v.Value); e.Handled = true; }
                else if (e.KeyCode == Keys.G) { ToggleSpin(); e.Handled = true; }
            }
        }

        void OnClosing(object s, FormClosingEventArgs e)
        {
            foreach (var p in Projects)
            {
                if (p.AiCancel != null) p.AiCancel.Cancel();
                if (p.BuildCancel != null) p.BuildCancel.Cancel();
            }
            spinTimer.Stop(); animTimer.Stop(); busyTimer.Stop();
            Autosave();
            SaveWindowSettings();
        }

        void SaveWindowSettings()
        {
            Settings.Set("win.max", WindowState == FormWindowState.Maximized);
            if (WindowState == FormWindowState.Normal) { Settings.Set("win.w", Width); Settings.Set("win.h", Height); }
            Settings.Set("win.panel", split.Width - split.SplitterDistance);
            Settings.Save();
        }
    }
}
