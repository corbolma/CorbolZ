// Le formule di CorbolZ: numeri complessi, variabili, parametri e le funzioni di Zeta.cs.
// Esempi:  abs(zeta(u+i*v))   2*re(x^(0.5+i*g(n))/(0.5+i*g(n)))   sum(k,1,20,cos(g(k)*log(x)))   if(x>2, 1, 0)
// Le formule vengono da chi usa l'app o dall'assistente: si possono solo calcolare numeri, nient'altro.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Threading;

namespace CorbolZ
{
    class ExprException : Exception { public ExprException(string m) : base(m) { } }

    // Nomi delle variabili -> posizione nell'ambiente (un array di Complex per ogni thread)
    class ExprScope
    {
        public const int Size = 64;
        readonly Dictionary<string, int> slots = new Dictionary<string, int>(StringComparer.Ordinal);
        int next;
        public int Add(string name)
        {
            int s;
            if (slots.TryGetValue(name, out s)) return s;
            if (next >= Size) throw new ExprException(L.T("troppe variabili", "too many variables"));
            slots[name] = next;
            return next++;
        }
        public bool TryGet(string name, out int slot) { return slots.TryGetValue(name, out slot); }
        public IEnumerable<string> Names { get { return slots.Keys; } }
        // variabile locale (sum, prod): nuova posizione, nasconde quella di fuori
        public int Push(string name, out int old)
        {
            if (!slots.TryGetValue(name, out old)) old = -1;
            if (next >= Size) throw new ExprException(L.T("troppe variabili", "too many variables"));
            slots[name] = next;
            return next++;
        }
        public void Pop(string name, int old) { if (old < 0) slots.Remove(name); else slots[name] = old; }
        public ExprScope Clone()
        {
            var c = new ExprScope { next = next };
            foreach (var kv in slots) c.slots[kv.Key] = kv.Value;
            return c;
        }
    }

    delegate Complex ExprFn(Complex[] env);

    class Expr
    {
        // per fermare i conti lunghi (ogni thread che calcola imposta il suo)
        [ThreadStatic] public static CancellationToken Token;

        // quanto può essere lunga una somma
        const int MaxSum = 200000;

        public readonly string Text;
        public readonly ExprFn Fn;
        public readonly bool IsConstant;
        Expr(string text, ExprFn fn, bool constant) { Text = text; Fn = fn; IsConstant = constant; }

        public Complex Eval(Complex[] env) { return Fn(env); }
        public double EvalReal(Complex[] env) { return Fn(env).Real; }

        public static Expr Parse(object value, ExprScope scope)
        {
            if (value == null) throw new ExprException(L.T("formula mancante", "missing formula"));
            string s = value as string;
            if (s == null)
            {
                if (value is bool) s = (bool)value ? "1" : "0";
                else if (value is IFormattable && !(value is Complex)) s = ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
                else throw new ExprException(L.T("una formula deve essere un numero o un testo", "a formula must be a number or a string"));
            }
            if (s.Length > 4000) throw new ExprException(L.T("formula troppo lunga", "formula too long"));
            var p = new Parser(s, scope);
            return new Expr(s, p.Run(), p.Constant);
        }

        // Valore di una formula senza variabili
        public static Complex Constant(string text)
        {
            return Parse(text, new ExprScope()).Eval(new Complex[ExprScope.Size]);
        }

        public static string Format(Complex c)
        {
            var ci = CultureInfo.InvariantCulture;
            if (double.IsNaN(c.Real) || double.IsNaN(c.Imaginary)) return "NaN";
            if (Math.Abs(c.Imaginary) < 1e-14 * Math.Max(1, Math.Abs(c.Real))) return c.Real.ToString("G12", ci);
            return c.Real.ToString("G12", ci) + (c.Imaginary < 0 ? " - " : " + ") + Math.Abs(c.Imaginary).ToString("G12", ci) + "i";
        }

        // --- funzioni ---

        class Fun { public int Min, Max; public Func<Complex[], Complex> Call; public bool Constant = true; }

        static Complex C(double d) { return new Complex(d, 0); }
        static int N(Complex c)
        {
            if (double.IsNaN(c.Real)) return 0;
            double r = Math.Round(c.Real);
            return r > 2e9 ? 2000000000 : r < -2e9 ? -2000000000 : (int)r;
        }

        static readonly Dictionary<string, Fun> Funs = MakeFuns();

