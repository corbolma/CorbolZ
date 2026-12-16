// La scena: assi (fino a 4 dimensioni più il colore), parametri con cursore, superfici, curve, punti e scritte.
// È un oggetto JSON, come il modello di Corbol3D: lo scrivono le viste pronte, l'assistente o l'utente a mano.
// Qui si legge e si calcola (in background); il disegno è in View4D.cs.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Corbol;

namespace CorbolZ
{
    class SceneAxis
    {
        public string Label = "";
        public double Lo = 0, Hi = 1;
        public bool Auto = true;
        public double Length = 100;      // lunghezza disegnata (unità della vista)
    }

    class SceneParam
    {
        public string Name, Label;
        public double Min, Max, Value, Step;
        public bool Integer { get { return Step >= 1 && Step == Math.Floor(Step) && Min == Math.Floor(Min); } }
        public string ValueText { get { return Value.ToString(Integer ? "0" : "0.####", CultureInfo.CurrentCulture); } }
    }

    // Un oggetto già calcolato: punti in coordinate dei dati (x, y, z, w)
    class SceneObj
    {
        public string Kind, Name;
        public int Nu, Nv;               // superficie: griglia Nu x Nv; curva e punti: Nu = quanti
        public double[] X, Y, Z, W;
        public double[] U, V;            // valori delle variabili (u, v | t | n)
        public double[] Col;             // valore del colore per punto, o null = tinta unita
        public bool Cyclic;              // colore = angolo (fase)
        public string ColorMap = "viridis";
        public double ColLo, ColHi;
        public int Rgb = 0xFF8C28;
        public double Opacity = 1, Size = 1;
        public bool Back = true;         // superficie: "back": false = si vede solo lo strato più vicino (un solido trasparente resta uniforme)
        public string[] Labels;
        public string[] Details;         // punti: che cosa mostrare al clic al posto delle coordinate
        public string[][] Cards;         // punti: domanda, risposta e nota, da scrivere nel riquadro dell'assistente al clic
        public string Key;               // superficie che non dipende dai parametri: com'è scritta, per riusarla quando si muove un cursore
        public int Count { get { return X.Length; } }
    }

    class BuiltScene
    {
        public string Title = "", Note = "";
        public SceneAxis[] Axes = { new SceneAxis(), new SceneAxis(), new SceneAxis(), new SceneAxis() };
        public bool HasW;
        public List<SceneParam> Params = new List<SceneParam>();
        public List<SceneObj> Objects = new List<SceneObj>();
        public double Yaw = -60, Pitch = 24, Persp;
        public double[] Rot4 = { 0, 0, 0 };
        public int Points;
        public bool Frame = true;        // "frame": false = senza la scatola degli assi
        public bool Flat;                // "flat": true = un disegno piano (x, y) visto dall'alto: si sposta e si ingrandisce, non si gira

        public string RangesText()
        {
            string[] n = { "x", "y", "z", "w" };
            var sb = new StringBuilder();
            for (int i = 0; i < (HasW ? 4 : 3); i++)
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0}{1}{2}: {3:0.####}..{4:0.####}", sb.Length > 0 ? ", " : "", n[i], Axes[i].Label.Length > 0 ? " (" + Axes[i].Label + ")" : "", Axes[i].Lo, Axes[i].Hi);
            return sb.ToString();
        }
    }

    static class SceneBuilder
    {
        const int MaxSurface = 60000, MaxCurve = 8000, MaxPoints = 4000, MaxLabels = 80, MaxObjects = 40;
        public const int MaxData = 20000, MaxDataCols = 40;

        static IDictionary<string, object> Dict(object o) { return o as IDictionary<string, object>; }
        static object Get(object o, string key) { return AiJson.Get(o, key); }
        static IList List(object o) { return o is string ? null : o as IList; }

