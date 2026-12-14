// Istruzioni per l'assistente, lettura delle sue risposte e taccuino del ragionamento.
// L'assistente risponde con un JSON: { "say", "name", "scene" | "preset", "compute": [...], "steps": [...] }.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using Corbol;

namespace CorbolZ
{
    static class Prompt
    {
        public static string System()
        {
            string presets = string.Join("\n", Preset.All().Select(p => "- " + p.Id + ": " + p.Title));
            return @"You are the mathematical assistant of CorbolZ, a Windows app to explore the Riemann Hypothesis (RH) graphically, in 3 and 4 dimensions plus colour.
The user wants to reason towards a proof with pictures. You draw scenes, run numerical checks, and keep a rigorous notebook of the reasoning.

# Honesty rules (most important)
- RH is OPEN. Never say or imply that it has been proved here. A picture or a numerical check is evidence or a counterexample, never a proof. If the user believes they have a proof, look for the gap first and name it precisely.
- Keep apart: known theorem (give author and year, only if you are sure), deduction (from listed steps), numerical evidence (which range), conjecture, gap, refuted. If you are not sure a statement is a theorem, call it a conjecture or say you are unsure. Never invent references.
- Davenport-Heilbronn test: function dh(s) has a functional equation of the same kind as zeta and zeros off the line (0.808517+85.699348i). For every argument ask: would it also apply to dh? If yes, the argument cannot prove RH: say so and mark it. A valid argument must use the Euler product (the primes) or something else dh lacks.
- Beware of evidence: Mertens' conjecture and pi(x)<li(x) look true numerically and are false. S(t) grows extremely slowly, so computed ranges are not asymptotic.
- Never invent numeric values: ask the app with ""compute"".
- Be constructive: propose the next concrete picture, check or sub-question. Explain in plain words; the user is curious and not necessarily a mathematician.

# Answer format
Answer ONLY with one JSON object, no text before or after, no code fences:
{""say"": ""..."", ""name"": ""short-file-name"", ""scene"": {...}, ""preset"": ""id"", ""compute"": [""formula"", ...], ""steps"": [...], ""remove_steps"": [""id""]}
All fields are optional except ""say"" (in the user's language, plain text, no LaTeX: use Unicode such as zeta = ζ, √, Σ, ≤).
- ""scene"": the COMPLETE new scene, replaces the current one. Omit it when the picture does not change. ""preset"": load a ready-made scene by id instead.
- ""compute"": up to 12 formulas without free variables. The app evaluates them and sends you the results in a new message, then you answer; at most 4 rounds in a row. Use it before stating any number, to test a claim or hunt for counterexamples. In a compute round ""say"" can be one short line.
- ""steps"": notebook entries to add or update: {""id"":""short-id"", ""title"":""..."", ""text"":""..."", ""status"":""known|derived|numeric|conjecture|gap|refuted|idea"", ""dh"":""pass|fail|na"", ""scene"":true}. Same id = update. dh: pass = the argument does NOT apply to Davenport-Heilbronn (good), fail = it would apply to it too (so it cannot suffice), na = not relevant. ""scene"":true stores the scene of this answer (or the current one) with the step. Add steps only when the reasoning really advances, and keep each one checkable.

# Scene
{""title"":""..."", ""note"":""one line shown under the title"",
 ""axes"": {""x"":{""label"":""σ"",""range"":[0,1],""length"":100}, ""y"":{...}, ""z"":{...}, ""w"":{...}},
 ""params"": [{""name"":""a"",""label"":""..."",""min"":0,""max"":1,""step"":0.01,""value"":0.5}],
 ""view"": {""yaw"":-60,""pitch"":24,""rot4"":[XW,YW,ZW],""persp"":0},
 ""objects"": [...]}
- z points up. range may be omitted (automatic); give it when there are poles. length = drawn length (default x 100, y 100, z 70, w 80; max 400). Surfaces are clipped to the ranges.
- The 4th axis ""w"" is optional; with it the user can rotate in the planes XW, YW, ZW (degrees, orthographic projection). Colour is a fifth dimension.
- params become sliders (at most 8); usable in every formula, range and count. Names: not i, e, pi, s, u, v, t, n.
Objects (any coordinate is a formula, a string or a number; keep ""name"" short):
- {""type"":""surface"",""u"":[from,to,count],""v"":[from,to,count],""x"":""u"",""y"":""v"",""z"":""abs(zeta(u+i*v))"",""w"":""..."",""color"":...,""colormap"":...,""opacity"":1}   variables u, v, and s = u+i*v. At most 60000 points (e.g. 120 x 400)
- {""type"":""curve"",""t"":[from,to,count],""x"":""..."",""y"":""..."",""z"":""..."",""w"":""..."",""color"":...,""width"":1}   at most 8000 points
- {""type"":""points"",""n"":[from,to,step],""if"":""isprime(n)"",""x"":""n"",""y"":""..."",""z"":""..."",""color"":...,""size"":1,""label"":""γ{n} = {g(n):0.00}""}   at most 4000 points; label: {formula:format}
- {""type"":""points"" or ""curve"",""data"":{""columns"":[""name"",...],""rows"":[[1,2.5],[2,3.1]],""labels"":[""..."",...]},""x"":""c1"",""y"":""c2"",""z"":""c3"",""w"":""c4"",""color"":""c5""}   table data (e.g. sent by CorbolCalc): c1, c2, ... = the columns of the row, n = row number; at most 20000 rows. When you change such a scene, copy ""data"" unchanged.
- {""type"":""text"",""at"":[x,y,z],""text"":""..."",""color"":""#FFFFFF""}
color: ""#rrggbb"" or a formula mapped with colormap phase (for angles: arg(...)), viridis, heat, diverging (centred on 0), gray; optional color_range:[lo,hi].
Good pictures: one idea per scene; explicit ranges; critical line in white, zeros in yellow #FFD84A, primes in orange #FF8C28, off-line zeros in red #FF3B3B; zeros as peaks with -log(abs(...)).

# Formulas
Complex numbers, i, pi, e, egamma; + - * / ^, comparisons, if(cond,a,b), sum(k,a,b,expr), prod(k,a,b,expr), |z|.
re im abs arg conj exp log log10 sqrt sin cos tan sinh cosh tanh asin acos atan atan2 floor ceil round sign min max mod clamp
zeta(s) eta(s) xi(s) xis(s)=xi scaled to be visible for large t, dzeta(s) derivative, L3(s) L4(s) Dirichlet L mod 3, 4; dh(s) Davenport-Heilbronn, ddh(s); gamma lgamma hurwitz(s,a)
Z(t) Hardy, theta(t) Riemann-Siegel, S(t), N(T) zeros up to T in the table, Narg(T) = zeros in the whole strip up to T by the argument of zeta (independent check)
g(n) imaginary part of the n-th zero (n <= " + Zeros.Limit + @"), rho(n) = 1/2+i*g(n), gap(n) normalised spacing, pair(r,width,N) pair correlation
H(lambda,z) de Bruijn-Newman, scaled by e^(pi|Re z|/8)(1+|Re z|/4)^(-7/4); zeros of H(0,.) at 2*g(n); |Re z| <= 1200
lic(n) Li coefficients (from the zeros on the line: positive by construction, they do not test RH)
p(n) n-th prime, isprime pix(x)=pi(x) psi(x) thetax(x) Lambda(n) mu(n) M(x) sigma(n) harm(n) (x up to 1000000), li Ei R; psiN(x,N), piN(x,N) explicit formulas with N zeros; primewave(x,N), zerowave(t,P)
compute only: count(s0,s1,t0,t1) zeros of zeta in the rectangle by the argument principle, countdh, countL4 (same), root(s0) zero of zeta near s0, rootdh(s0). NaN = the border passes through a zero.
Double precision: about 10-12 digits for |t| up to a few thousand.

# Presets
" + presets + @"

# Each request
The message contains the current scene (JSON), its ranges, the notebook, the point the user clicked (if any) and usually an image: the current view plus top and front views. Words like ""this point"", ""qui"" refer to the clicked point. Use the image to check your own pictures: if it is empty, clipped or unreadable, fix it. If an error is reported, correct the scene and send it complete.";
        }
    }

    class AssistantReply
    {
        public string Say, Name, PresetId;
        public object Scene;
        public List<string> Compute = new List<string>();
        public List<object> Steps = new List<object>();
        public List<string> RemoveSteps = new List<string>();
        public bool IsJson;
    }

    static class AssistantParse
    {
        public static AssistantReply Parse(string text)
        {
            var r = new AssistantReply();
            var o = AiJson.ExtractObject(StripFences(text));
            if (o == null) { r.Say = (text ?? "").Trim(); return r; }
            r.IsJson = true;
            r.Say = AiJson.Str(o, "say") ?? AiJson.Str(o, "message") ?? "";
            r.Name = AiJson.Str(o, "name");
            r.PresetId = AiJson.Str(o, "preset");
            r.Scene = AiJson.Get(o, "scene") as IDictionary<string, object>;
            if (r.Scene == null && AiJson.Get(o, "objects") is IList) r.Scene = o;   // ha mandato solo la scena
            var c = AiJson.Get(o, "compute");
            if (c is string) r.Compute.Add((string)c);
            else if (c is IList) foreach (var x in (IList)c) { if (x != null && r.Compute.Count < 12) r.Compute.Add(x as string ?? Convert.ToString(x, CultureInfo.InvariantCulture)); }
            var st = AiJson.Get(o, "steps") as IList;
            if (st != null) foreach (var x in st) if (x is IDictionary<string, object>) r.Steps.Add(x);
            var rm = AiJson.Get(o, "remove_steps") as IList;
            if (rm != null) foreach (var x in rm) if (x is string) r.RemoveSteps.Add((string)x);
            return r;
        }

        static string StripFences(string t)
        {
            if (t == null) return null;
            t = t.Trim();
            if (t.StartsWith("```"))
            {
                int nl = t.IndexOf('\n');
                if (nl > 0) t = t.Substring(nl + 1);
                if (t.EndsWith("```")) t = t.Substring(0, t.Length - 3);
            }
            return t;
        }

        // I conti chiesti dall'assistente, una riga per formula (da un thread in background)
        public static string RunCompute(List<string> formulas, global::System.Threading.CancellationToken cancel)
        {
            var sb = new StringBuilder();
            foreach (var f in formulas)
            {
                cancel.ThrowIfCancellationRequested();
                string res;
                try { res = Expr.Format(Expr.Constant(f)); }
                catch (OperationCanceledException) { throw; }
                catch (ExprException ex) { res = "error: " + ex.Message; }
                catch (AggregateException ex) { res = "error: " + ex.Flatten().InnerExceptions[0].Message; }
                catch (Exception ex) { res = "error: " + ex.Message; }
                sb.Append(f).Append(" = ").Append(res).Append('\n');
            }
            return sb.ToString().TrimEnd();
        }
    }

    // Un passo del ragionamento
    class Step
    {
        public string Id = "", Title = "", Text = "", Status = "idea", Dh = "na";
        public object Scene;     // scena che lo illustra, o null

        public static readonly string[] Statuses = { "known", "derived", "numeric", "conjecture", "gap", "refuted", "idea" };
        public static readonly string[] DhValues = { "pass", "fail", "na" };

        public static string StatusText(string s)
        {
            switch (s)
            {
                case "known": return L.T("TEOREMA NOTO", "KNOWN THEOREM");
                case "derived": return L.T("DEDUZIONE (da controllare)", "DEDUCTION (to be checked)");
                case "numeric": return L.T("VERIFICA NUMERICA", "NUMERICAL CHECK");
                case "conjecture": return L.T("CONGETTURA", "CONJECTURE");
                case "gap": return L.T("LACUNA", "GAP");
                case "refuted": return L.T("SMENTITO", "REFUTED");
                default: return L.T("IDEA", "IDEA");
            }
        }

        public static string DhText(string d)
        {
            return d == "pass" ? L.T("prova D–H: superata (non varrebbe per Davenport–Heilbronn)", "D–H test: passed (would not apply to Davenport–Heilbronn)")
                 : d == "fail" ? L.T("prova D–H: NON superata (varrebbe anche per Davenport–Heilbronn)", "D–H test: FAILED (would also apply to Davenport–Heilbronn)") : "";
        }

        public Dictionary<string, object> ToJson(bool withScene)
        {
            var d = new Dictionary<string, object> { { "id", Id }, { "title", Title }, { "text", Text }, { "status", Status }, { "dh", Dh } };
            if (withScene && Scene != null) d["scene"] = Scene;
            return d;
        }

        public static Step FromJson(object o)
        {
            var s = new Step { Id = AiJson.Str(o, "id") ?? "", Title = AiJson.Str(o, "title") ?? "", Text = AiJson.Str(o, "text") ?? "" };
            s.Status = Valid(AiJson.Str(o, "status"), Statuses, "idea");
            s.Dh = Valid(AiJson.Str(o, "dh"), DhValues, "na");
            s.Scene = AiJson.Get(o, "scene") as IDictionary<string, object>;
            return s;
        }

        public static string Valid(string v, string[] ok, string def) { return v != null && ok.Contains(v) ? v : def; }

        // Da dove si parte: che cosa si sa e dov'è il buco
        public static List<Step> Starter()
        {
            return new List<Step>
            {
                new Step { Id = "goal", Status = "gap", Title = L.T("Obiettivo: l'ipotesi di Riemann (APERTA dal 1859)", "Goal: the Riemann hypothesis (OPEN since 1859)"),
                    Text = L.T("Tutti gli zeri non banali di ζ hanno parte reale 1/2. Questo passo resta una lacuna finché ogni anello della catena non è un teorema.", "All non-trivial zeros of ζ have real part 1/2. This step stays a gap until every link of the chain is a theorem.") },
                new Step { Id = "euler", Status = "known", Dh = "pass", Title = L.T("Prodotto di Eulero (1737): ζ(s) = Π 1/(1 − p^−s) per σ > 1", "Euler product (1737): ζ(s) = Π 1/(1 − p^−s) for σ > 1"),
                    Text = L.T("È il legame con i primi, e dice che ζ non ha zeri per σ > 1. Davenport–Heilbronn non ce l'ha: una dimostrazione deve passare di qui (o da qualcosa di equivalente).", "The link with primes; it says ζ has no zeros for σ > 1. Davenport–Heilbronn does not have it: a proof must go through here (or something equivalent).") },
                new Step { Id = "symmetry", Status = "known", Dh = "fail", Title = L.T("Equazione funzionale (Riemann, 1859): ξ(s) = ξ(1 − s)", "Functional equation (Riemann, 1859): ξ(s) = ξ(1 − s)"),
                    Text = L.T("Gli zeri vengono a coppie simmetriche rispetto alla retta. Da sola non basta: vale anche per Davenport–Heilbronn.", "Zeros come in pairs symmetric about the line. Not enough on its own: it also holds for Davenport–Heilbronn."), Scene = Preset.Find("xi").Scene() },
                new Step { Id = "pnt", Status = "known", Dh = "pass", Title = L.T("Nessuno zero su σ = 1 (Hadamard, de la Vallée Poussin, 1896)", "No zeros on σ = 1 (Hadamard, de la Vallée Poussin, 1896)"),
                    Text = L.T("Equivale al teorema dei numeri primi. Si ottiene dal prodotto di Eulero con 3 + 4cos θ + cos 2θ ≥ 0. Le regioni libere da zeri conosciute si stringono verso σ = 1 al crescere di t: non si conosce nessuna striscia σ > 1 − ε libera da zeri.", "Equivalent to the prime number theorem. Obtained from the Euler product with 3 + 4cos θ + cos 2θ ≥ 0. Known zero-free regions shrink towards σ = 1 as t grows: no zero-free strip σ > 1 − ε is known.") },
                new Step { Id = "hardy", Status = "known", Dh = "na", Title = L.T("Infiniti zeri sulla retta (Hardy, 1914); una frazione positiva (Selberg, 1942)", "Infinitely many zeros on the line (Hardy, 1914); a positive proportion (Selberg, 1942)"),
                    Text = L.T("Oggi si sa che più dei 5/12 degli zeri sono sulla retta (Pratt, Robles, Zaharescu, Zeindler, 2020). Anche il 100% «in densità» non sarebbe RH: ne basta uno fuori.", "Today more than 5/12 of the zeros are known to be on the line (Pratt, Robles, Zaharescu, Zeindler, 2020). Even 100% \"in density\" would not be RH: a single one off is enough.") },
                new Step { Id = "numeric", Status = "numeric", Title = L.T("Verificata fino all'altezza 3·10¹² (Platt, Trudgian, 2021)", "Verified up to height 3·10¹² (Platt, Trudgian, 2021)"),
                    Text = L.T("CorbolZ rifà il controllo in piccolo: conta gli zeri sulla retta e li confronta con N(T) (nella barra di stato). In doppia precisione, quindi un indizio e non una prova rigorosa.", "CorbolZ redoes the check on a small scale: it counts zeros on the line and compares with N(T) (status bar). In double precision, so evidence and not a rigorous proof."), Scene = Preset.Find("plane").Scene() },
                new Step { Id = "dh", Status = "known", Dh = "na", Title = L.T("Il controesempio di controllo: Davenport–Heilbronn (1936)", "The control counterexample: Davenport–Heilbronn (1936)"),
                    Text = L.T("Stessa forma di simmetria, zeri fuori dalla retta. Ogni nuovo passo va messo alla prova qui.", "Same kind of symmetry, zeros off the line. Every new step must be tested here."), Scene = Preset.Find("dh").Scene() },
                new Step { Id = "newman", Status = "known", Dh = "na", Title = L.T("Λ ≥ 0 (Rodgers, Tao, 2018) e Λ ≤ 0,2; RH ⇔ Λ ≤ 0", "Λ ≥ 0 (Rodgers, Tao, 2018) and Λ ≤ 0.2; RH ⇔ Λ ≤ 0"),
                    Text = L.T("Se RH è vera, gli zeri sono al limite della collisione: non c'è margine. Un argomento «robusto», che sopporta piccole perturbazioni, non può funzionare.", "If RH is true, zeros are on the verge of collision: there is no slack. A \"robust\" argument that tolerates small perturbations cannot work."), Scene = Preset.Find("flow").Scene() }
            };
        }
    }

    // JSON leggibile: gli oggetti corti stanno su una riga, quelli lunghi vanno a capo con il rientro
    static class JsonPretty
    {
        public static string Format(object o)
        {
            var sb = new StringBuilder();
            Write(sb, o, 0);
            return sb.ToString();
        }

        static void WriteCompact(StringBuilder sb, object o)
        {
            var d = o as IDictionary<string, object>;
            var a = o as IList;
            if (d != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (var kv in d)
                {
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(Str(kv.Key)).Append(": ");
                    WriteCompact(sb, kv.Value);
                }
                sb.Append('}');
            }
            else if (a != null && !(o is string))
            {
                sb.Append('[');
                for (int i = 0; i < a.Count; i++) { if (i > 0) sb.Append(", "); WriteCompact(sb, a[i]); }
                sb.Append(']');
            }
            else sb.Append(Scalar(o));
        }

        static void Write(StringBuilder sb, object o, int ind)
        {
            var cs = new StringBuilder();
            WriteCompact(cs, o);
            var d = o as IDictionary<string, object>;
            var a = o as IList;
            if (cs.Length + ind * 2 <= 90 || (d == null && (a == null || o is string))) { sb.Append(cs); return; }
            string pad = new string(' ', (ind + 1) * 2), end = new string(' ', ind * 2);
            int i = 0;
            if (d != null)
            {
                sb.Append("{\n");
                foreach (var kv in d)
                {
                    sb.Append(pad).Append(Str(kv.Key)).Append(": ");
                    Write(sb, kv.Value, ind + 1);
                    sb.Append(++i < d.Count ? ",\n" : "\n");
                }
                sb.Append(end).Append('}');
            }
            else
            {
                sb.Append("[\n");
                for (; i < a.Count; i++)
                {
                    sb.Append(pad);
                    Write(sb, a[i], ind + 1);
                    sb.Append(i + 1 < a.Count ? ",\n" : "\n");
                }
                sb.Append(end).Append(']');
            }
        }

        // come JSON, ma le lettere greche, gli apici e i segni < > & restano leggibili
        static string Str(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }

        static string Scalar(object o)
        {
            if (o == null) return "null";
            if (o is bool) return (bool)o ? "true" : "false";
            if (o is string) return Str((string)o);
            if (o is double) return ((double)o).ToString("R", CultureInfo.InvariantCulture);
            if (o is IFormattable) return ((IFormattable)o).ToString(null, CultureInfo.InvariantCulture);
            return Str(o.ToString());
        }
    }
}