        public static IEnumerable<string> FunctionNames { get { return Funs.Keys; } }

        static Dictionary<string, Fun> MakeFuns()
        {
            var f = new Dictionary<string, Fun>(StringComparer.Ordinal);
            Action<string, Func<Complex, Complex>> one = (n, g) => f[n] = new Fun { Min = 1, Max = 1, Call = a => g(a[0]) };
            Action<string, Func<double, double>> real = (n, g) => f[n] = new Fun { Min = 1, Max = 1, Call = a => C(g(a[0].Real)) };
            Action<string, int, int, Func<Complex[], Complex>> any = (n, lo, hi, g) => f[n] = new Fun { Min = lo, Max = hi, Call = g };

            // elementari
            one("re", z => C(z.Real)); one("im", z => C(z.Imaginary));
            one("abs", z => C(Complex.Abs(z))); one("arg", z => C(z.Phase)); one("conj", z => Complex.Conjugate(z));
            one("exp", z => Complex.Exp(z));
            one("log", z => z.Imaginary == 0 && z.Real > 0 ? C(Math.Log(z.Real)) : Complex.Log(z)); f["ln"] = f["log"];
            one("log10", z => z.Imaginary == 0 && z.Real > 0 ? C(Math.Log10(z.Real)) : Complex.Log10(z));
            one("sqrt", z => z.Imaginary == 0 && z.Real >= 0 ? C(Math.Sqrt(z.Real)) : Complex.Sqrt(z));
            one("sin", z => Complex.Sin(z)); one("cos", z => Complex.Cos(z)); one("tan", z => Complex.Tan(z));
            one("sinh", z => Complex.Sinh(z)); one("cosh", z => Complex.Cosh(z)); one("tanh", z => Complex.Tanh(z));
            real("asin", Math.Asin); real("acos", Math.Acos); real("atan", Math.Atan);
            any("atan2", 2, 2, a => C(Math.Atan2(a[0].Real, a[1].Real)));
            real("floor", Math.Floor); real("ceil", Math.Ceiling); real("round", Math.Round); real("sign", x => Math.Sign(x));
            any("min", 2, 16, a => C(a.Min(z => z.Real))); any("max", 2, 16, a => C(a.Max(z => z.Real)));
            any("mod", 2, 2, a => C(a[0].Real - a[1].Real * Math.Floor(a[0].Real / a[1].Real)));
            any("clamp", 3, 3, a => C(Math.Max(a[1].Real, Math.Min(a[2].Real, a[0].Real))));

            // zeta e sorelle
            one("zeta", Zeta.Value); one("eta", Zeta.Eta); one("xi", Zeta.Xi); one("xis", z => Zeta.XiScaled(z, true));
            one("dzeta", z => Zeta.Derivative(Zeta.Value, z));
            one("dh", Zeta.DavenportHeilbronn); one("ddh", z => Zeta.Derivative(Zeta.DavenportHeilbronn, z));
            one("L4", Zeta.L4); one("L3", Zeta.L3);
            one("gamma", Zeta.Gamma); one("lgamma", Zeta.LogGamma);
            any("hurwitz", 2, 2, a => Zeta.Hurwitz(a[0], a[1].Real));
            real("Z", Zeta.Z); real("theta", Zeta.Theta); real("S", t => Zeta.S(Math.Max(1, t)));
            real("N", t => Zeros.CountUpTo(t)); real("Narg", t => Zeta.CountByArgument(Math.Max(1, t)));
            any("g", 1, 1, a => C(Zeros.Gamma(N(a[0]))));
            any("rho", 1, 1, a => new Complex(0.5, Zeros.Gamma(N(a[0]))));
            any("gap", 1, 1, a => { int n = N(a[0]); double x = Zeros.Gamma(n); return C((Zeros.Gamma(n + 1) - x) * Math.Log(x / (2 * Math.PI)) / (2 * Math.PI)); });
            any("pair", 1, 3, a => C(Zeta.PairCorrelation(a[0].Real, a.Length > 1 ? a[1].Real : 0.1, a.Length > 2 ? Math.Min(Zeros.Limit, N(a[2])) : 2000)));
            any("H", 2, 2, a => Flow.H(a[0].Real, a[1]));
            any("lic", 1, 1, a => C(Zeta.LiCoefficient(N(a[0]))));

            // conti: principio dell'argomento (zeri nel rettangolo) e ricerca di uno zero vicino a un punto
            any("count", 4, 4, a => C(Count(Zeta.Value, a, true)));
            any("countdh", 4, 4, a => C(Count(Zeta.DavenportHeilbronn, a, false)));
            any("countL4", 4, 4, a => C(Count(Zeta.L4, a, false)));
            one("root", z => Zeta.FindZero(Zeta.Value, z)); one("rootdh", z => Zeta.FindZero(Zeta.DavenportHeilbronn, z));

            // primi
            any("p", 1, 1, a => C(Primes.Nth(N(a[0]))));
            real("isprime", x => Primes.IsPrime(x) ? 1 : 0);
            real("pix", Primes.Pi); real("psi", Primes.Psi); real("thetax", Primes.ThetaCheb);
            real("Lambda", Primes.Lambda); real("mu", x => Primes.Mobius(x)); real("M", Primes.Mertens);
            real("sigma", Primes.Sigma); real("harm", Primes.Harmonic);
            real("li", Zeta.Li); real("Ei", Zeta.Ei); real("R", Zeta.R);
            any("psiN", 2, 2, a => C(Zeta.PsiN(a[0].Real, N(a[1])))); any("piN", 2, 2, a => C(Zeta.PiN(a[0].Real, N(a[1]))));
            any("primewave", 2, 2, a => C(Zeta.PrimeWave(a[0].Real, N(a[1])))); any("zerowave", 2, 2, a => C(Zeta.ZeroWave(a[0].Real, N(a[1]))));
            return f;
        }