        public static List<SceneParam> ReadParams(object scene)
        {
            var res = new List<SceneParam>();
            var l = List(Get(scene, "params"));
            if (l == null) return res;
            foreach (var o in l)
            {
                string name = AiJson.Str(o, "name");
                if (string.IsNullOrEmpty(name) || !char.IsLetter(name[0])) throw new ExprException(L.T("un parametro è senza nome", "a parameter has no name"));
                if (name == "i" || name == "u" || name == "v" || name == "t" || name == "n" || name == "s" || name == "pi" || name == "e")
                    throw new ExprException(L.F("«{0}» non può essere il nome di un parametro", "'{0}' cannot be a parameter name", name));
                var p = new SceneParam { Name = name, Label = AiJson.Str(o, "label") ?? name };
                p.Min = Num(Get(o, "min"), 0); p.Max = Num(Get(o, "max"), 1);
                if (p.Max <= p.Min) p.Max = p.Min + 1;
                p.Step = Num(Get(o, "step"), (p.Max - p.Min) / 200);
                if (!(p.Step > 0)) p.Step = (p.Max - p.Min) / 200;
                p.Value = Math.Max(p.Min, Math.Min(p.Max, Num(Get(o, "value"), p.Min)));
                res.Add(p);
                if (res.Count >= 8) break;
            }
            return res;
        }

        static double Num(object o, double def)
        {
            if (o == null) return def;
            try { double d = Expr.Constant(o as string ?? Convert.ToString(o, CultureInfo.InvariantCulture)).Real; return double.IsNaN(d) || double.IsInfinity(d) ? def : d; }
            catch (ExprException) { return def; }
        }

        class Ctx
        {
            public ExprScope Scope;
            public Complex[] Env;
            public CancellationToken Cancel;
            public Expr P(object v, ExprScope sc) { return Expr.Parse(v, sc); }
            public double Val(object v, double def)
            {
                if (v == null) return def;
                return Expr.Parse(v, Scope).EvalReal((Complex[])Env.Clone());
            }
        }

        // "private": true = contiene dati dell'utente (la memoria del Lisp): l'assistente non la riceve, né come testo né come
        // immagine, le altre app non la leggono e non si salva da sola
        public static bool IsPrivate(object scene) { return Get(scene, "private") is bool && (bool)Get(scene, "private"); }

        // Più viste della stessa scena: "views": [{"name", "objects", ...}, ...], "show": quale si vede (da 0).
        // Quello che una vista scrive prende il posto di quello scritto nella scena.
        public static List<string> ViewNames(object scene)
        {
            var l = List(Get(scene, "views"));
            return l == null ? new List<string>() : l.Cast<object>().Select((v, i) => AiJson.Str(v, "name") ?? (i + 1).ToString()).ToList();
        }

        public static int Shown(object scene)
        {
            int n = ViewNames(scene).Count;
            object s = Get(scene, "show");
            return n == 0 || !(s is int) ? 0 : Math.Max(0, Math.Min(n - 1, (int)s));
        }

        static object Effective(object scene)
        {
            var views = List(Get(scene, "views"));
            if (views == null || views.Count == 0 || Dict(scene) == null) return scene;
            var v = Dict(views[Shown(scene)]);
            if (v == null) return scene;
            var d = new Dictionary<string, object>(Dict(scene));
            foreach (var kv in v) d[kv.Key] = kv.Value;
            return d;
        }

        // Le schede di un oggetto di punti: "data": {"cards": [indici]} in "cards": [[domanda, risposta, nota], ...] della scena
        static string[][] Cards(object scene, object o, int count)
        {
            var all = List(Get(scene, "cards"));
            var idx = List(Get(Get(o, "data"), "cards"));
            if (all == null || idx == null) return null;
            var r = new string[count][];
            for (int i = 0; i < count && i < idx.Count; i++)
            {
                int k = idx[i] is int ? (int)idx[i] : -1;
                var c = k >= 0 && k < all.Count ? List(all[k]) : null;
                if (c != null) r[i] = c.Cast<object>().Select(x => Convert.ToString(x, CultureInfo.InvariantCulture)).ToArray();
            }
            return r;
        }

        // La scena come la riceve l'assistente
        public static string ForAi(object scene, BuiltScene built)
        {
            if (scene == null) return "Current scene: none.\n";
            if (IsPrivate(scene)) return "Current scene: private data of the user, not sent to you (neither text nor image). If the question is about it, say so; send a new scene only if asked.\n";
            return "Current scene (JSON):\n" + AiJson.Json.Serialize(scene) + "\n" + (built != null ? "Ranges: " + built.RangesText() + "\n" : "");
        }

