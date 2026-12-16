// Il piano cartesiano multidimensionale: Viewport3D di WPF con una quarta dimensione vera.
// Ogni punto ha 4 coordinate; si ruota nei piani XW, YW, ZW e poi si proietta in 3D. Il colore fa da quinta dimensione.
// Sinistro: ruota in 3D · Ctrl+sinistro: ruota nella quarta dimensione · destro: sposta · rotellina: zoom ·
// doppio clic: inquadra · clic: coordinate del punto.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using SD = System.Drawing;

namespace CorbolZ
{
    class PickInfo
    {
        public SceneObj Obj;
        public double U, V, X, Y, Z, W;
        public string Detail;
        public string[] Card;            // domanda, risposta, nota
        public string Text(BuiltScene s)
        {
            if (!string.IsNullOrEmpty(Detail)) return Obj.Name + ":  " + Detail;
            if (Card != null && Card.Length > 0) return Obj.Name + ":  " + Card[0];
            var ci = CultureInfo.CurrentCulture;
            string head = Obj.Kind == "surface" ? string.Format(ci, "u = {0:0.#####}, v = {1:0.#####}", U, V)
                        : Obj.Kind == "curve" ? string.Format(ci, "t = {0:0.#####}", U) : string.Format(ci, "n = {0:0}", U);
            return Obj.Name + ":  " + head + string.Format(ci, "   →   {0} = {1:0.#####}, {2} = {3:0.#####}, {4} = {5:0.#####}", s.Axes[0].Label, X, s.Axes[1].Label, Y, s.Axes[2].Label, Z)
                 + (s.HasW ? string.Format(ci, ", {0} = {1:0.#####}", s.Axes[3].Label, W) : "");
        }
        public string ForAi()
        {
            return string.Format(CultureInfo.InvariantCulture, "object \"{0}\", {1} = {2:G8}{3}, x = {4:G8}, y = {5:G8}, z = {6:G8}, w = {7:G8}", Obj.Name,
                Obj.Kind == "surface" ? "u" : Obj.Kind == "curve" ? "t" : "n", U, Obj.Kind == "surface" ? string.Format(CultureInfo.InvariantCulture, ", v = {0:G8}", V) : "", X, Y, Z, W);
        }
    }

    class View4D : Grid
    {
        public enum View { Iso, Front, Top, Right }

        readonly Viewport3D viewport = new Viewport3D();
        readonly PerspectiveCamera camera = new PerspectiveCamera { FieldOfView = 35 };
        readonly DirectionalLight headLight = new DirectionalLight(Color.FromRgb(150, 150, 150), new Vector3D(0, 1, -1));
        readonly ModelVisual3D sceneVisual = new ModelVisual3D();
        readonly Canvas overlay = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
        readonly TextBlock titleBlock = new TextBlock { FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(16, 12, 16, 0), TextWrapping = TextWrapping.Wrap, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Top };
        readonly TextBlock noteBlock = new TextBlock { FontSize = 14, Margin = new Thickness(16, 38, 16, 0), MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left, TextWrapping = TextWrapping.Wrap, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Top, Opacity = 0.85 };

        BuiltScene scene;
        double[] rot4 = { 0, 0, 0 };
        Point3D target = new Point3D(0, 0, 0);
        double distance = 300, yaw = -60, pitch = 24;
        bool dark = true;
        Rect3D bounds = Rect3D.Empty;

        // cosa c'è sotto ogni mesh, per il clic
        class MeshInfo { public SceneObj Obj; public int[] Index; }   // Index[k] = punto dell'oggetto per il vertice k
        // superfici già disegnate: muovendo un cursore quelle che non cambiano (SceneObj.Key) si riusano
        class Drawn { public GeometryModel3D Model; public MeshInfo Info; }
        Dictionary<SceneObj, Drawn> drawn = new Dictionary<SceneObj, Drawn>();
        string drawnAxes = "";
        readonly Dictionary<MeshGeometry3D, MeshInfo> meshes = new Dictionary<MeshGeometry3D, MeshInfo>();

        class Label { public TextBlock Block; public Func<Point3D> At; public bool Center; }
        readonly List<Label> labels = new List<Label>();

        public event Action<PickInfo> Picked;
        public event Action Rotated4;      // rotazione 4D cambiata con il mouse

        public View4D()
        {
            Children.Add(viewport);
            Children.Add(overlay);
            Children.Add(titleBlock);
            Children.Add(noteBlock);
            viewport.Camera = camera;
            var lights = new Model3DGroup();
            lights.Children.Add(new AmbientLight(Color.FromRgb(120, 120, 120)));
            lights.Children.Add(new DirectionalLight(Color.FromRgb(60, 60, 60), new Vector3D(-0.3, 0.5, -1)));
            lights.Children.Add(headLight);
            viewport.Children.Add(new ModelVisual3D { Content = lights });
            viewport.Children.Add(sceneVisual);
            SizeChanged += delegate { PlaceLabels(); };
            MouseDown += OnDown; MouseMove += OnMove; MouseUp += OnUp; MouseWheel += OnWheel;
            ApplyTheme();
            UpdateCamera();
        }

        // --- aspetto ---

        public bool Dark { get { return dark; } set { dark = value; ApplyTheme(); Rebuild(); } }

        void ApplyTheme()
        {
            Background = dark ? new LinearGradientBrush(Color.FromRgb(22, 27, 40), Color.FromRgb(8, 10, 18), 90)
                              : new LinearGradientBrush(Color.FromRgb(246, 248, 251), Color.FromRgb(216, 222, 230), 90);
            titleBlock.Foreground = noteBlock.Foreground = new SolidColorBrush(Ink);
        }