        static double Count(Func<Complex, Complex> f, Complex[] a, bool pole)
        {
            double s0 = Math.Min(a[0].Real, a[1].Real), s1 = Math.Max(a[0].Real, a[1].Real), t0 = Math.Min(a[2].Real, a[3].Real), t1 = Math.Max(a[2].Real, a[3].Real);
            if (t1 - t0 > 3000 || s1 - s0 > 100 || Math.Abs(t0) > 10000 || Math.Abs(t1) > 10000) throw new ExprException(L.T("rettangolo troppo grande per il conto", "rectangle too large to count"));
            double w = Zeta.Winding(f, s0, s1, t0, t1, Token);
            if (pole && s0 < 1 && s1 > 1 && t0 < 0 && t1 > 0) w += 1;   // il polo in s = 1
            double r = Math.Round(w);
            return Math.Abs(w - r) < 1e-3 ? r : double.NaN;   // bordo su uno zero o conto non affidabile
        }

        public static Complex Pow(Complex b, Complex e)
        {
            if (e.Imaginary == 0)
            {
                double r = e.Real;
                if (r == 2) return b * b;
                if (r == 1) return b;
                if (r == 0) return Complex.One;
                if (r == -1) return 1 / b;
                if (b.Imaginary == 0 && (b.Real >= 0 || r == Math.Floor(r))) return new Complex(Math.Pow(b.Real, r), 0);
                if (r == Math.Floor(r) && Math.Abs(r) <= 64)
                {
                    int n = (int)Math.Abs(r);
                    Complex acc = 1, x = b;
                    while (n > 0) { if ((n & 1) == 1) acc *= x; x *= x; n >>= 1; }
                    return r < 0 ? 1 / acc : acc;
                }
            }
            if (b.Imaginary == 0 && b.Real > 0) return Complex.Exp(e * Math.Log(b.Real));
            if (b == Complex.Zero) return e.Real > 0 ? Complex.Zero : new Complex(double.NaN, 0);
            return Complex.Exp(e * Complex.Log(b));
        }

        // --- lettura ---

        class Parser
        {
            readonly string s;
            readonly ExprScope scope;
            int i, depth;
            public bool Constant = true;
            public Parser(string text, ExprScope sc) { s = Normalize(text); scope = sc.Clone(); }

            static string Normalize(string t)
            {
                return t.Replace('−', '-').Replace('·', '*').Replace('×', '*').Replace("**", "^").Replace("π", "pi").Replace("γ(", "g(").Replace("ζ", "zeta").Replace("ξ", "xi")
                        .Replace("σ", "sigma").Replace("λ", "lambda").Replace("θ", "theta").Replace("≤", "<=").Replace("≥", ">=").Replace("ρ", "rho");
            }

            Exception Err(string it, string en) { return new ExprException(L.T(it, en) + " — " + s.Substring(0, Math.Min(i, s.Length)) + "⟨?⟩" + (i < s.Length ? s.Substring(i) : "")); }