        // prev = la stessa scena con altri valori dei parametri: le superfici che non ne dipendono non si ricalcolano
        public static BuiltScene Build(object scene, CancellationToken cancel, BuiltScene prev = null)
        {
            if (Dict(scene) == null) throw new ExprException(L.T("la scena deve essere un oggetto JSON con \"objects\"", "the scene must be a JSON object with \"objects\""));
            scene = Effective(scene);
            var b = new BuiltScene { Title = AiJson.Str(scene, "title") ?? "", Note = AiJson.Str(scene, "note") ?? "" };
            b.Params = ReadParams(scene);
            b.Frame = !(Get(scene, "frame") is bool) || (bool)Get(scene, "frame");
            b.Flat = Get(scene, "flat") is bool && (bool)Get(scene, "flat");
            Expr.Token = cancel;
            var ctx = new Ctx { Scope = new ExprScope(), Env = new Complex[ExprScope.Size], Cancel = cancel };
            foreach (var p in b.Params) ctx.Env[ctx.Scope.Add(p.Name)] = p.Value;

            var usesParams = b.Params.Count == 0 ? null : new Regex(@"\b(" + string.Join("|", b.Params.Select(p => Regex.Escape(p.Name))) + @")\b");

            var axes = Get(scene, "axes");
            string[] names = { "x", "y", "z", "w" };
            double[] defLen = { 100, 100, 70, 80 };
            for (int i = 0; i < 4; i++)
            {
                var a = Get(axes, names[i]);
                var ax = b.Axes[i];
                ax.Length = defLen[i];
                if (a is string) { ax.Label = (string)a; continue; }
                ax.Label = AiJson.Str(a, "label") ?? names[i];
                var r = List(Get(a, "range"));
                if (r != null && r.Count >= 2)
                {
                    ax.Lo = ctx.Val(r[0], 0); ax.Hi = ctx.Val(r[1], 1);
                    if (!(Math.Abs(ax.Hi - ax.Lo) > 1e-300) || double.IsInfinity(ax.Hi - ax.Lo)) throw new ExprException(L.F("asse {0}: intervallo vuoto", "axis {0}: empty range", names[i]));
                    if (ax.Lo > ax.Hi) { double t = ax.Lo; ax.Lo = ax.Hi; ax.Hi = t; }
                    ax.Auto = false;
                }
                ax.Length = Math.Max(20, Math.Min(400, ctx.Val(Get(a, "length"), defLen[i])));
            }

            var view = Get(scene, "view");
            b.Yaw = ctx.Val(Get(view, "yaw"), b.Yaw); b.Pitch = Math.Max(-89.9, Math.Min(89.9, ctx.Val(Get(view, "pitch"), b.Pitch)));
            b.Persp = Math.Max(0, Math.Min(1, ctx.Val(Get(view, "persp"), 0)));
            if (b.Flat) { b.Yaw = -90; b.Pitch = 89.9; }
            var rot = List(Get(view, "rot4"));
            if (rot != null) for (int i = 0; i < 3 && i < rot.Count; i++) b.Rot4[i] = ctx.Val(rot[i], 0);

            var objs = List(Get(scene, "objects"));
            if (objs == null || objs.Count == 0) throw new ExprException(L.T("la scena non ha oggetti (\"objects\")", "the scene has no \"objects\""));
            if (objs.Count > MaxObjects) throw new ExprException(L.F("troppi oggetti (massimo {0})", "too many objects (at most {0})", MaxObjects));
            int idx = 0;
            int[] palette = { 0xFF8C28, 0x4FB3FF, 0x7CDB5A, 0xFF5C7A, 0xC79BFF, 0xFFD84A, 0x3FD9C6, 0xE0A070 };
            foreach (var o in objs)
            {
                cancel.ThrowIfCancellationRequested();
                string type = (AiJson.Str(o, "type") ?? "").ToLowerInvariant();
                string name = AiJson.Str(o, "name") ?? type;
                try
                {
                    SceneObj so;
                    switch (type)
                    {
                        case "surface":
                            string key = AiJson.Json.Serialize(o);
                            if (usesParams != null && usesParams.IsMatch(key)) key = null;
                            so = prev == null || key == null ? null : prev.Objects.FirstOrDefault(x => x.Key == key);
                            if (so == null) so = Surface(o, ctx);
                            so.Key = key;
                            break;
                        case "curve": so = Get(o, "data") != null ? DataObj(o, ctx, true) : Curve(o, ctx); break;
                        case "points": so = Get(o, "data") != null ? DataObj(o, ctx, false) : PointsObj(o, ctx); break;
                        case "text": so = TextObj(o, ctx); break;
                        default: throw new ExprException(L.F("tipo sconosciuto: «{0}» (surface, curve, points, text)", "unknown type: '{0}' (surface, curve, points, text)", type));
                    }
                    so.Kind = type; so.Name = name;
                    if (type == "points") so.Cards = Cards(scene, o, so.Count);
                    if (type != "points" && so.Count > 0 && Enumerable.Range(0, so.Count).All(k => double.IsNaN(so.X[k] + so.Y[k] + so.Z[k] + so.W[k])))
                        throw new ExprException(L.T("nessun valore valido (tutti NaN): controlla gli intervalli", "no valid values (all NaN): check the ranges"));
                    if (so.Col == null && Get(o, "color") == null) so.Rgb = palette[idx % palette.Length];
                    if (Get(o, "w") != null) b.HasW = true;
                    b.Objects.Add(so);
                    b.Points += so.Count;
                }
                catch (ExprException ex) { throw new ExprException(L.F("oggetto {0} ({1}): {2}", "object {0} ({1}): {2}", idx + 1, name, ex.Message)); }
                catch (AggregateException ex)
                {
                    cancel.ThrowIfCancellationRequested();
                    throw new ExprException(L.F("oggetto {0} ({1}): {2}", "object {0} ({1}): {2}", idx + 1, name, ex.Flatten().InnerExceptions[0].Message));
                }
                idx++;
            }
            if (Get(axes, "w") != null) b.HasW = true;
            for (int i = 0; i < 4; i++) if (b.Axes[i].Auto) AutoRange(b, i);
            return b;
        }