        Color Ink { get { return dark ? Color.FromRgb(232, 236, 245) : Color.FromRgb(28, 32, 40); } }
        Color LineColor { get { return dark ? Color.FromRgb(88, 98, 122) : Color.FromRgb(150, 158, 172); } }
        Color GridColor { get { return dark ? Color.FromRgb(46, 53, 70) : Color.FromRgb(196, 203, 213); } }

        // --- scena ---

        public BuiltScene Scene { get { return scene; } }

        // keepView = la scena è la stessa con altri valori dei parametri: l'inquadratura resta
        public void SetScene(BuiltScene s, bool keepView)
        {
            scene = s;
            titleBlock.Text = s != null ? s.Title : "";
            noteBlock.Text = s != null ? s.Note : "";
            if (s != null && !keepView)
            {
                rot4 = (double[])s.Rot4.Clone();
                yaw = s.Yaw; pitch = s.Pitch;
            }
            Rebuild();
            if (!keepView) ZoomToFit();
        }

        public double[] Rot4 { get { return (double[])rot4.Clone(); } set { rot4 = (double[])value.Clone(); Rebuild(); } }

        // Dai dati allo spazio a 4 dimensioni della vista, rotazioni, proiezione in 3D
        double cxw, sxw, cyw, syw, czw, szw;
        void PrepareRotation()
        {
            double k = Math.PI / 180;
            cxw = Math.Cos(rot4[0] * k); sxw = Math.Sin(rot4[0] * k);
            cyw = Math.Cos(rot4[1] * k); syw = Math.Sin(rot4[1] * k);
            czw = Math.Cos(rot4[2] * k); szw = Math.Sin(rot4[2] * k);
        }

        static double Norm(SceneAxis a, double v) { return ((v - a.Lo) / (a.Hi - a.Lo) - 0.5) * a.Length; }

        Point3D Map(double x, double y, double z, double w)
        {
            var a = scene.Axes;
            double px = Norm(a[0], x), py = Norm(a[1], y), pz = Norm(a[2], z);
            if (!scene.HasW) return new Point3D(px, py, pz);
            double pw = Norm(a[3], w), t;
            t = px * cxw - pw * sxw; pw = px * sxw + pw * cxw; px = t;
            t = py * cyw - pw * syw; pw = py * syw + pw * cyw; py = t;
            t = pz * czw - pw * szw; pw = pz * szw + pw * czw; pz = t;
            if (scene.Persp > 0)
            {
                double f = 260 / Math.Max(40, 260 - pw * scene.Persp);
                px *= f; py *= f; pz *= f;
            }
            return new Point3D(px, py, pz);
        }

        static double ClipTo(SceneAxis a, double v) { return v < a.Lo ? a.Lo : v > a.Hi ? a.Hi : v; }
        static bool Bad(double d) { return double.IsNaN(d) || double.IsInfinity(d); }