            public ExprFn Run()
            {
                var e = Compare();
                Ws();
                if (i < s.Length) throw Err("carattere inatteso", "unexpected character");
                return e;
            }

            void Ws() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
            bool Eat(char c) { Ws(); if (i < s.Length && s[i] == c) { i++; return true; } return false; }
            void Need(char c) { if (!Eat(c)) throw Err("manca «" + c + "»", "missing '" + c + "'"); }

            ExprFn Compare()
            {
                if (++depth > 200) throw Err("formula troppo annidata", "formula too deeply nested");
                var a = Add();
                Ws();
                string op = null;
                foreach (var o in new[] { "<=", ">=", "==", "!=", "<", ">" })
                    if (i + o.Length <= s.Length && string.CompareOrdinal(s, i, o, 0, o.Length) == 0) { op = o; break; }
                if (op != null)
                {
                    i += op.Length;
                    var l = a; var r = Add();
                    switch (op)
                    {
                        case "<=": a = e => l(e).Real <= r(e).Real ? 1 : 0; break;
                        case ">=": a = e => l(e).Real >= r(e).Real ? 1 : 0; break;
                        case "==": a = e => l(e) == r(e) ? 1 : 0; break;
                        case "!=": a = e => l(e) != r(e) ? 1 : 0; break;
                        case "<": a = e => l(e).Real < r(e).Real ? 1 : 0; break;
                        default: a = e => l(e).Real > r(e).Real ? 1 : 0; break;
                    }
                }
                depth--;
                return a;
            }

            ExprFn Add()
            {
                var a = Mul();
                for (; ; )
                {
                    if (Eat('+')) { var l = a; var r = Mul(); a = e => l(e) + r(e); }
                    else if (Eat('-')) { var l = a; var r = Mul(); a = e => l(e) - r(e); }
                    else return a;
                }
            }

            ExprFn Mul()
            {
                var a = Unary();
                for (; ; )
                {
                    if (Eat('*')) { var l = a; var r = Unary(); a = e => l(e) * r(e); }
                    else if (Eat('/'))
                    {
                        var l = a; var r = Unary();
                        a = e => { var x = l(e); var y = r(e); return x.Imaginary == 0 && y.Imaginary == 0 ? new Complex(x.Real / y.Real, 0) : x / y; };
                    }
                    else
                    {
                        // prodotto sottinteso: 2i, 3t, 2(x+1), 2sin(x)
                        Ws();
                        if (i < s.Length && i > 0 && (char.IsLetter(s[i]) || s[i] == '(') && implicitOk) { var l = a; var r = Power(); a = e => l(e) * r(e); }
                        else return a;
                    }
                }
            }

            bool implicitOk;   // l'ultimo elemento letto era un numero o una parentesi chiusa

            ExprFn Unary()
            {
                if (Eat('-'))
                {
                    if (++depth > 200) throw Err("formula troppo annidata", "formula too deeply nested");
                    var a = Unary(); depth--;
                    return e => -a(e);
                }
                if (Eat('+')) return Unary();
                return Power();
            }

            ExprFn Power()
            {
                var b = Atom();
                if (Eat('^'))
                {
                    var l = b; var r = Unary();   // associa a destra, 2^-3 va bene
                    implicitOk = false;
                    return e => Pow(l(e), r(e));
                }
                return b;
            }