        static double[] Coord(SceneObj o, int axis) { return axis == 0 ? o.X : axis == 1 ? o.Y : axis == 2 ? o.Z : o.W; }

        static void AutoRange(BuiltScene b, int axis)
        {
            double lo = double.MaxValue, hi = double.MinValue;
            foreach (var o in b.Objects)
            {
                var v = Coord(o, axis).Where(d => !double.IsNaN(d) && !double.IsInfinity(d)).ToArray();
                if (v.Length == 0) continue;
                double a, c;
                if (o.Kind == "surface" && axis >= 2 && v.Length > 400)
                {
                    // i poli non devono schiacciare il resto: si tolgono gli estremi
                    Array.Sort(v);
                    a = v[v.Length / 200]; c = v[v.Length - 1 - v.Length / 200];
                }
                else { a = v.Min(); c = v.Max(); }
                lo = Math.Min(lo, a); hi = Math.Max(hi, c);
            }
            if (lo > hi) { lo = 0; hi = 1; }
            if (hi - lo < 1e-9 * Math.Max(1, Math.Abs(hi))) { double m = (hi + lo) / 2, r = Math.Max(1, Math.Abs(m)) * 0.5; lo = m - r; hi = m + r; }
            b.Axes[axis].Lo = lo; b.Axes[axis].Hi = hi;
        }

        // [da, a, quanti]
        static void Range(object o, string key, Ctx ctx, double da, double db, int dn, out double a, out double b, out int n)
        {
            var r = List(Get(o, key));
            a = da; b = db; n = dn;
            if (r == null) return;
            if (r.Count > 0) a = ctx.Val(r[0], da);
            if (r.Count > 1) b = ctx.Val(r[1], db);
            if (r.Count > 2) n = (int)Math.Max(2, Math.Min(100000, ctx.Val(r[2], dn)));
            if (double.IsNaN(a) || double.IsNaN(b) || double.IsInfinity(a) || double.IsInfinity(b)) throw new ExprException(L.F("intervallo non valido per {0}", "invalid range for {0}", key));
        }

        static void Style(object o, SceneObj so, Ctx ctx, ExprScope sc, out Expr col)
        {
            col = null;
            so.Opacity = Math.Max(0.05, Math.Min(1, ctx.Val(Get(o, "opacity"), 1)));
            object c = Get(o, "color");
            string cs = c as string;
            if (cs != null && cs.StartsWith("#"))
            {
                int rgb;
                if (cs.Length != 7 || !int.TryParse(cs.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb)) throw new ExprException(L.F("colore non valido: {0} (si scrive #rrggbb)", "invalid color: {0} (use #rrggbb)", cs));
                so.Rgb = rgb;
                return;
            }
            string map = (AiJson.Str(o, "colormap") ?? "").ToLowerInvariant();
            if (c != null) col = Expr.Parse(c, sc);
            so.ColorMap = map.Length > 0 ? map : cs != null && cs.TrimStart().StartsWith("arg(") ? "phase" : "viridis";
            if (!Palette.Known(so.ColorMap)) throw new ExprException(L.F("colormap sconosciuta: {0} (phase, viridis, heat, diverging, gray)", "unknown colormap: {0} (phase, viridis, heat, diverging, gray)", so.ColorMap));
            so.Cyclic = so.ColorMap == "phase";
        }

