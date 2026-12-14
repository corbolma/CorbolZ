// Il motore numerico di CorbolZ: zeta di Riemann e funzioni sorelle, zeri sulla retta critica, primi, formule esplicite.
//
// Tutto in doppia precisione. I valori sono numerici, non dimostrazioni: servono a vedere e a smentire.
//   - zeta, zeta di Hurwitz: somma di Euler-Maclaurin (errore relativo ~1e-12 per |t| fino a qualche migliaio);
//   - zeri: cambi di segno di Z(t), poi il conto N(T) con l'argomento di zeta dice se ne manca qualcuno;
//   - Davenport-Heilbronn: ha un'equazione funzionale come zeta ma zeri FUORI dalla retta. È il banco di prova:
//     un ragionamento che varrebbe anche per lei non può dimostrare l'ipotesi di Riemann;
//   - H_lambda (de Bruijn-Newman): il flusso del calore che muove gli zeri; RH equivale a Lambda <= 0.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace CorbolZ
{
    static class Zeta
    {
        static readonly Complex I = Complex.ImaginaryOne;
        public const double Log2Pi = 1.8378770664093454836;
        public const double EulerGamma = 0.57721566490153286061;

        // B(2k)/(2k)! per k = 1..16
        static readonly double[] BernFact = MakeBernFact();
        static double[] MakeBernFact()
        {
            // B2k/(2k)! = (-1)^(k+1) 2 zeta(2k) / (2 pi)^(2k)
            var r = new double[17];
            for (int k = 1; k <= 16; k++)
            {
                double z = 0;
                for (int n = 60; n >= 1; n--) z += Math.Pow(n, -2.0 * k);
                // coda della serie (conta solo per k = 1, 2)
                double x = 60.5, p = 2.0 * k;
                z += Math.Pow(x, 1 - p) / (p - 1) - p * Math.Pow(x, -p - 1) / 24 + 7.0 / 5760 * p * (p + 1) * (p + 2) * Math.Pow(x, -p - 3);
                r[k] = (k % 2 == 1 ? 2 : -2) * z / Math.Pow(2 * Math.PI, 2 * k);
            }
            return r;
        }

        // log(n + a), n = 0..: una tabella per ogni a usato
        class LogTable
        {
            public readonly double A;
            volatile double[] t = new double[0];
            public LogTable(double a) { A = a; }
            public double[] Get(int n)
            {
                var cur = t;
                if (cur.Length >= n) return cur;
                lock (this)
                {
                    cur = t;
                    if (cur.Length >= n) return cur;
                    var nt = new double[Math.Max(n, cur.Length * 2 + 256)];
                    for (int i = 0; i < nt.Length; i++) nt[i] = i < cur.Length ? cur[i] : Math.Log(i + A);
                    t = nt;
                    return nt;
                }
            }
        }

        static readonly Dictionary<double, LogTable> logTables = new Dictionary<double, LogTable>();
        static readonly LogTable logN = new LogTable(1);
        static LogTable Logs(double a)
        {
            if (a == 1) return logN;
            lock (logTables)
            {
                LogTable t;
                if (logTables.TryGetValue(a, out t)) return t;
                t = new LogTable(a);
                if (logTables.Count < 256) logTables[a] = t;
                return t;
            }
        }

        // zeta di Hurwitz con Euler-Maclaurin; polo in s = 1
        static Complex HurwitzEM(Complex s, LogTable table)
        {
            double sg = s.Real, t = s.Imaginary, a = table.A;
            int n = (int)(Complex.Abs(s) / 2) + 14;
            if (n > 400000) return new Complex(double.NaN, double.NaN);
            var lg = table.Get(n + 1);
            double re = 0, im = 0;
            for (int k = n - 1; k >= 0; k--)
            {
                double m = Math.Exp(-sg * lg[k]), ph = t * lg[k];
                re += m * Math.Cos(ph);
                im -= m * Math.Sin(ph);
            }
            var sum = new Complex(re, im);
            double x = n + a, lx = lg[n];
            var xs = Complex.Exp(-s * lx);            // x^-s
            sum += xs * x / (s - 1) + xs * 0.5;
            var term = s * xs / x;                    // s x^(-s-1)
            double x2 = 1 / (x * x);
            for (int k = 1; k <= 16; k++)
            {
                var add = term * BernFact[k];
                sum += add;
                if (Math.Abs(add.Real) + Math.Abs(add.Imaginary) < 1e-17 * (Math.Abs(sum.Real) + Math.Abs(sum.Imaginary))) break;
                term = term * (s + (2 * k - 1)) * (s + 2 * k) * x2;
            }
            return sum;
        }

        public static Complex Hurwitz(Complex s, double a)
        {
            if (!(a > 0)) return new Complex(double.NaN, 0);
            // a grande: si riporta vicino a 1 sottraendo i primi termini (così la tabella dei logaritmi si riusa)
            return HurwitzEM(s, Logs(a));
        }

        // piccola memoria degli ultimi valori: x, y, z, w e colore di un punto chiedono spesso lo stesso zeta(s)
        [ThreadStatic] static Complex[] memoS, memoV;
        [ThreadStatic] static int memoAt;

        public static Complex Value(Complex s)
        {
            if (memoS == null)
            {
                memoS = new Complex[4]; memoV = new Complex[4];
                for (int i = 0; i < 4; i++) memoS[i] = new Complex(double.NaN, 0);
            }
            for (int i = 0; i < 4; i++) if (memoS[i].Real == s.Real && memoS[i].Imaginary == s.Imaginary) return memoV[i];
            var v = Compute(s);
            memoS[memoAt] = s; memoV[memoAt] = v; memoAt = (memoAt + 1) & 3;
            return v;
        }

        static Complex Compute(Complex s)
        {
            if (s.Real == 1 && s.Imaginary == 0) return new Complex(double.PositiveInfinity, 0);
            if (s.Real >= 0) return HurwitzEM(s, logN);
            // zeri banali: esatti
            if (s.Imaginary == 0 && s.Real == Math.Floor(s.Real) && ((long)s.Real) % 2 == 0) return Complex.Zero;
            // equazione funzionale: zeta(s) = 2^s pi^(s-1) sin(pi s/2) Gamma(1-s) zeta(1-s)
            var lg = s * Math.Log(2) + (s - 1) * Math.Log(Math.PI) + LogSin(s * (Math.PI / 2)) + LogGamma(1 - s);
            return Complex.Exp(lg) * HurwitzEM(1 - s, logN);
        }

        static Complex LogSin(Complex z)
        {
            if (z.Imaginary > 15) return -I * z + Complex.Log(new Complex(0, 0.5));
            if (z.Imaginary < -15) return I * z + Complex.Log(new Complex(0, -0.5));
            return Complex.Log(Complex.Sin(z));
        }

        // log Gamma, ramo continuo per Re z > 0
        public static Complex LogGamma(Complex z)
        {
            if (z.Real < 0.0)
                return Math.Log(Math.PI) - LogSin(z * Math.PI) - LogGamma(1 - z);
            var shift = Complex.Zero;
            while (Complex.Abs(z) < 12) { shift += Complex.Log(z); z += 1; }
            var zi = 1 / z;
            var z2 = zi * zi;
            var ser = zi * (1.0 / 12 + z2 * (-1.0 / 360 + z2 * (1.0 / 1260 + z2 * (-1.0 / 1680 + z2 * (1.0 / 1188 + z2 * (-691.0 / 360360 + z2 * (1.0 / 156)))))));
            return (z - 0.5) * Complex.Log(z) - z + 0.5 * Log2Pi + ser - shift;
        }

        public static Complex Gamma(Complex z) { return Complex.Exp(LogGamma(z)); }

        // funzione theta di Riemann-Siegel
        public static double Theta(double t)
        {
            if (t < 0) return -Theta(-t);
            return LogGamma(new Complex(0.25, t / 2)).Imaginary - t / 2 * Math.Log(Math.PI);
        }

        // Z di Hardy: reale, |Z(t)| = |zeta(1/2 + it)|; i suoi zeri sono gli zeri sulla retta
        public static double Z(double t)
        {
            var v = Value(new Complex(0.5, t));
            double th = Theta(t);
            return v.Real * Math.Cos(th) - v.Imaginary * Math.Sin(th);
        }

        // xi(s) = 1/2 s (s-1) pi^(-s/2) Gamma(s/2) zeta(s): intera, xi(s) = xi(1-s), reale sulla retta critica
        public static Complex Xi(Complex s) { return XiScaled(s, false); }

        // scaled: moltiplicata per e^(pi |t|/4) (1+|t|/2)^(-7/4), altrimenti per t grande è troppo piccola da disegnare
        public static Complex XiScaled(Complex s, bool scaled)
        {
            if (s.Real < 0.5) s = 1 - s;     // simmetrica: si resta dove i conti sono più precisi
            Complex pre;
            if (Complex.Abs(s - 1) < 1e-9) pre = new Complex(0.5, 0);   // (s-1) zeta(s) -> 1
            else pre = 0.5 * s * (s - 1) * Value(s);
            var lg = LogGamma(s / 2) - s / 2 * Math.Log(Math.PI);
            if (scaled)
            {
                double t = Math.Abs(s.Imaginary);
                lg += Math.PI * t / 4 - 1.75 * Math.Log(1 + t / 2);
            }
            return pre * Complex.Exp(lg);
        }

        public static Complex Eta(Complex s)
        {
            if (Complex.Abs(s - 1) < 1e-9) return Math.Log(2);
            return (1 - Complex.Exp((1 - s) * Math.Log(2))) * Value(s);
        }

        // derivata numerica (differenze centrali di ordine 4)
        public static Complex Derivative(Func<Complex, Complex> f, Complex s)
        {
            const double h = 1e-3;
            return (8 * (f(s + h) - f(s - h)) - (f(s + 2 * h) - f(s - 2 * h))) / (12 * h);
        }

        // Davenport-Heilbronn: f(s) = 5^-s [ z(s,1/5) + k z(s,2/5) - k z(s,3/5) - z(s,4/5) ]
        // Soddisfa f(s) = 5^(1/2-s) 2 (2 pi)^(s-1) Gamma(1-s) cos(pi s/2) f(1-s), ma non ha prodotto di Eulero.
        public static readonly double DhKappa = (Math.Sqrt(10 - 2 * Math.Sqrt(5)) - 2) / (Math.Sqrt(5) - 1);
        static readonly LogTable L15 = new LogTable(0.2), L25 = new LogTable(0.4), L35 = new LogTable(0.6), L45 = new LogTable(0.8);
        static readonly LogTable L14 = new LogTable(0.25), L34 = new LogTable(0.75), L13 = new LogTable(1.0 / 3), L23 = new LogTable(2.0 / 3);

        public static Complex DavenportHeilbronn(Complex s)
        {
            if (Complex.Abs(s - 1) < 1e-7) s = new Complex(1 + 1e-7, 0);   // i poli si cancellano
            if (s.Real < -0.5)
            {
                var r = 1 - s;
                var lg = (0.5 - s) * Math.Log(5) + Math.Log(2) + (s - 1) * Log2Pi + LogGamma(1 - s) + LogSin(s * (Math.PI / 2) + Math.PI / 2);
                return Complex.Exp(lg) * DavenportHeilbronn(r);
            }
            var sum = HurwitzEM(s, L15) - HurwitzEM(s, L45) + DhKappa * (HurwitzEM(s, L25) - HurwitzEM(s, L35));
            return Complex.Exp(-s * Math.Log(5)) * sum;
        }

        // L di Dirichlet modulo 4 (beta) e modulo 3: anche per loro si congettura l'ipotesi di Riemann (generalizzata)
        public static Complex L4(Complex s)
        {
            if (Complex.Abs(s - 1) < 1e-7) s = new Complex(1 + 1e-7, 0);
            return Complex.Exp(-s * Math.Log(4)) * (HurwitzEM(s, L14) - HurwitzEM(s, L34));
        }
        public static Complex L3(Complex s)
        {
            if (Complex.Abs(s - 1) < 1e-7) s = new Complex(1 + 1e-7, 0);
            return Complex.Exp(-s * Math.Log(3)) * (HurwitzEM(s, L13) - HurwitzEM(s, L23));
        }

        // --- argomento e conto degli zeri ---

        // S(T) = arg zeta(1/2 + iT) / pi, seguendo l'argomento con continuità da 2 + iT
        public static double S(double T)
        {
            double arg = Complex.Log(Value(new Complex(2, T))).Imaginary;
            var prev = Value(new Complex(2, T));
            double sg = 2, step = 0.05;
            while (sg > 0.5)
            {
                double ns = Math.Max(0.5, sg - step);
                var v = Value(new Complex(ns, T));
                double d = (v / prev).Phase;
                if (Math.Abs(d) > 0.5 && step > 1e-4) { step /= 2; continue; }
                arg += d; prev = v; sg = ns;
                if (Math.Abs(d) < 0.15) step = Math.Min(0.05, step * 1.5);
            }
            return arg / Math.PI;
        }

        // Numero di zeri con 0 < t <= T (ovunque nella striscia, non solo sulla retta)
        public static double CountByArgument(double T) { return Theta(T) / Math.PI + 1 + S(T); }

        // Zeri meno poli di f nel rettangolo, con il principio dell'argomento. NaN se il bordo passa su uno zero.
        public static double Winding(Func<Complex, Complex> f, double s0, double s1, double t0, double t1, CancellationToken cancel)
        {
            var corners = new[] { new Complex(s0, t0), new Complex(s1, t0), new Complex(s1, t1), new Complex(s0, t1), new Complex(s0, t0) };
            double total = 0;
            for (int e = 0; e < 4; e++)
            {
                Complex a = corners[e], b = corners[e + 1];
                int n = Math.Max(4, (int)Math.Ceiling(Complex.Abs(b - a) / 0.1));
                if (n > 400000) return double.NaN;
                var vals = new Complex[n + 1];
                Parallel.For(0, n + 1, new ParallelOptions { CancellationToken = cancel }, i => { vals[i] = f(a + (b - a) * ((double)i / n)); });
                var parts = new double[n];
                Parallel.For(0, n, new ParallelOptions { CancellationToken = cancel }, i =>
                {
                    parts[i] = ArgChange(f, a + (b - a) * ((double)i / n), a + (b - a) * ((double)(i + 1) / n), vals[i], vals[i + 1], 0);
                });
                total += parts.Sum();
            }
            return total / (2 * Math.PI);
        }

        static double ArgChange(Func<Complex, Complex> f, Complex a, Complex b, Complex fa, Complex fb, int depth)
        {
            if (fa == Complex.Zero || fb == Complex.Zero) return double.NaN;
            var m = (a + b) / 2;
            var fm = f(m);
            double d1 = (fm / fa).Phase, d2 = (fb / fm).Phase, d = (fb / fa).Phase;
            if (Math.Abs(d1) < 0.6 && Math.Abs(d2) < 0.6 && Math.Abs(d1 + d2 - d) < 1e-6) return d1 + d2;
            if (depth > 40) return double.NaN;
            return ArgChange(f, a, m, fa, fm, depth + 1) + ArgChange(f, m, b, fm, fb, depth + 1);
        }

        // Zero di f vicino a s, con Newton; NaN se non converge
        public static Complex FindZero(Func<Complex, Complex> f, Complex s)
        {
            for (int i = 0; i < 60; i++)
            {
                var v = f(s);
                var d = Derivative(f, s);
                if (d == Complex.Zero) break;
                var step = v / d;
                if (Complex.Abs(step) > 0.5) step = step / Complex.Abs(step) * 0.5;
                s -= step;
                if (Complex.Abs(step) < 1e-11) return s;
            }
            return Complex.Abs(f(s)) < 1e-7 ? s : new Complex(double.NaN, double.NaN);
        }

        // --- integrali logaritmici ---

        // Ei(x) reale, x > 0
        public static double Ei(double x)
        {
            if (x <= 0) return double.NaN;
            if (x < 40)
            {
                double sum = 0, term = 1;
                for (int k = 1; k < 300; k++) { term *= x / k; double a = term / k; sum += a; if (a < 1e-17 * sum) break; }
                return EulerGamma + Math.Log(x) + sum;
            }
            double s = 1, t = 1;
            for (int k = 1; k < 200; k++) { double nt = t * k / x; if (nt > t) break; t = nt; s += t; if (t < 1e-17) break; }
            return Math.Exp(x) / x * s;
        }

        public static double Li(double x) { return x <= 0 || x == 1 ? double.NaN : x > 1 ? Ei(Math.Log(x)) : double.NaN; }

        // Ei(z) con parte immaginaria grande (|Im z| > ~8): frazione continua di E1(-z)
        public static Complex EiComplex(Complex z)
        {
            var w = -z;
            // E1(w) = e^-w / (w + 1/(1 + 1/(w + 2/(1 + 2/(w + ...))))) nella forma di Lentz
            Complex b = w + 1, c = new Complex(1e300, 0), d = 1 / b, h = d;
            for (int i = 1; i < 500; i++)
            {
                double an = -(double)i * i;
                b += 2;
                d = 1 / (an * d + b);
                c = b + an / c;
                var del = c * d;
                h *= del;
                if (Complex.Abs(del - 1) < 1e-14) break;
            }
            var e1 = h * Complex.Exp(-w);
            return -e1 + (z.Imaginary > 0 ? new Complex(0, Math.PI) : z.Imaginary < 0 ? new Complex(0, -Math.PI) : Complex.Zero);
        }

        // R di Riemann (serie di Gram)
        static double[] zetaInt;
        public static double R(double x)
        {
            if (x <= 0) return double.NaN;
            if (zetaInt == null)
            {
                var z = new double[400];
                for (int k = 2; k < z.Length; k++) z[k] = k > 60 ? 1 : HurwitzEM(new Complex(k, 0), logN).Real;
                zetaInt = z;
            }
            double l = Math.Log(x), term = 1, sum = 1;
            for (int k = 1; k < 398; k++)
            {
                term *= l / k;
                double a = term / (k * zetaInt[k + 1]);
                sum += a;
                if (Math.Abs(a) < 1e-16 * Math.Abs(sum) && k > Math.Abs(l)) break;
            }
            return sum;
        }

        // --- formule esplicite con i primi N zeri ---

        // psi(x) di Chebyshev ricostruita dagli zeri
        public static double PsiN(double x, int n)
        {
            if (x <= 1) return 0;
            double l = Math.Log(x), sq = Math.Sqrt(x), sum = 0;
            var g = Zeros.Get(n);
            for (int k = Math.Min(n, g.Length) - 1; k >= 0; k--)
            {
                double ph = g[k] * l;
                // 2 Re x^(1/2+ig) / (1/2+ig)
                sum += 2 * sq * (0.5 * Math.Cos(ph) + g[k] * Math.Sin(ph)) / (0.25 + g[k] * g[k]);
            }
            return x - sum - Log2Pi - 0.5 * Math.Log(1 - 1 / (x * x));
        }

        // J(y) = somma di pi(y^(1/k))/k, ricostruita dagli zeri
        static double JN(double y, int n)
        {
            if (y < 2) return 0;
            double l = Math.Log(y), sum = Li(y) - Math.Log(2);
            var g = Zeros.Get(n);
            for (int k = Math.Min(n, g.Length) - 1; k >= 0; k--) sum -= 2 * EiComplex(new Complex(0.5 * l, g[k] * l)).Real;
            // integrale da y a infinito di dt / (t (t^2-1) log t): piccolo, con Simpson in u = log t
            double tail = 0;
            const int m = 200;
            double a = l, b = l + 12, hh = (b - a) / m;
            for (int i = 0; i <= m; i++)
            {
                double u = a + i * hh, f = 1 / ((Math.Exp(2 * u) - 1) * u);
                tail += f * (i == 0 || i == m ? 1 : i % 2 == 1 ? 4 : 2);
            }
            return sum + tail * hh / 3;
        }

        public static double PiN(double x, int n)
        {
            if (x < 2) return 0;
            double s = 0;
            for (int m = 1; m < 64; m++)
            {
                double y = Math.Pow(x, 1.0 / m);
                if (y < 2) break;
                int mu = Primes.Mobius(m);
                if (mu != 0) s += mu * JN(y, n) / m;
            }
            return s;
        }

        // «Musica dei primi»: -somma di cos(g log x) sui primi N zeri (Fejér per togliere le code): picchi sulle potenze dei primi
        public static double PrimeWave(double x, int n)
        {
            if (x <= 0) return double.NaN;
            double l = Math.Log(x), sum = 0;
            var g = Zeros.Get(n);
            int m = Math.Min(n, g.Length);
            for (int k = 0; k < m; k++) sum -= (1 - (double)k / m) * Math.Cos(g[k] * l);
            return sum;
        }

        // Il viaggio inverso: dalle potenze dei primi <= P agli zeri. -somma Lambda(n)/sqrt(n) cos(t log n): picchi sui gamma
        public static double ZeroWave(double t, int p)
        {
            double sum = 0, lp = Math.Log(Math.Max(3, p));
            p = Math.Min(p, Primes.Max);
            for (int n = 2; n <= p; n++)
            {
                double lam = Primes.Lambda(n);
                if (lam == 0) continue;
                double ln = Math.Log(n);
                sum -= lam / Math.Sqrt(n) * Math.Cos(t * ln) * (1 - ln / lp);
            }
            return sum;
        }

        // Coefficienti di Li: RH <=> tutti >= 0. Dagli zeri calcolati più la coda stimata (che suppone gli zeri sulla retta).
        public static double LiCoefficient(int n)
        {
            var g = Zeros.Get(2000);
            double sum = 0;
            for (int k = g.Length - 1; k >= 0; k--)
            {
                // 1 - 1/rho ha modulo 1 sulla retta: 1 - (1-1/rho)^n = 1 - e^(i n a)
                double a = 2 * Math.Atan2(0.5, g[k]);
                sum += 2 * (1 - Math.Cos(n * a));
            }
            double T = Zeros.VerifiedT;
            if (T <= 0) T = g[g.Length - 1];
            sum += (double)n * n / (2 * Math.PI * T) * (Math.Log(T / (2 * Math.PI)) + 1);
            return sum;
        }

        // Correlazione di coppie degli zeri (primi N), da confrontare con 1 - (sin(pi r)/(pi r))^2 di Montgomery / GUE
        static double[] unfolded;
        static readonly Dictionary<string, double> pairMemo = new Dictionary<string, double>();
        public static double PairCorrelation(double r, double width, int n)
        {
            string key = Math.Round(r, 9) + "|" + Math.Round(width, 9) + "|" + n;
            double memo;
            lock (pairMemo) if (pairMemo.TryGetValue(key, out memo)) return memo;
            var g = Zeros.Get(n);
            var u = unfolded;
            if (u == null || u.Length < g.Length) unfolded = u = g.Select(x => Theta(x) / Math.PI).ToArray();
            int m = Math.Min(n, u.Length), count = 0;
            double lo = r - width / 2, hi = r + width / 2;
            for (int i = 0; i < m; i++)
                for (int j = i + 1; j < m; j++)
                {
                    double d = u[j] - u[i];
                    if (d > hi) break;
                    if (d >= lo) count++;
                }
            memo = count / (m * width);
            lock (pairMemo) { if (pairMemo.Count > 50000) pairMemo.Clear(); pairMemo[key] = memo; }
            return memo;
        }
    }

    // Zeri non banali: parti immaginarie positive, in ordine. Si calcolano a blocchi e si verificano con il conto N(T).
    static class Zeros
    {
        public const int Limit = 10000;
        static readonly object sync = new object();
        static volatile double[] list = new double[0];
        static double doneT = 10;          // fin dove si è cercato
        public static double VerifiedT;    // fin dove N(T) torna con gli zeri trovati sulla retta
        public static int VerifiedCount;

        public static int Count { get { return list.Length; } }

        // Almeno n zeri (al massimo Limit). La prima volta può impiegare un attimo.
        public static double[] Get(int n)
        {
            n = Math.Max(0, Math.Min(Limit, n));
            var l = list;
            if (l.Length >= n) return l;
            lock (sync)
            {
                while (list.Length < n) Extend(n);
                return list;
            }
        }

        // Zero numero n (da 1)
        public static double Gamma(int n)
        {
            if (n < 1 || n > Limit) return double.NaN;
            return Get(n)[n - 1];
        }

        // Zeri con 0 < gamma <= T tra quelli nella tabella (estesa se serve)
        public static int CountUpTo(double T)
        {
            if (T < 14) return 0;
            while (list.Length < Limit && doneT < T) Get(Math.Min(Limit, list.Length + 200));
            var l = list;
            int i = Array.BinarySearch(l, T);
            return i >= 0 ? i + 1 : ~i;
        }

        static void Extend(int want)
        {
            double t0 = doneT;
            // circa 250 zeri per blocco
            double gap = 2 * Math.PI / Math.Log(Math.Max(20, t0) / (2 * Math.PI));
            double t1 = t0 + Math.Max(60, 250 * gap);
            List<double> found = null;
            bool ok = false;
            for (int fine = 1; fine <= 16 && !ok; fine *= 4)
            {
                found = Scan(t0, t1, Math.Min(0.4, gap / 10) / fine);
                // il bordo del blocco non deve cadere su uno zero
                while (found.Count > 0 && t1 - found[found.Count - 1] < 1e-3) { t1 += 0.01; found = Scan(t0, t1, gap / 10 / fine); }
                double expected = Zeta.CountByArgument(t1);
                ok = Math.Abs(expected - (list.Length + found.Count)) < 0.1;
            }
            list = list.Concat(found).ToArray();
            doneT = t1;
            if (ok && (VerifiedT == 0 || VerifiedCount + found.Count == list.Length)) { VerifiedT = t1; VerifiedCount = list.Length; }
        }

        static List<double> Scan(double a, double b, double step)
        {
            int n = (int)Math.Ceiling((b - a) / step);
            var z = new double[n + 1];
            double h = (b - a) / n;
            Parallel.For(0, n + 1, i => { z[i] = Zeta.Z(a + i * h); });
            var idx = new List<int>();
            for (int i = 0; i < n; i++) if (z[i] * z[i + 1] < 0) idx.Add(i);
            var r = new double[idx.Count];
            Parallel.For(0, idx.Count, k => { int i = idx[k]; r[k] = Refine(a + i * h, a + (i + 1) * h, z[i], z[i + 1]); });
            return r.ToList();
        }

        static double Refine(double a, double b, double fa, double fb)
        {
            // Illinois: falsa posizione che non si blocca
            int side = 0;
            double c = a;
            for (int i = 0; i < 80 && b - a > 1e-11 * b; i++)
            {
                c = (fa * b - fb * a) / (fa - fb);
                if (!(c > a && c < b)) c = (a + b) / 2;
                double fc = Zeta.Z(c);
                if (fc == 0) return c;
                if (fc * fb > 0) { if (Math.Abs(b - c) < 1e-12 * b) return c; b = c; fb = fc; if (side == -1) fa /= 2; side = -1; }
                else { if (Math.Abs(c - a) < 1e-12 * b) return c; a = c; fa = fc; if (side == 1) fb /= 2; side = 1; }
            }
            return c;
        }
    }

    // Primi e funzioni aritmetiche fino a un milione (tabelle create alla prima richiesta)
    static class Primes
    {
        public const int Max = 1000000;
        static int[] primes, piTab, mertens;
        static double[] psiTab, thetaTab;
        static sbyte[] mu;
        static float[] dummy;
        static int[] lp;      // minimo divisore primo
        static readonly object sync = new object();

        static void Init()
        {
            if (dummy != null) return;
            lock (sync)
            {
                if (dummy != null) return;
                lp = new int[Max + 1]; mu = new sbyte[Max + 1];
                piTab = new int[Max + 1]; mertens = new int[Max + 1];
                psiTab = new double[Max + 1]; thetaTab = new double[Max + 1];
                var pr = new List<int>(80000);
                mu[1] = 1;
                for (int i = 2; i <= Max; i++)
                {
                    if (lp[i] == 0) { lp[i] = i; pr.Add(i); mu[i] = -1; }
                    for (int j = 0; j < pr.Count; j++)
                    {
                        int p = pr[j]; long v = (long)p * i;
                        if (p > lp[i] || v > Max) break;
                        lp[v] = p;
                        mu[v] = (sbyte)(p == lp[i] ? 0 : -mu[i]);
                    }
                }
                primes = pr.ToArray();
                mertens[1] = 1;
                for (int i = 2; i <= Max; i++)
                {
                    piTab[i] = piTab[i - 1] + (lp[i] == i ? 1 : 0);
                    mertens[i] = mertens[i - 1] + mu[i];
                    psiTab[i] = psiTab[i - 1] + LambdaRaw(i);
                    thetaTab[i] = thetaTab[i - 1] + (lp[i] == i ? Math.Log(i) : 0);
                }
                dummy = new float[0];
            }
        }

        static double LambdaRaw(int n)
        {
            if (n < 2) return 0;
            int p = lp[n];
            while (n % p == 0) n /= p;
            return n == 1 ? Math.Log(p) : 0;
        }

        static int Clamp(double x) { return x < 0 ? 0 : x > Max ? -1 : (int)Math.Floor(x); }

        public static double Nth(int n) { Init(); return n >= 1 && n <= primes.Length ? primes[n - 1] : double.NaN; }
        public static bool IsPrime(double x) { Init(); int n = Clamp(x); return n >= 2 && n == x && lp[n] == n; }
        public static double Pi(double x) { Init(); int n = Clamp(x); return n < 0 ? double.NaN : piTab[n]; }
        public static double Psi(double x) { Init(); int n = Clamp(x); return n < 0 ? double.NaN : psiTab[n]; }
        public static double ThetaCheb(double x) { Init(); int n = Clamp(x); return n < 0 ? double.NaN : thetaTab[n]; }
        public static double Lambda(double x) { Init(); int n = Clamp(x); return n < 1 || n != x ? 0 : LambdaRaw(n); }
        public static int Mobius(double x) { Init(); int n = Clamp(x); return n < 1 || n != x ? 0 : mu[n]; }
        public static double Mertens(double x) { Init(); int n = Clamp(x); return n < 0 ? double.NaN : mertens[n]; }

        // somma dei divisori
        public static double Sigma(double x)
        {
            Init();
            int n = Clamp(x);
            if (n < 1) return double.NaN;
            double s = 1;
            while (n > 1)
            {
                int p = lp[n]; double t = 1, pw = 1;
                while (n % p == 0) { n /= p; pw *= p; t += pw; }
                s *= t;
            }
            return s;
        }

        public static double Harmonic(double x)
        {
            int n = (int)x;
            if (n < 1) return 0;
            if (n > 200) { double q = 1.0 / n; return Math.Log(n) + Zeta.EulerGamma + q / 2 - q * q / 12 + q * q * q * q / 120; }
            double s = 0;
            for (int k = n; k >= 1; k--) s += 1.0 / k;
            return s;
        }
    }

    // H_lambda(z) = integrale da 0 a infinito di e^(lambda u^2) Phi(u) cos(z u) du  (de Bruijn - Newman)
    // H_0(z) = xi(1/2 + i z/2) / 8: gli zeri di H_0 sono z = 2 gamma. RH <=> H_0 ha solo zeri reali.
    // Si sposta il cammino di integrazione verso Im u = pi/8, dove l'integrale non si cancella: il risultato è
    // moltiplicato per e^(pi |x| / 8) (1 + |x|/4)^(-7/4), così si vede anche per x grande.
    static class Flow
    {
        static readonly double[] Deltas = { Math.PI / 8, 0.2, 0.1, 0.05, 0.025, 0.0125, 0.006 };
        class Path { public double Delta, Theta, H; public Complex[] Phi; public double[] U; }
        static readonly Path[] paths = new Path[Deltas.Length];
        static readonly Dictionary<long, Complex[]> weights = new Dictionary<long, Complex[]>();

        static Path GetPath(int k)
        {
            lock (paths)
            {
                if (paths[k] != null) return paths[k];
                double d = Deltas[k], th = Math.PI / 8 - d, h = 2 * Math.PI * Math.Min(d, 0.3) / 44;
                double sin4 = Math.Sin(4 * d);
                double umax = 0.25 * Math.Log(60 / (Math.PI * sin4)) + 0.12;
                int n = (int)Math.Ceiling(umax / h) + 1;
                var p = new Path { Delta = d, Theta = th, H = h, Phi = new Complex[n], U = new double[n] };
                for (int j = 0; j < n; j++)
                {
                    var u = new Complex(j * h, th);
                    var e4 = Complex.Exp(4 * u);
                    var e5 = Complex.Exp(5 * u);
                    var e9 = e4 * e5;
                    var sum = Complex.Zero;
                    for (int m = 1; m < 400; m++)
                    {
                        double m2 = (double)m * m;
                        double decay = Math.PI * m2 * e4.Real;
                        if (decay > 60 && m > 1) break;
                        sum += (2 * Math.PI * Math.PI * m2 * m2 * e9 - 3 * Math.PI * m2 * e5) * Complex.Exp(-Math.PI * m2 * e4);
                    }
                    p.Phi[j] = sum; p.U[j] = j * h;
                }
                return paths[k] = p;
            }
        }

        static Complex[] Weights(int k, double lambda)
        {
            long key = BitConverter.DoubleToInt64Bits(lambda) * 31 + k;
            lock (weights)
            {
                Complex[] w;
                if (weights.TryGetValue(key, out w)) return w;
                var p = GetPath(k);
                w = new Complex[p.Phi.Length];
                for (int j = 0; j < w.Length; j++)
                {
                    var u = new Complex(p.U[j], p.Theta);
                    w[j] = p.Phi[j] * Complex.Exp(lambda * u * u);
                }
                if (weights.Count > 600) weights.Clear();
                weights[key] = w;
                return w;
            }
        }

        public static Complex H(double lambda, Complex z)
        {
            if (Math.Abs(lambda) > 5 || Math.Abs(z.Real) > 1200 || Math.Abs(z.Imaginary) > 20) return new Complex(double.NaN, double.NaN);
            bool conj = false;
            if (z.Real < 0) { z = -z; }                        // H è pari
            if (z.Imaginary < 0) { z = Complex.Conjugate(z); conj = true; }
            double x = z.Real;
            int k = 0;
            while (k + 1 < Deltas.Length && x * Deltas[k] > 7) k++;
            var p = GetPath(k);
            var w = Weights(k, lambda);
            // somma dei trapezi su tutta la retta, usando Phi(-u + i th) = conj Phi(u + i th)
            var iz = Complex.ImaginaryOne * z;
            Complex fwd = Complex.Exp(iz * p.H), bwd = 1 / fwd, a = 1, b = 1;
            var sum = 0.5 * (w[0] + Complex.Conjugate(w[0]));
            for (int j = 1; j < w.Length; j++)
            {
                a *= fwd; b *= bwd;
                sum += w[j] * a + Complex.Conjugate(w[j]) * b;
            }
            // e^(i z i th) = e^(-z th); con il fattore e^(pi x / 8)
            var res = 0.5 * p.H * sum * Complex.Exp(-z * p.Theta + Math.PI * x / 8) * Math.Pow(1 + x / 4, -1.75);
            return conj ? Complex.Conjugate(res) : res;
        }
    }
}