            ExprFn Atom()
            {
                Ws();
                if (i >= s.Length) throw Err("formula incompleta", "incomplete formula");
                char c = s[i];
                if (c == '(')
                {
                    i++;
                    var e = Compare();
                    Need(')');
                    implicitOk = true;
                    return e;
                }
                if (c == '|')
                {
                    // |z| come valore assoluto
                    i++;
                    var e = Add();
                    Need('|');
                    implicitOk = true;
                    return env => new Complex(Complex.Abs(e(env)), 0);
                }
                if (char.IsDigit(c) || c == '.')
                {
                    int st = i;
                    while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                    if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
                    {
                        int j = i + 1;
                        if (j < s.Length && (s[j] == '+' || s[j] == '-')) j++;
                        if (j < s.Length && char.IsDigit(s[j])) { i = j; while (i < s.Length && char.IsDigit(s[i])) i++; }
                    }
                    double d;
                    if (!double.TryParse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) throw Err("numero non valido", "invalid number");
                    var v = new Complex(d, 0);
                    implicitOk = true;
                    return e => v;
                }
                if (char.IsLetter(c) || c == '_')
                {
                    int st = i;
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                    string name = s.Substring(st, i - st);
                    int slot;
                    int save = i;
                    bool call = Eat('(');
                    if (call)
                    {
                        if (name == "sum" || name == "prod") return Loop(name == "prod");
                        if (name == "if") return If();
                        Fun fn;
                        if (Funs.TryGetValue(name, out fn)) return Call(name, fn);
                        // variabile seguita da parentesi: prodotto sottinteso
                        if (scope.TryGet(name, out slot) || name == "pi" || name == "i" || name == "e") { i = save; call = false; }
                        else throw new ExprException(L.F("funzione sconosciuta: {0}", "unknown function: {0}", name));
                    }
                    implicitOk = save < s.Length && s[save] == '(';   // x(1+y) = x*(1+y)
                    if (scope.TryGet(name, out slot)) { Constant = false; int sl = slot; return e => e[sl]; }
                    if (name == "i" || name == "j") return e => Complex.ImaginaryOne;
                    if (name == "pi") return e => new Complex(Math.PI, 0);
                    if (name == "e") return e => new Complex(Math.E, 0);
                    if (name == "egamma") return e => new Complex(Zeta.EulerGamma, 0);
                    if (Funs.ContainsKey(name)) throw new ExprException(L.F("{0} è una funzione: serve la parentesi, es. {0}(x)", "{0} is a function: it needs parentheses, e.g. {0}(x)", name));
                    throw new ExprException(L.F("variabile sconosciuta: {0} (disponibili: {1})", "unknown variable: {0} (available: {1})", name, string.Join(", ", scope.Names)));
                }
                throw Err("carattere inatteso", "unexpected character");
            }

            ExprFn Call(string name, Fun fn)
            {
                var args = new List<ExprFn>();
                if (!Eat(')'))
                {
                    do args.Add(Compare()); while (Eat(','));
                    Need(')');
                }
                if (args.Count < fn.Min || args.Count > fn.Max)
                    throw new ExprException(L.F("{0}: {1} argomenti, ne servono {2}", "{0}: {1} arguments, needs {2}", name, args.Count, fn.Min == fn.Max ? fn.Min.ToString() : fn.Min + "-" + fn.Max));
                implicitOk = true;
                var a = args.ToArray();
                var call = fn.Call;
                if (a.Length == 1) { var a0 = a[0]; return e => call(new[] { a0(e) }); }
                return e =>
                {
                    var v = new Complex[a.Length];
                    for (int k = 0; k < v.Length; k++) v[k] = a[k](e);
                    return call(v);
                };
            }

            ExprFn If()
            {
                var c = Compare(); Need(',');
                var a = Compare(); Need(',');
                var b = Compare(); Need(')');
                implicitOk = true;
                return e => c(e).Real != 0 ? a(e) : b(e);
            }

            // sum(k, da, a, formula) e prod(...)
            ExprFn Loop(bool prod)
            {
                Ws();
                int st = i;
                while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                string name = s.Substring(st, i - st);
                if (name.Length == 0 || !char.IsLetter(name[0])) throw Err("serve il nome della variabile: sum(k, 1, N, formula)", "variable name needed: sum(k, 1, N, formula)");
                Need(',');
                var from = Compare(); Need(',');
                var to = Compare(); Need(',');
                int old, slot = scope.Push(name, out old);
                bool was = Constant;
                var body = Compare();
                Constant = was;   // la variabile locale non conta
                scope.Pop(name, old);
                Need(')');
                implicitOk = true;
                return e =>
                {
                    double a = Math.Round(from(e).Real), b = Math.Round(to(e).Real);
                    if (double.IsNaN(a) || double.IsNaN(b)) return new Complex(double.NaN, 0);
                    if (b - a > MaxSum) throw new ExprException(L.F("somma troppo lunga (massimo {0} termini)", "sum too long (at most {0} terms)", MaxSum));
                    Complex acc = prod ? 1 : 0;
                    for (double k = a; k <= b; k++)
                    {
                        if (((long)k & 63) == 0) Token.ThrowIfCancellationRequested();
                        e[slot] = k;
                        if (prod) acc *= body(e); else acc += body(e);
                    }
                    return acc;
                };
            }
        }
    }
}