        static void ColorRange(object o, SceneObj so, Ctx ctx)
        {
            if (so.Col == null || so.Cyclic) return;
            var r = List(Get(o, "color_range"));
            if (r != null && r.Count >= 2) { so.ColLo = ctx.Val(r[0], 0); so.ColHi = ctx.Val(r[1], 1); }
            else
            {
                var v = so.Col.Where(d => !double.IsNaN(d) && !double.IsInfinity(d)).ToArray();
                Array.Sort(v);
                if (v.Length > 0) { so.ColLo = v[v.Length / 100]; so.ColHi = v[v.Length - 1 - v.Length / 100]; }
                if (so.ColorMap == "diverging") { double m = Math.Max(Math.Abs(so.ColLo), Math.Abs(so.ColHi)); so.ColLo = -m; so.ColHi = m; }
            }
            if (!(so.ColHi > so.ColLo)) so.ColHi = so.ColLo + 1;
        }

        static void Alloc(SceneObj so, int n, bool color)
        {
            so.X = new double[n]; so.Y = new double[n]; so.Z = new double[n]; so.W = new double[n]; so.U = new double[n]; so.V = new double[n];
            if (color) so.Col = new double[n];
        }

        static double Real(Expr e, Complex[] env) { return e.Fn(env).Real; }

        static SceneObj Surface(object o, Ctx ctx)
        {
            double u0, u1, v0, v1; int nu, nv;
            Range(o, "u", ctx, 0, 1, 80, out u0, out u1, out nu);
            Range(o, "v", ctx, 0, 30, 160, out v0, out v1, out nv);
            nu = Math.Min(nu, 1000); nv = Math.Min(nv, 1000);
            if ((double)nu * nv > MaxSurface)
            {
                double k = Math.Sqrt(MaxSurface / ((double)nu * nv));
                nu = Math.Max(2, (int)(nu * k)); nv = Math.Max(2, (int)(nv * k));
                if ((double)nu * nv > MaxSurface) { if (nu > nv) nu = MaxSurface / nv; else nv = MaxSurface / nu; }
            }
            var sc = ctx.Scope.Clone();
            int su = sc.Add("u"), sv = sc.Add("v"), ss = sc.Add("s");
            var ex = Expr.Parse(Get(o, "x") ?? "u", sc); var ey = Expr.Parse(Get(o, "y") ?? "v", sc);
            var ez = Expr.Parse(Get(o, "z") ?? "0", sc); var ew = Expr.Parse(Get(o, "w") ?? "0", sc);
            var so = new SceneObj { Nu = nu, Nv = nv, Back = !(Get(o, "back") is bool) || (bool)Get(o, "back") };
            Expr col;
            Style(o, so, ctx, sc, out col);
            bool colorByZ = col == null && Get(o, "color") == null;
            if (colorByZ) col = ez;
            Alloc(so, nu * nv, col != null);
            Parallel.For(0, nu, new ParallelOptions { CancellationToken = ctx.Cancel }, i =>
            {
                var env = (Complex[])ctx.Env.Clone();
                Expr.Token = ctx.Cancel;
                double u = u0 + (u1 - u0) * i / (nu - 1);
                for (int j = 0; j < nv; j++)
                {
                    if ((j & 31) == 0) ctx.Cancel.ThrowIfCancellationRequested();
                    double v = v0 + (v1 - v0) * j / (nv - 1);
                    env[su] = u; env[sv] = v; env[ss] = new Complex(u, v);
                    int k = i * nv + j;
                    so.U[k] = u; so.V[k] = v;
                    so.X[k] = Real(ex, env); so.Y[k] = Real(ey, env); so.Z[k] = Real(ez, env); so.W[k] = Real(ew, env);
                    if (col != null) so.Col[k] = Real(col, env);
                }
            });
            ColorRange(o, so, ctx);
            return so;
        }