        void Rebuild()
        {
            meshes.Clear();
            labels.Clear();
            overlay.Children.Clear();
            if (scene == null) { sceneVisual.Content = null; return; }
            PrepareRotation();
            var solid = new Model3DGroup();
            var trans = new List<Model3D>();
            AddFrame(solid);
            string axes = scene.HasW ? null : string.Join(";", scene.Axes.Select(a => a.Lo.ToString("R") + " " + a.Hi.ToString("R") + " " + a.Length.ToString("R")));
            var old = axes != null && axes == drawnAxes ? drawn : new Dictionary<SceneObj, Drawn>();
            drawn = new Dictionary<SceneObj, Drawn>();
            drawnAxes = axes;
            foreach (var o in scene.Objects)
            {
                GeometryModel3D g = o.Kind == "surface" ? Surface(o, old) : o.Kind == "curve" ? CurveMesh(o) : o.Kind == "points" ? PointsMesh(o) : null;
                if (g != null && o.Opacity >= 1) solid.Children.Add(g);
                else if (g != null)
                {
                    // prima quasi invisibile: fissa la profondità, e sotto il primo strato non si disegna altro
                    if (!o.Back)
                    {
                        var veil = new DiffuseMaterial(new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)));
                        trans.Add(new GeometryModel3D(g.Geometry, veil) { BackMaterial = veil });
                    }
                    trans.Add(g);
                }
                AddLabels(o);
            }
            foreach (var t in trans) solid.Children.Add(t);   // i trasparenti per ultimi
            sceneVisual.Content = solid;
            PlaceLabels();
        }

        // --- mesh ---

        static readonly Dictionary<string, BitmapSource> maps = new Dictionary<string, BitmapSource>();

        static BitmapSource MapBitmap(string name)
        {
            BitmapSource b;
            if (maps.TryGetValue(name, out b)) return b;
            var row = Palette.Bgra(name);
            var px = new byte[256 * 4 * 4];
            for (int y = 0; y < 4; y++) Buffer.BlockCopy(row, 0, px, y * 1024, 1024);
            b = BitmapSource.Create(256, 4, 96, 96, PixelFormats.Bgra32, null, px, 1024);
            b.Freeze();
            return maps[name] = b;
        }

        Brush BrushOf(SceneObj o)
        {
            Brush b;
            if (o.Col == null) b = new SolidColorBrush(Color.FromRgb((byte)(o.Rgb >> 16), (byte)(o.Rgb >> 8), (byte)o.Rgb));
            else
                b = new ImageBrush(MapBitmap(o.ColorMap))
                {
                    ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1), TileMode = TileMode.Tile, Stretch = Stretch.Fill
                };
            b.Opacity = o.Opacity;
            return b;
        }

        Material MaterialOf(SceneObj o, bool glow)
        {
            var b = BrushOf(o);
            if (!glow) return new DiffuseMaterial(b);
            var g = new MaterialGroup();
            g.Children.Add(new DiffuseMaterial(b));
            var e = BrushOf(o);
            e.Opacity = 0.45 * o.Opacity;
            g.Children.Add(new EmissiveMaterial(e));
            return g;
        }

        static double Tex(SceneObj o, int k)
        {
            double c = o.Col[k];
            if (Bad(c)) return 0.5;
            if (o.Cyclic) { double f = c / (2 * Math.PI); return f - Math.Floor(f); }
            double t = (c - o.ColLo) / (o.ColHi - o.ColLo);
            return Math.Max(0.004, Math.Min(0.996, t));
        }

        GeometryModel3D Surface(SceneObj o, Dictionary<SceneObj, Drawn> old)
        {
            Drawn d;
            if (old.TryGetValue(o, out d)) meshes[(MeshGeometry3D)d.Model.Geometry] = d.Info;
            else
            {
                var g = SurfaceMesh(o);
                if (g == null || o.Key == null || scene.HasW) return g;
                g.Freeze();
                d = new Drawn { Model = g, Info = meshes[(MeshGeometry3D)g.Geometry] };
            }
            drawn[o] = d;
            return d.Model;
        }

        GeometryModel3D SurfaceMesh(SceneObj o)
        {
            int nu = o.Nu, nv = o.Nv, n = nu * nv;
            var ax = scene.Axes;
            var p = new Point3D[n];
            var bad = new bool[n];
            var outside = new bool[n];
            for (int k = 0; k < n; k++)
            {
                double x = o.X[k], y = o.Y[k], z = o.Z[k], w = o.W[k];
                bad[k] = double.IsNaN(x) || double.IsNaN(y) || double.IsNaN(z) || double.IsNaN(w) || (double.IsInfinity(x) || double.IsInfinity(y));
                if (bad[k]) continue;
                outside[k] = z > ax[2].Hi || z < ax[2].Lo || x < ax[0].Lo - 1e-9 || x > ax[0].Hi + 1e-9 || y < ax[1].Lo - 1e-9 || y > ax[1].Hi + 1e-9 || (scene.HasW && (w < ax[3].Lo || w > ax[3].Hi));
                p[k] = Map(ClipTo(ax[0], x), ClipTo(ax[1], y), ClipTo(ax[2], z), scene.HasW ? ClipTo(ax[3], w) : 0);
            }
            // normali lisce, dalle differenze sulla griglia
            var nor = new Vector3D[n];
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    int k = i * nv + j;
                    if (bad[k]) continue;
                    int a = i > 0 && !bad[k - nv] ? k - nv : k, b = i < nu - 1 && !bad[k + nv] ? k + nv : k;
                    int c = j > 0 && !bad[k - 1] ? k - 1 : k, d = j < nv - 1 && !bad[k + 1] ? k + 1 : k;
                    var v = Vector3D.CrossProduct(p[b] - p[a], p[d] - p[c]);
                    if (v.Length > 1e-12) v.Normalize(); else v = new Vector3D(0, 0, 1);
                    nor[k] = v;
                }
            int quads = 0;
            var keep = new bool[n];
            for (int i = 0; i + 1 < nu; i++)
                for (int j = 0; j + 1 < nv; j++)
                {
                    int k = i * nv + j;
                    if (bad[k] || bad[k + 1] || bad[k + nv] || bad[k + nv + 1]) continue;
                    if (outside[k] && outside[k + 1] && outside[k + nv] && outside[k + nv + 1]) continue;   // tutto fuori: buco, non un tetto piatto
                    keep[k] = true; quads++;
                }
            if (quads == 0) return null;
            var pos = new Point3DCollection(quads * 4); var ns = new Vector3DCollection(quads * 4); var tex = new PointCollection(quads * 4); var idx = new Int32Collection(quads * 6);
            var map = new int[quads * 4];
            int m = 0;
            for (int i = 0; i + 1 < nu; i++)
                for (int j = 0; j + 1 < nv; j++)
                {
                    int k = i * nv + j;
                    if (!keep[k]) continue;
                    int[] q = { k, k + nv, k + nv + 1, k + 1 };
                    double t0 = o.Col != null ? Tex(o, q[0]) : 0;
                    for (int c = 0; c < 4; c++)
                    {
                        pos.Add(p[q[c]]); ns.Add(nor[q[c]]);
                        if (o.Col != null)
                        {
                            double t = Tex(o, q[c]);
                            if (o.Cyclic) t -= Math.Round(t - t0);   // niente arcobaleni dove la fase fa il giro
                            tex.Add(new Point(t, c < 2 ? 0.2 : 0.8));
                        }
                        map[m + c] = q[c];
                    }
                    idx.Add(m); idx.Add(m + 1); idx.Add(m + 2); idx.Add(m); idx.Add(m + 2); idx.Add(m + 3);
                    m += 4;
                }
            var mesh = new MeshGeometry3D { Positions = pos, Normals = ns, TriangleIndices = idx };
            if (o.Col != null) mesh.TextureCoordinates = tex;
            meshes[mesh] = new MeshInfo { Obj = o, Index = map };
            var mat = MaterialOf(o, false);
            return new GeometryModel3D(mesh, mat) { BackMaterial = mat };
        }

        GeometryModel3D CurveMesh(SceneObj o)
        {
            var ax = scene.Axes;
            var tb = new TubeBuilder(o.Col != null);
            double rad = 0.45 * o.Size;
            Point3D prev = new Point3D();
            bool has = false;
            int pk = 0;
            for (int k = 0; k < o.Count; k++)
            {
                bool bad = Bad(o.X[k]) || Bad(o.Y[k]) || Bad(o.Z[k]) || Bad(o.W[k]) || !Inside(o, k);
                if (bad) { has = false; continue; }
                var p = Map(o.X[k], o.Y[k], o.Z[k], o.W[k]);
                if (has)
                {
                    double t0 = 0, t1 = 0;
                    if (o.Col != null)
                    {
                        t0 = Tex(o, pk); t1 = Tex(o, k);
                        if (o.Cyclic) t1 -= Math.Round(t1 - t0);
                    }
                    tb.Segment(prev, p, rad, t0, t1, pk, k);
                }
                prev = p; pk = k; has = true;
            }
            if (tb.Empty) return null;
            var mesh = tb.Mesh();
            meshes[mesh] = new MeshInfo { Obj = o, Index = tb.Index.ToArray() };
            var mat = MaterialOf(o, true);
            return new GeometryModel3D(mesh, mat) { BackMaterial = mat };
        }

        bool Inside(SceneObj o, int k)
        {
            var ax = scene.Axes;
            for (int i = 0; i < (scene.HasW ? 4 : 3); i++)
            {
                double v = i == 0 ? o.X[k] : i == 1 ? o.Y[k] : i == 2 ? o.Z[k] : o.W[k], e = 1e-6 * (ax[i].Hi - ax[i].Lo);
                if (v < ax[i].Lo - e || v > ax[i].Hi + e) return false;
            }
            return true;
        }

        GeometryModel3D PointsMesh(SceneObj o)
        {
            var mesh = new MeshGeometry3D();
            var pos = new Point3DCollection(); var ns = new Vector3DCollection(); var tex = new PointCollection(); var idx = new Int32Collection();
            var map = new List<int>();
            double rad = 1.25 * o.Size;
            bool small = o.Count > 600;
            var sv = small ? OctV : SphereV;
            var si = small ? OctI : SphereI;
            for (int k = 0; k < o.Count; k++)
            {
                if (Bad(o.X[k]) || Bad(o.Y[k]) || Bad(o.Z[k]) || Bad(o.W[k]) || !Inside(o, k)) continue;
                var c = Map(o.X[k], o.Y[k], o.Z[k], o.W[k]);
                int b = pos.Count;
                double t = o.Col != null ? Tex(o, k) : 0;
                foreach (var v in sv)
                {
                    pos.Add(c + v * rad); ns.Add(v); map.Add(k);
                    if (o.Col != null) tex.Add(new Point(t, 0.5));
                }
                foreach (int i in si) idx.Add(b + i);
            }
            if (pos.Count == 0) return null;
            if (o.Col != null) { tex[0] = new Point(tex[0].X, 0.2); }   // WPF vuole un'estensione non nulla
            mesh.Positions = pos; mesh.Normals = ns; mesh.TriangleIndices = idx;
            if (o.Col != null) mesh.TextureCoordinates = tex;
            meshes[mesh] = new MeshInfo { Obj = o, Index = map.ToArray() };
            return new GeometryModel3D(mesh, MaterialOf(o, true));
        }

        static readonly Vector3D[] OctV = { new Vector3D(1, 0, 0), new Vector3D(-1, 0, 0), new Vector3D(0, 1, 0), new Vector3D(0, -1, 0), new Vector3D(0, 0, 1), new Vector3D(0, 0, -1) };
        static readonly int[] OctI = { 0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5 };
        static readonly Vector3D[] SphereV;
        static readonly int[] SphereI;

        static View4D()
        {
            // sfera: ottaedro suddiviso due volte
            var vs = new List<Vector3D>(OctV);
            var tri = new List<int>(OctI);
            for (int lv = 0; lv < 2; lv++)
            {
                var nt = new List<int>();
                var mid = new Dictionary<long, int>();
                Func<int, int, int> half = (a, b) =>
                {
                    long key = (long)Math.Min(a, b) * 100000 + Math.Max(a, b);
                    int r;
                    if (mid.TryGetValue(key, out r)) return r;
                    var v = vs[a] + vs[b]; v.Normalize();
                    vs.Add(v);
                    return mid[key] = vs.Count - 1;
                };
                for (int i = 0; i < tri.Count; i += 3)
                {
                    int a = tri[i], b = tri[i + 1], c = tri[i + 2], ab = half(a, b), bc = half(b, c), ca = half(c, a);
                    nt.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                }
                tri = nt;
            }
            SphereV = vs.ToArray(); SphereI = tri.ToArray();
        }

        // Tubicini a 5 lati, tutti in una mesh
        class TubeBuilder
        {
            const int Sides = 5;
            readonly Point3DCollection pos = new Point3DCollection();
            readonly Vector3DCollection nor = new Vector3DCollection();
            readonly PointCollection tex = new PointCollection();
            readonly Int32Collection idx = new Int32Collection();
            public readonly List<int> Index = new List<int>();
            readonly bool textured;
            Vector3D last = new Vector3D(0, 0, 0);
            public TubeBuilder(bool t) { textured = t; }
            public bool Empty { get { return pos.Count == 0; } }

            public void Segment(Point3D a, Point3D b, double r, double ta, double tb, int ia, int ib)
            {
                var d = b - a;
                if (d.Length < 1e-9) return;
                d.Normalize();
                // base perpendicolare coerente con il tratto precedente: il tubo non si torce
                var n = last - Vector3D.DotProduct(last, d) * d;
                if (n.Length < 1e-3) { n = Vector3D.CrossProduct(d, Math.Abs(d.Z) < 0.9 ? new Vector3D(0, 0, 1) : new Vector3D(1, 0, 0)); }
                n.Normalize();
                last = n;
                var m = Vector3D.CrossProduct(d, n);
                int s = pos.Count;
                var ext = d * (r * 0.4);   // i tratti si sovrappongono un poco: niente fessure nelle curve
                for (int k = 0; k < Sides; k++)
                {
                    double ang = 2 * Math.PI * k / Sides;
                    var v = n * Math.Cos(ang) + m * Math.Sin(ang);
                    pos.Add(a - ext + v * r); nor.Add(v); Index.Add(ia);
                    pos.Add(b + ext + v * r); nor.Add(v); Index.Add(ib);
                    if (textured) { tex.Add(new Point(ta, 0.2)); tex.Add(new Point(tb, 0.8)); }
                }
                for (int k = 0; k < Sides; k++)
                {
                    int i0 = s + 2 * k, i1 = s + 2 * ((k + 1) % Sides);
                    idx.Add(i0); idx.Add(i1); idx.Add(i1 + 1); idx.Add(i0); idx.Add(i1 + 1); idx.Add(i0 + 1);
                }
            }

            public MeshGeometry3D Mesh()
            {
                var mesh = new MeshGeometry3D { Positions = pos, Normals = nor, TriangleIndices = idx };
                if (textured) mesh.TextureCoordinates = tex;
                return mesh;
            }
        }

        // --- assi, griglia, spigoli (in 4D: il tesseratto) ---

        static double[] Ticks(SceneAxis a, int want)
        {
            double span = a.Hi - a.Lo, raw = span / Math.Max(1, want), mag = Math.Pow(10, Math.Floor(Math.Log10(raw))), f = raw / mag;
            double step = (f < 1.5 ? 1 : f < 3.5 ? 2 : f < 7.5 ? 5 : 10) * mag;
            var r = new List<double>();
            for (double v = Math.Ceiling(a.Lo / step - 1e-9) * step; v <= a.Hi + step * 1e-9 && r.Count < 40; v += step) r.Add(Math.Abs(v) < step * 1e-9 ? 0 : v);
            return r.ToArray();
        }

        static string TickText(double v) { return Math.Abs(v) >= 1e5 || (v != 0 && Math.Abs(v) < 1e-3) ? v.ToString("0.##E+0", CultureInfo.CurrentCulture) : v.ToString("0.####", CultureInfo.CurrentCulture); }

        void AddFrame(Model3DGroup g)
        {
            var a = scene.Axes;
            var edges = new TubeBuilder(false);
            var grid = new TubeBuilder(false);
            int wn = scene.HasW ? 2 : 1;
            bounds = Rect3D.Empty;
            Func<int, double[]> corner = c => new[] { (c & 1) == 0 ? a[0].Lo : a[0].Hi, (c & 2) == 0 ? a[1].Lo : a[1].Hi, (c & 4) == 0 ? a[2].Lo : a[2].Hi, (c & 8) == 0 ? a[3].Lo : a[3].Hi };
            int corners = 8 * wn;
            for (int c = 0; c < corners; c++)
            {
                var p = corner(c);
                var mp = Map(p[0], p[1], p[2], p[3]);
                bounds.Union(mp);
                for (int bit = 1; bit < corners; bit <<= 1)
                    if ((c & bit) == 0)
                    {
                        var q = corner(c | bit);
                        if (scene.Frame) edges.Segment(mp, Map(q[0], q[1], q[2], q[3]), 0.16, 0, 0, 0, 0);
                    }
            }
            if (!scene.Frame) return;
            foreach (double x in Ticks(a[0], 6)) grid.Segment(Map(x, a[1].Lo, a[2].Lo, a[3].Lo), Map(x, a[1].Hi, a[2].Lo, a[3].Lo), 0.1, 0, 0, 0, 0);
            foreach (double y in Ticks(a[1], 8)) grid.Segment(Map(a[0].Lo, y, a[2].Lo, a[3].Lo), Map(a[0].Hi, y, a[2].Lo, a[3].Lo), 0.1, 0, 0, 0, 0);
            if (!edges.Empty) g.Children.Add(Plain(edges.Mesh(), LineColor));
            if (!grid.Empty) g.Children.Add(Plain(grid.Mesh(), GridColor));
            // assi per lo zero, se è dentro
            AxisLabels();
        }

        GeometryModel3D Plain(MeshGeometry3D mesh, Color c)
        {
            var m = new MaterialGroup();
            m.Children.Add(new DiffuseMaterial(new SolidColorBrush(Color.FromRgb((byte)(c.R / 2), (byte)(c.G / 2), (byte)(c.B / 2)))));
            m.Children.Add(new EmissiveMaterial(new SolidColorBrush(Color.FromRgb((byte)(c.R / 2), (byte)(c.G / 2), (byte)(c.B / 2)))));
            return new GeometryModel3D(mesh, m);
        }

        Label AddLabel(string text, double size, bool bold, Color color, Func<Point3D> at, bool center)
        {
            var tb = new TextBlock { Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = new SolidColorBrush(color) };
            if (!center) tb.Background = new SolidColorBrush(dark ? Color.FromArgb(120, 10, 12, 20) : Color.FromArgb(150, 255, 255, 255));
            tb.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            overlay.Children.Add(tb);
            var l = new Label { Block = tb, At = at, Center = center };
            labels.Add(l);
            return l;
        }

        // Numeri e nomi degli assi: sul bordo verso chi guarda
        void AxisLabels()
        {
            var a = scene.Axes;
            var ink = Ink;
            var dim = Color.FromRgb((byte)((ink.R * 3 + 128) / 4), (byte)((ink.G * 3 + 128) / 4), (byte)((ink.B * 3 + 128) / 4));
            const double off = 5;
            Func<double> ySide = () => camera.Position.Y >= 0 ? 1 : -1, xSide = () => camera.Position.X >= 0 ? 1 : -1;
            Func<double, double, double> side = (s, len) => s * (len / 2 + off);
            Func<double> yEdge = () => ySide() > 0 ? a[1].Hi : a[1].Lo, xEdge = () => xSide() > 0 ? a[0].Hi : a[0].Lo;
            AddLabel(a[0].Label, 16, true, Color.FromRgb(255, 120, 110), () => Map((a[0].Lo + a[0].Hi) / 2, yEdge(), a[2].Lo, a[3].Lo) + new Vector3D(0, ySide() * off * 2.6, -3), true);
            AddLabel(a[1].Label, 16, true, Color.FromRgb(110, 205, 120), () => Map(xEdge(), (a[1].Lo + a[1].Hi) / 2, a[2].Lo, a[3].Lo) + new Vector3D(xSide() * off * 2.6, 0, -3), true);
            AddLabel(a[2].Label, 16, true, Color.FromRgb(105, 165, 255), () => Map(xEdge(), ySide() > 0 ? a[1].Lo : a[1].Hi, a[2].Hi, a[3].Lo) + new Vector3D(xSide() * off, -ySide() * off * 0.6, 6), true);
            foreach (double x0 in Ticks(a[0], 6)) { double x = x0; AddLabel(TickText(x), 13, false, dim, () => Map(x, yEdge(), a[2].Lo, a[3].Lo) + new Vector3D(0, ySide() * off, -1), true); }
            foreach (double y0 in Ticks(a[1], 8)) { double y = y0; AddLabel(TickText(y), 13, false, dim, () => Map(xEdge(), y, a[2].Lo, a[3].Lo) + new Vector3D(xSide() * off, 0, -1), true); }
            // asse z: sullo spigolo di lato (x vicino, y lontano)
            foreach (double z0 in Ticks(a[2], 5)) { double z = z0; AddLabel(TickText(z), 13, false, dim, () => Map(xEdge(), ySide() > 0 ? a[1].Lo : a[1].Hi, z, a[3].Lo) + new Vector3D(xSide() * off, -ySide() * off * 0.6, 0), true); }
            if (scene.HasW)
            {
                // la quarta dimensione: da uno spigolo, in arancione
                AddLabel("W: " + a[3].Label, 16, true, Color.FromRgb(255, 175, 70), () => Map(a[0].Lo, a[1].Lo, a[2].Hi, a[3].Hi) + new Vector3D(0, 0, 6), true);
                foreach (double w0 in Ticks(a[3], 4)) { double w = w0; AddLabel(TickText(w), 12, false, Color.FromRgb(225, 160, 80), () => Map(a[0].Lo, a[1].Lo, a[2].Hi, w), true); }
            }
        }

        void AddLabels(SceneObj o)
        {
            if (o.Labels == null) return;
            var c = o.Kind == "text" || o.Col == null ? Color.FromRgb((byte)(o.Rgb >> 16), (byte)(o.Rgb >> 8), (byte)o.Rgb) : Ink;
            if (!dark && c.R > 200 && c.G > 200 && c.B > 180) c = Ink;
            for (int i = 0; i < o.Labels.Length; i++)
            {
                if (string.IsNullOrEmpty(o.Labels[i]) || Bad(o.X[i]) || Bad(o.Y[i]) || Bad(o.Z[i]) || Bad(o.W[i]) || !Inside(o, i)) continue;
                int k = i;
                double up = o.Kind == "text" ? 0 : 2.4 * Math.Max(1, o.Size);
                AddLabel(o.Labels[i], o.Kind == "text" ? 15 : 12.5, o.Kind == "text", c, () => Map(o.X[k], o.Y[k], o.Z[k], o.W[k]) + (scene.Flat ? new Vector3D(0, up, 0) : new Vector3D(0, 0, up)), o.Kind == "text");
            }
        }

        // Posizione delle scritte sullo schermo. La proiezione si calcola qui (e non con TransformToAncestor)
        // così vale subito anche per le immagini fatte fuori dallo schermo.
        void PlaceLabels()
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 10 || h < 10 || scene == null) return;
            PrepareRotation();
            var look = camera.LookDirection; look.Normalize();
            var right = Vector3D.CrossProduct(look, camera.UpDirection); right.Normalize();
            var up = Vector3D.CrossProduct(right, look);
            double f = w / 2 / Math.Tan(camera.FieldOfView / 2 * Math.PI / 180);
            var placed = new List<Rect>();
            foreach (var l in labels)
            {
                var d = l.At() - camera.Position;
                double z = Vector3D.DotProduct(d, look);
                if (z < 1) { l.Block.Visibility = Visibility.Hidden; continue; }
                double x = w / 2 + Vector3D.DotProduct(d, right) * f / z, y = h / 2 - Vector3D.DotProduct(d, up) * f / z;
                var sz = l.Block.DesiredSize;
                var r = new Rect(x - sz.Width / 2, l.Center ? y - sz.Height / 2 : y - sz.Height - 2, sz.Width, sz.Height);
                // scritte una sull'altra: resta la prima
                bool hide = placed.Any(q => q.IntersectsWith(r));
                l.Block.Visibility = hide ? Visibility.Hidden : Visibility.Visible;
                if (hide) continue;
                placed.Add(r);
                Canvas.SetLeft(l.Block, r.X);
                Canvas.SetTop(l.Block, r.Y);
            }
        }

        // --- telecamera ---

        void UpdateCamera()
        {
            double y = yaw * Math.PI / 180, p = pitch * Math.PI / 180;
            var pos = target + new Vector3D(Math.Cos(p) * Math.Cos(y), Math.Cos(p) * Math.Sin(y), Math.Sin(p)) * distance;
            camera.Position = pos;
            camera.LookDirection = target - pos;
            camera.UpDirection = Math.Abs(pitch) > 89 ? new Vector3D(-Math.Cos(y), -Math.Sin(y), 0) * Math.Sign(pitch) : new Vector3D(0, 0, 1);
            camera.NearPlaneDistance = Math.Max(0.1, distance / 500);
            camera.FarPlaneDistance = distance * 10 + 2000;
            var ld = target - pos; ld.Normalize();
            headLight.Direction = ld + new Vector3D(0.2, 0.2, -0.3);
            PlaceLabels();
        }

        public double[] Camera
        {
            get { return new[] { target.X, target.Y, target.Z, distance, yaw, pitch, rot4[0], rot4[1], rot4[2] }; }
            set
            {
                if (value == null || value.Length < 9) return;
                target = new Point3D(value[0], value[1], value[2]);
                distance = value[3]; yaw = value[4]; pitch = value[5];
                rot4 = new[] { value[6], value[7], value[8] };
                UpdateCamera();
                Rebuild();
            }
        }

        // Gira attorno alla scena (pulsante Gira)
        public void OrbitBy(double degrees) { if (scene != null && scene.Flat) return; yaw = (yaw + degrees) % 360; UpdateCamera(); }

        public void SetView(View v)
        {
            if (scene != null && scene.Flat) { yaw = scene.Yaw; pitch = scene.Pitch; ZoomToFit(); return; }
            switch (v)
            {
                case View.Front: yaw = -90; pitch = 0; break;
                case View.Top: yaw = -90; pitch = 89.99; break;
                case View.Right: yaw = 0; pitch = 0; break;
                default:
                    yaw = scene != null ? scene.Yaw : -60; pitch = scene != null ? scene.Pitch : 24;
                    break;
            }
            ZoomToFit();
        }

        // Inquadra la scatola degli assi: la distanza più piccola da cui ci stanno tutti gli spigoli
        public void ZoomToFit()
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 10 || h < 10) { w = 1000; h = 700; }
            var b = bounds.IsEmpty ? new Rect3D(-50, -50, -35, 100, 100, 70) : bounds;
            if (scene != null && scene.Flat) b = new Rect3D(b.X, b.Y, b.Z + b.SizeZ / 2, b.SizeX, b.SizeY, 0);
            else if (scene != null && !scene.Frame)   // senza la scatola gli angoli sono vuoti: si inquadra più da vicino
                b = new Rect3D(b.X + b.SizeX * 0.19, b.Y + b.SizeY * 0.19, b.Z + b.SizeZ * 0.19, b.SizeX * 0.62, b.SizeY * 0.62, b.SizeZ * 0.62);
            target = new Point3D(b.X + b.SizeX / 2, b.Y + b.SizeY / 2, b.Z + b.SizeZ / 2);
            double y = yaw * Math.PI / 180, p = pitch * Math.PI / 180;
            var dir = new Vector3D(Math.Cos(p) * Math.Cos(y), Math.Cos(p) * Math.Sin(y), Math.Sin(p));
            var look = -dir;
            var upv = Math.Abs(pitch) > 89 ? new Vector3D(-Math.Cos(y), -Math.Sin(y), 0) : new Vector3D(0, 0, 1);
            var right = Vector3D.CrossProduct(look, upv); right.Normalize();
            var up = Vector3D.CrossProduct(right, look);
            double tx = Math.Tan(camera.FieldOfView / 2 * Math.PI / 180), ty = tx * h / w;
            double need = 20;
            for (int c = 0; c < 8; c++)
            {
                var v = new Vector3D(((c & 1) == 0 ? -0.5 : 0.5) * b.SizeX, ((c & 2) == 0 ? -0.5 : 0.5) * b.SizeY, ((c & 4) == 0 ? -0.5 : 0.5) * b.SizeZ);
                double depth = Vector3D.DotProduct(v, look);
                need = Math.Max(need, Math.Abs(Vector3D.DotProduct(v, right)) / tx - depth);
                need = Math.Max(need, Math.Abs(Vector3D.DotProduct(v, up)) / ty - depth);
            }
            distance = scene != null && scene.Flat ? need * 1.12 : need * 1.18 + 12;
            UpdateCamera();
        }

        // --- mouse ---

        Point last, downAt;
        MouseButton? dragging;
        double moved;

        void OnDown(object s, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2) { ZoomToFit(); return; }
            dragging = e.ChangedButton;
            last = downAt = e.GetPosition(this);
            moved = 0;
            CaptureMouse();
        }

        void OnUp(object s, MouseButtonEventArgs e)
        {
            bool click = dragging == MouseButton.Left && e.ChangedButton == MouseButton.Left && moved < 4;
            dragging = null;
            ReleaseMouseCapture();
            if (click && Picked != null) Picked(Hit(e.GetPosition(this)));
        }

        void OnMove(object s, MouseEventArgs e)
        {
            if (dragging == null) return;
            var p = e.GetPosition(this);
            double dx = p.X - last.X, dy = p.Y - last.Y;
            last = p;
            moved = Math.Max(moved, (p - downAt).Length);
            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0, shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            if (dragging == MouseButton.Left && ctrl && scene != null && scene.HasW)
            {
                // quarta dimensione: orizzontale = piano XW, verticale = piano ZW, con Maiusc = piano YW
                rot4[shift ? 1 : 0] = Wrap(rot4[shift ? 1 : 0] + dx * 0.4);
                rot4[2] = Wrap(rot4[2] - dy * 0.4);
                Rebuild();
                if (Rotated4 != null) Rotated4();
                return;
            }
            if (dragging == MouseButton.Left && !shift && !(scene != null && scene.Flat))
            {
                yaw -= dx * 0.4;
                pitch = Math.Max(-89.99, Math.Min(89.99, pitch + dy * 0.4));
            }
            else
            {
                var look = camera.LookDirection; look.Normalize();
                var right = Vector3D.CrossProduct(look, camera.UpDirection); right.Normalize();
                var up = Vector3D.CrossProduct(right, look);
                double k = 2 * distance * Math.Tan(camera.FieldOfView / 2 * Math.PI / 180) / Math.Max(1, ActualWidth);
                target = target - right * dx * k + up * dy * k;
            }
            UpdateCamera();
        }

        public static double Wrap(double a) { a = (a + 180) % 360; if (a < 0) a += 360; return a - 180; }

        void OnWheel(object s, MouseWheelEventArgs e)
        {
            distance = Math.Max(5, Math.Min(5000, distance * Math.Pow(0.88, e.Delta / 120.0)));
            UpdateCamera();
        }

        PickInfo Hit(Point at)
        {
            PickInfo info = null, glass = null;
            VisualTreeHelper.HitTest(viewport, null, r =>
            {
                var rr = r as RayMeshGeometry3DHitTestResult;
                MeshInfo mi;
                if (rr == null || !meshes.TryGetValue(rr.MeshHit, out mi)) return HitTestResultBehavior.Continue;
                int a = mi.Index[rr.VertexIndex1], b = mi.Index[rr.VertexIndex2], c = mi.Index[rr.VertexIndex3];
                double wa = rr.VertexWeight1, wb = rr.VertexWeight2, wc = rr.VertexWeight3;
                var o = mi.Obj;
                if (o.Kind == "points") { b = c = a; }
                Func<double[], double> mix = v => v[a] * wa + v[b] * wb + v[c] * wc;
                info = new PickInfo { Obj = o, U = mix(o.U), V = mix(o.V), X = mix(o.X), Y = mix(o.Y), Z = mix(o.Z), W = mix(o.W) };
                if (o.Kind == "points" && o.Details != null) info.Detail = o.Details[a];
                if (o.Kind == "points" && o.Cards != null) info.Card = o.Cards[a];
                // una superficie quasi trasparente lascia passare il clic: conta solo se dietro non c'è altro
                if (o.Kind == "surface" && o.Opacity < 0.5) { glass = glass ?? info; info = null; return HitTestResultBehavior.Continue; }
                return HitTestResultBehavior.Stop;
            }, new PointHitTestParameters(at));
            return info ?? (scene != null && scene.Frame ? glass : null);
        }

        // --- immagini ---

        public BitmapSource Render(double scale)
        {
            UpdateLayout();
            int w = Math.Max(1, (int)(ActualWidth * scale)), h = Math.Max(1, (int)(ActualHeight * scale));
            var rtb = new RenderTargetBitmap(w, h, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            // il margine del contenitore non deve spostare il disegno
            rtb.Render(this);
            rtb.Freeze();
            return rtb;
        }

        public SD.Bitmap CurrentImage(double scale) { return ToGdi(Render(scale)); }

        // Per l'assistente: la vista attuale grande, e accanto dall'alto e di fronte
        public byte[] Snapshot(int width, string caption)
        {
            double aw = Math.Max(50, ActualWidth), ah = Math.Max(50, ActualHeight);
            int w = width, h = (int)(width * ah / aw);
            var cam = Camera;
            using (var main = ToGdi(Render(Math.Min(1.0, (double)w / aw))))
            {
                SD.Bitmap top, front;
                yaw = -90; pitch = 89.99; ZoomToFit();
                top = ToGdi(Render(Math.Min(1.0, 0.6 * w / aw)));
                yaw = -90; pitch = 0; ZoomToFit();
                front = ToGdi(Render(Math.Min(1.0, 0.6 * w / aw)));
                target = new Point3D(cam[0], cam[1], cam[2]); distance = cam[3]; yaw = cam[4]; pitch = cam[5];
                UpdateCamera();
                using (top) using (front)
                using (var bmp = new SD.Bitmap(main.Width + Math.Max(top.Width, front.Width), Math.Max(main.Height, top.Height + front.Height) + 22))
                using (var gr = SD.Graphics.FromImage(bmp))
                using (var font = new SD.Font("Segoe UI", 10f, SD.FontStyle.Bold))
                {
                    gr.Clear(SD.Color.White);
                    gr.DrawImage(main, 0, 0, main.Width, main.Height);
                    gr.DrawImage(top, main.Width, 0, top.Width, top.Height);
                    gr.DrawImage(front, main.Width, top.Height, front.Width, front.Height);
                    gr.DrawString("top (from +z)", font, SD.Brushes.Orange, main.Width + 6, 4);
                    gr.DrawString("front (from -y)", font, SD.Brushes.Orange, main.Width + 6, top.Height + 4);
                    gr.DrawString("current view · " + caption, font, SD.Brushes.Black, 6, bmp.Height - 20);
                    using (var ms = new MemoryStream())
                    {
                        var enc = SD.Imaging.ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == SD.Imaging.ImageFormat.Jpeg.Guid);
                        var ps = new SD.Imaging.EncoderParameters(1);
                        ps.Param[0] = new SD.Imaging.EncoderParameter(SD.Imaging.Encoder.Quality, 82L);
                        bmp.Save(ms, enc, ps);
                        return ms.ToArray();
                    }
                }
            }
        }

        static SD.Bitmap ToGdi(BitmapSource src)
        {
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(src));
            using (var ms = new MemoryStream())
            {
                enc.Save(ms);
                ms.Position = 0;
                using (var tmp = new SD.Bitmap(ms)) return new SD.Bitmap(tmp);
            }
        }
    }
}