        static SceneObj Curve(object o, Ctx ctx)
        {
            double t0, t1; int n;
            Range(o, "t", ctx, 0, 1, 2, out t0, out t1, out n);
            if (List(Get(o, "t")) != null && List(Get(o, "t")).Count < 3) n = 600;
            n = Math.Min(n, MaxCurve);
            var sc = ctx.Scope.Clone();
            int st = sc.Add("t");
            var ex = Expr.Parse(Get(o, "x") ?? "t", sc); var ey = Expr.Parse(Get(o, "y") ?? "0", sc);
            var ez = Expr.Parse(Get(o, "z") ?? "0", sc); var ew = Expr.Parse(Get(o, "w") ?? "0", sc);
            var so = new SceneObj { Nu = n, Nv = 1 };
            Expr col;
            Style(o, so, ctx, sc, out col);
            so.Size = Math.Max(0.1, Math.Min(8, ctx.Val(Get(o, "width"), 1)));
            Alloc(so, n, col != null);
            Parallel.For(0, n, new ParallelOptions { CancellationToken = ctx.Cancel }, () => { Expr.Token = ctx.Cancel; return (Complex[])ctx.Env.Clone(); }, (i, state, env) =>
            {
                double t = t0 + (t1 - t0) * i / (n - 1);
                if ((i & 31) == 0) ctx.Cancel.ThrowIfCancellationRequested();
                env[st] = t;
                so.U[i] = t;
                so.X[i] = Real(ex, env); so.Y[i] = Real(ey, env); so.Z[i] = Real(ez, env); so.W[i] = Real(ew, env);
                if (col != null) so.Col[i] = Real(col, env);
                return env;
            }, env => { });
            ColorRange(o, so, ctx);
            return so;
        }

        // Punti numerati: n = [da, a, passo]; "if" facoltativo per tenerne solo alcuni (es. "isprime(n)")
        static SceneObj PointsObj(object o, Ctx ctx)
        {
            double a = 1, b = 1, step = 1;
            var r = List(Get(o, "n"));
            if (r != null)
            {
                if (r.Count > 0) a = Math.Round(ctx.Val(r[0], 1));
                b = r.Count > 1 ? Math.Round(ctx.Val(r[1], a)) : a;
                if (r.Count > 2) step = Math.Max(1, Math.Round(ctx.Val(r[2], 1)));
            }
            if (!(b - a < 1e7)) throw new ExprException(L.T("troppi punti", "too many points"));
            var sc = ctx.Scope.Clone();
            int sn = sc.Add("n");
            var ex = Expr.Parse(Get(o, "x") ?? "n", sc); var ey = Expr.Parse(Get(o, "y") ?? "0", sc);
            var ez = Expr.Parse(Get(o, "z") ?? "0", sc); var ew = Expr.Parse(Get(o, "w") ?? "0", sc);
            var cond = Get(o, "if") != null ? Expr.Parse(Get(o, "if"), sc) : null;
            var env0 = (Complex[])ctx.Env.Clone();
            var ns = new List<double>();
            for (double n = a; n <= b; n += step)
            {
                if ((ns.Count & 63) == 0) ctx.Cancel.ThrowIfCancellationRequested();
                if (cond != null) { env0[sn] = n; if (Real(cond, env0) == 0) continue; }
                ns.Add(n);
                if (ns.Count >= MaxPoints) break;
            }
            var so = new SceneObj { Nu = ns.Count, Nv = 1 };
            Expr col;
            Style(o, so, ctx, sc, out col);
            so.Size = Math.Max(0.1, Math.Min(10, ctx.Val(Get(o, "size"), 1)));
            Alloc(so, ns.Count, col != null);
            Parallel.For(0, ns.Count, new ParallelOptions { CancellationToken = ctx.Cancel }, () => { Expr.Token = ctx.Cancel; return (Complex[])ctx.Env.Clone(); }, (i, state, env) =>
            {
                env[sn] = ns[i];
                so.U[i] = ns[i];
                so.X[i] = Real(ex, env); so.Y[i] = Real(ey, env); so.Z[i] = Real(ez, env); so.W[i] = Real(ew, env);
                if (col != null) so.Col[i] = Real(col, env);
                return env;
            }, env => { });
            string label = AiJson.Str(o, "label");
            if (!string.IsNullOrEmpty(label) && ns.Count > 0)
            {
                var lab = LabelTemplate(label, sc);
                so.Labels = new string[ns.Count];
                for (int i = 0; i < Math.Min(ns.Count, MaxLabels); i++) { env0[sn] = ns[i]; so.Labels[i] = lab(env0); }
            }
            ColorRange(o, so, ctx);
            return so;
        }

        // Dati di una tabella (per esempio da CorbolCalc): "data": {"columns": [...], "rows": [[...], ...], "labels": [...]} oppure solo le righe.
        // Nelle formule c1, c2, ... sono le colonne della riga e n il numero della riga (da 1); x, y, z valgono c1, c2, c3 se mancano.
        static SceneObj DataObj(object o, Ctx ctx, bool curve)
        {
            var d = Get(o, "data");
            var rows = List(d) ?? List(Get(d, "rows"));
            if (rows == null) throw new ExprException(L.T("\"data\" vuole le righe: [[1, 2], [3, 4]] oppure {\"rows\": ...}", "\"data\" needs rows: [[1, 2], [3, 4]] or {\"rows\": ...}"));
            int nr = Math.Min(rows.Count, MaxData), nc = 0;
            for (int i = 0; i < nr; i++) { var r = List(rows[i]); if (r != null) nc = Math.Max(nc, r.Count); }
            nc = Math.Min(nc, MaxDataCols);
            var val = new double[nr, nc];
            for (int i = 0; i < nr; i++)
            {
                var r = List(rows[i]);
                for (int k = 0; k < nc; k++) val[i, k] = r != null && k < r.Count ? Cell(r[k]) : double.NaN;
            }
            var sc = ctx.Scope.Clone();
            int sn = sc.Add("n");
            var slot = new int[nc];
            for (int k = 0; k < nc; k++) slot[k] = sc.Add("c" + (k + 1));
            var ex = Expr.Parse(Get(o, "x") ?? "c1", sc); var ey = Expr.Parse(Get(o, "y") ?? (nc > 1 ? "c2" : "0"), sc);
            var ez = Expr.Parse(Get(o, "z") ?? (nc > 2 ? "c3" : "0"), sc); var ew = Expr.Parse(Get(o, "w") ?? "0", sc);
            var so = new SceneObj { Nu = nr, Nv = 1 };
            Expr col;
            Style(o, so, ctx, sc, out col);
            so.Size = curve ? Math.Max(0.1, Math.Min(8, ctx.Val(Get(o, "width"), 1))) : Math.Max(0.1, Math.Min(10, ctx.Val(Get(o, "size"), 1)));
            Alloc(so, nr, col != null);
            var env = (Complex[])ctx.Env.Clone();
            for (int i = 0; i < nr; i++)
            {
                if ((i & 255) == 0) ctx.Cancel.ThrowIfCancellationRequested();
                env[sn] = i + 1;
                for (int k = 0; k < nc; k++) env[slot[k]] = val[i, k];
                so.U[i] = i + 1;
                so.X[i] = Real(ex, env); so.Y[i] = Real(ey, env); so.Z[i] = Real(ez, env); so.W[i] = Real(ew, env);
                if (col != null) so.Col[i] = Real(col, env);
            }
            if (!curve)
            {
                var names = List(Get(d, "labels"));
                string label = AiJson.Str(o, "label");
                if (!string.IsNullOrEmpty(label) && nr > 0)
                {
                    var lab = LabelTemplate(label, sc);
                    so.Labels = new string[nr];
                    for (int i = 0; i < Math.Min(nr, MaxLabels); i++)
                    {
                        env[sn] = i + 1;
                        for (int k = 0; k < nc; k++) env[slot[k]] = val[i, k];
                        so.Labels[i] = lab(env);
                    }
                }
                else if (names != null && names.Cast<object>().Take(nr).Count(x => !string.IsNullOrEmpty(x as string)) <= MaxLabels && names.Count > 0)
                {
                    so.Labels = new string[nr];
                    for (int i = 0; i < nr && i < names.Count; i++) so.Labels[i] = Convert.ToString(names[i], CultureInfo.InvariantCulture);
                }
                var details = List(Get(d, "details"));
                if (details != null)
                {
                    so.Details = new string[nr];
                    for (int i = 0; i < nr && i < details.Count; i++) so.Details[i] = Convert.ToString(details[i], CultureInfo.InvariantCulture);
                }
            }
            ColorRange(o, so, ctx);
            return so;
        }

        // Una cella: numero, testo con un numero (anche con la virgola decimale) o vuota (NaN)
        static double Cell(object v)
        {
            if (v == null || v is bool) return v is bool && (bool)v ? 1 : double.NaN;
            string s = v as string;
            if (s == null)
            {
                try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return double.NaN; }
            }
            double x;
            return TableData.TryNumber(s, out x) ? x : double.NaN;
        }

        // Scritta in un punto: "at": [x, y, z, w], "text" (anche con {formula})
        static SceneObj TextObj(object o, Ctx ctx)
        {
            var at = List(Get(o, "at"));
            if (at == null || at.Count < 3) throw new ExprException(L.T("una scritta vuole \"at\": [x, y, z]", "a text needs \"at\": [x, y, z]"));
            var so = new SceneObj { Nu = 1, Nv = 1 };
            Expr col;
            Style(o, so, ctx, ctx.Scope, out col);
            so.Col = null;
            Alloc(so, 1, false);
            so.X[0] = ctx.Val(at[0], 0); so.Y[0] = ctx.Val(at[1], 0); so.Z[0] = ctx.Val(at[2], 0); so.W[0] = at.Count > 3 ? ctx.Val(at[3], 0) : 0;
            so.Labels = new[] { LabelTemplate(AiJson.Str(o, "text") ?? "", ctx.Scope)((Complex[])ctx.Env.Clone()) };
            if (so.Rgb == 0xFF8C28) so.Rgb = 0xFFFFFF;
            return so;
        }

        // "γ{n} = {g(n):0.000}": tra graffe una formula, dopo i due punti il formato
        static Func<Complex[], string> LabelTemplate(string text, ExprScope sc)
        {
            var parts = new List<Func<Complex[], string>>();
            int i = 0;
            while (i < text.Length)
            {
                int a = text.IndexOf('{', i);
                int b = a >= 0 ? text.IndexOf('}', a) : -1;
                if (a < 0 || b < 0) { string rest = text.Substring(i); parts.Add(e => rest); break; }
                string pre = text.Substring(i, a - i);
                parts.Add(e => pre);
                string body = text.Substring(a + 1, b - a - 1), fmt = "0.###";
                int c = body.LastIndexOf(':');
                if (c > 0) { fmt = body.Substring(c + 1); body = body.Substring(0, c); }
                var ex = Expr.Parse(body, sc);
                string f = fmt;
                parts.Add(e => { var z = ex.Fn(e); try { return z.Real.ToString(f, CultureInfo.InvariantCulture); } catch (FormatException) { return Expr.Format(z); } });
                i = b + 1;
            }
            return e => string.Concat(parts.Select(p => p(e)).ToArray());
        }
    }

    // Scale di colore: 256 colori ognuna
    static class Palette
    {
        static readonly Dictionary<string, double[][]> stops = new Dictionary<string, double[][]>
        {
            { "viridis", new[] { H(0x440154), H(0x482878), H(0x3E4A89), H(0x31688E), H(0x26828E), H(0x1F9E89), H(0x35B779), H(0x6DCD59), H(0xB4DE2C), H(0xFDE725) } },
            { "heat", new[] { H(0x0B0724), H(0x3B0F70), H(0x8C2981), H(0xDE4968), H(0xFE9F6D), H(0xFCFDBF) } },
            { "diverging", new[] { H(0x1B4FD8), H(0x6FA8FF), H(0xF4F4F4), H(0xFF9A76), H(0xD6221F) } },
            { "gray", new[] { H(0x303030), H(0xF0F0F0) } },
            // fase: 0 = rosso (reale positivo), 1/4 = giallo-verde (i), 1/2 = ciano (reale negativo), 3/4 = viola (-i)
            { "phase", new[] { H(0xE8463C), H(0xF2A23A), H(0xC9D645), H(0x4FC46A), H(0x2FBBC4), H(0x3F7FE0), H(0x7F5BE0), H(0xD04BB0), H(0xE8463C) } }
        };

        static double[] H(int rgb) { return new double[] { (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255 }; }
        public static bool Known(string n) { return stops.ContainsKey(n); }

        public static byte[] Bgra(string name)
        {
            var st = stops[Known(name) ? name : "viridis"];
            var px = new byte[256 * 4];
            for (int i = 0; i < 256; i++)
            {
                double f = i / 255.0 * (st.Length - 1);
                int k = Math.Min(st.Length - 2, (int)f);
                f -= k;
                for (int c = 0; c < 3; c++) px[i * 4 + 2 - c] = (byte)Math.Round(st[k][c] + (st[k + 1][c] - st[k][c]) * f);
                px[i * 4 + 3] = 255;
            }
            return px;
        }
    }
}
