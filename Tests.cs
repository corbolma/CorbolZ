// Prove del motore numerico, dalla riga di comando: CorbolZ-cli.exe /test
// I valori di riferimento sono quelli noti in letteratura.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Corbol;

namespace CorbolZ
{
    static class Tests
    {
        static int ok, bad;

        static void Near(string what, Complex got, Complex want, double tol)
        {
            double err = Complex.Abs(got - want);
            bool pass = err <= tol;
            if (pass) ok++; else bad++;
            if (!pass) Console.WriteLine("ERRORE " + what + ": " + Expr.Format(got) + "  atteso " + Expr.Format(want) + "  (errore " + err.ToString("G3", CultureInfo.InvariantCulture) + ")");
        }

        static void E(string expr, double want, double tol) { try { Near(expr, Expr.Constant(expr), want, tol); } catch (Exception ex) { bad++; Console.WriteLine("ERRORE " + expr + ": " + ex.Message); } }
        static void E(string expr, Complex want, double tol) { try { Near(expr, Expr.Constant(expr), want, tol); } catch (Exception ex) { bad++; Console.WriteLine("ERRORE " + expr + ": " + ex.Message); } }

        static void Is(string what, bool good)
        {
            if (good) ok++; else { bad++; Console.WriteLine("ERRORE " + what); }
        }

        static void Fails(string expr)
        {
            try { Expr.Constant(expr); bad++; Console.WriteLine("ERRORE: doveva fallire: " + expr); }
            catch (ExprException) { ok++; }
        }

        public static int Run()
        {
            // formule
            E("2+3*4", 14, 0); E("2^3^2", 512, 0); E("-2^2", -4, 0); E("2i*3i", -6, 1e-15); E("(1+i)(1-i)", 2, 1e-15);
            E("abs(3+4i)", 5, 1e-15); E("sum(k,1,100,k)", 5050, 0); E("prod(k,1,5,k)", 120, 0); E("if(2>1,7,8)", 7, 0);
            E("sum(a,1,3,sum(b,1,a,b))", 10, 0); E("2pi", 2 * Math.PI, 1e-15); E("|3+4i|", 5, 1e-15); E("2(3+4)", 14, 0); E("2^-1", 0.5, 0); E("1e3", 1000, 0);
            E("3exp(0)", 3, 0); E("mod(-1,5)", 4, 0); E("pi(2)", 2 * Math.PI, 1e-12);
            Fails("2+"); Fails("foo(2)"); Fails("x"); Fails("zeta"); Fails("sin(1,2)"); Fails("(1"); Fails("1 2 $"); Fails("sum(k,1,1e9,k)");

            // zeta
            E("zeta(2)", Math.PI * Math.PI / 6, 1e-14); E("zeta(0)", -0.5, 1e-13); E("zeta(-1)", -1.0 / 12, 1e-13); E("zeta(-2)", 0, 0); E("zeta(-3)", 1.0 / 120, 1e-13);
            E("zeta(0.5)", -1.4603545088095868, 1e-13); E("zeta(3)", 1.2020569031595942, 1e-14);
            E("zeta(0.5+14.134725141734693790i)", 0, 1e-12); E("zeta(0.5+10i)", new Complex(1.5448952202967554, -0.11533646527127508), 1e-12);
            E("zeta(0.5+100i)", new Complex(2.6926198856813239, -0.0203860296025982), 1e-11);
            E("zeta(-1.5+20i)-2^(-1.5+20i)*pi^(-2.5+20i)*sin(pi*(-1.5+20i)/2)*gamma(2.5-20i)*zeta(2.5-20i)", 0, 1e-10);
            E("zeta(0.0+30i)-conj(zeta(0.0-30i))", 0, 1e-12);
            E("zeta(-0.0001+30i)-zeta(0.0001+30i)", 0, 1e-2);
            E("eta(1)", Math.Log(2), 1e-9); E("eta(2)", Math.PI * Math.PI / 12, 1e-13);
            E("gamma(0.5)", Math.Sqrt(Math.PI), 1e-13); E("gamma(5)", 24, 1e-11); E("gamma(-1.5)", 2.3632718012073547, 1e-12);
            E("xi(0.5)", 0.49712077818831410, 1e-12); E("xi(0)", 0.5, 1e-12); E("xi(1)", 0.5, 1e-8); E("xi(0.3+5i)-xi(0.7-5i)", 0, 1e-13);
            E("im(xi(0.5+7i))", 0, 1e-13);
            E("L4(1)", Math.PI / 4, 1e-6); E("L3(1)", Math.PI / (3 * Math.Sqrt(3)), 1e-6); E("L4(2)", 0.91596559417721902, 1e-13);
            E("L4(0.5+6.0209489046975966i)", 0, 1e-10);
            E("theta(18)", 0.08091074, 1e-2); E("Z(14.134725141734693790)", 0, 1e-11); E("abs(zeta(0.5+30i))-abs(Z(30))", 0, 1e-13);

            // zeri
            var sw = Stopwatch.StartNew();
            E("g(1)", 14.134725141734693790, 1e-10); E("g(2)", 21.022039638771554993, 1e-10); E("g(3)", 25.010857580145688763, 1e-10);
            E("g(100)", 236.52422966581620580, 1e-9); E("g(1000)", 1419.4224809459956865, 1e-8); E("g(2000)", 2515.2864832, 1e-6);
            Console.WriteLine("2000 zeri in " + sw.ElapsedMilliseconds + " ms; verificati " + Zeros.VerifiedCount + " fino a T = " + Zeros.VerifiedT.ToString("0.0", CultureInfo.InvariantCulture));
            if (Zeros.VerifiedCount != Zeros.Count) { bad++; Console.WriteLine("ERRORE: conto N(T) non torna"); } else ok++;
            E("Narg(100)", 29, 1e-9); E("N(100)", 29, 0); E("N(1000)", 649, 0);
            E("count(0,1,0.5,100)", 29, 0); E("count(0.4,0.6,0.5,50)", 10, 0); E("count(0.6,2,-3,3)", 0, 0); E("count(0.51,1.5,1,200)", 0, 0);

            // Davenport-Heilbronn: equazione funzionale e zeri fuori dalla retta
            E("dh(0.3+7i)-5^(0.5-(0.3+7i))*2*(2pi)^(0.3+7i-1)*gamma(1-(0.3+7i))*cos(pi*(0.3+7i)/2)*dh(1-(0.3+7i))", 0, 1e-11);
            E("dh(-1+7i)-5^(0.5-(-1+7i))*2*(2pi)^(-1+7i-1)*gamma(1-(-1+7i))*cos(pi*(-1+7i)/2)*dh(1-(-1+7i))", 0, 1e-10);
            E("rootdh(0.8+85.7i)", new Complex(0.808517182, 85.699348485), 1e-7);
            E("countdh(0.6,1,85,86)", 1, 0); E("countdh(0,0.4,85,86)", 1, 0);

            // primi
            E("pix(100)", 25, 0); E("pix(1000000)", 78498, 0); E("p(10000)", 104729, 0); E("psi(10)", Math.Log(2520), 1e-12); E("M(100)", 1, 0); E("M(1000000)", 212, 0);
            E("sigma(5040)", 19344, 0); E("Lambda(8)", Math.Log(2), 1e-15); E("mu(30)", -1, 0); E("mu(12)", 0, 0);
            E("li(1000)", 177.6096580, 1e-6); E("R(1000000)", 78527.399429, 1e-4);
            E("psiN(100.5,2000)-psi(100)", 0, 0.15); E("piN(100.5,2000)-25", 0, 0.05); E("piN(1000.5,2000)-168", 0, 0.5);
            E("lic(1)", 0.0230957089661210, 1e-6); E("lic(2)", 0.0923457352280466, 1e-5); E("lic(10)", 2.27933936319, 2e-4);

            // de Bruijn-Newman: H_0(z) = xi(1/2 + i z/2)/8, anche fuori dall'asse reale
            foreach (var z in new[] { "0", "5", "30", "71.3", "150.2", "300.7", "700.9" })
                E("H(0," + z + ")/(exp(pi*" + z + "/8)*(1+" + z + "/4)^-1.75) / (xi(0.5+0.5i*" + z + ")/8)", 1, 1e-7);
            E("H(0,2*g(1))", 0, 1e-12); E("H(0,2*g(50))", 0, 1e-10); E("H(0,2*g(150))", 0, 1e-9);
            E("H(0,40+1i)/(exp(pi*40/8)*(1+40/4)^-1.75)/(xi(0.5+0.5i*(40+1i))/8)", 1, 1e-8);
            E("H(0,2*g(316))", 0, 1e-8); E("sign(re(H(-0.059,g(315)+g(316))))+sign(re(H(-0.062,g(315)+g(316))))", 0, 0);
            E("H(0.2,40+1i)-conj(H(0.2,40-1i))", 0, 1e-12); E("im(H(0.3,100))", 0, 1e-10);

            // aggiornamenti: solo l'installer del repository, e mai senza impronta giusta
            string tag, url, sha, good = new string('a', 64);
            Updater.ParseRelease("{\"tag_name\":\"v1.2.3\",\"assets\":[{\"browser_download_url\":\"" + AppVersion.RepoUrl + "/releases/download/v1.2.3/CorbolZ-Setup-1.2.3.exe\"}],\"body\":\"x\\n\\nSHA-256: `" + good + "`\"}", out tag, out url, out sha);
            Is("release", tag == "1.2.3" && url != null && url.EndsWith("CorbolZ-Setup-1.2.3.exe") && sha == good);
            Updater.ParseRelease("{\"tag_name\":\"v1.2.3\",\"browser_download_url\":\"https://example.com/releases/download/v1/evil.exe\",\"body\":\"niente\"}", out tag, out url, out sha);
            Is("installer estraneo o senza impronta", url == null && sha == null);
            string tmp = global::System.IO.Path.GetTempFileName();
            global::System.IO.File.WriteAllText(tmp, "abc");
            Is("impronta giusta", Updater.Verify(tmp, "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"));
            Is("impronta sbagliata", !Updater.Verify(tmp, good));
            Is("impronta mancante", !Updater.Verify(tmp, null));
            global::System.IO.File.Delete(tmp);

            // le viste in inglese non devono avere etichette rimaste in italiano
            string was = L.Setting;
            L.Set("en");
            foreach (var p in Preset.All()) Is("vista in inglese " + p.Id, !global::System.Text.RegularExpressions.Regex.IsMatch(AiJson.Json.Serialize(p.Scene()), "\\b(zeri|primi|retta|errore|taglio|asse|limite|iniziale|altezza|tetto)\\b"));
            L.Set(was);

            foreach (var p in Preset.All())
                try { SceneBuilder.Build(p.Scene(), global::System.Threading.CancellationToken.None); ok++; }
                catch (Exception ex) { bad++; Console.WriteLine("ERRORE vista " + p.Id + ": " + ex.Message); }
            // scene private e con dettagli (la mappa della memoria, da CorbolPrompt)
            Func<string, object> js = s => AiJson.Json.DeserializeObject(s);
            var map = js("{\"private\":true,\"frame\":false,\"objects\":[{\"type\":\"points\",\"data\":{\"rows\":[[1,2,3],[4,5,6]],\"labels\":[\"{x}\",\"\"],\"details\":[\"uno\",\"due\"]},\"color\":\"#4FB3FF\"}]}");
            Is("scena privata", SceneBuilder.IsPrivate(map) && !SceneBuilder.IsPrivate(js("{\"private\":\"no\"}")) && !SceneBuilder.IsPrivate(null));
            var mb = SceneBuilder.Build(map, global::System.Threading.CancellationToken.None);
            Is("la scena privata non va all'assistente", !SceneBuilder.ForAi(map, mb).Contains("uno") && !SceneBuilder.ForAi(map, mb).Contains("rows") && SceneBuilder.ForAi(js("{\"title\":\"uno\"}"), null).Contains("uno"));
            Is("senza cornice, con i dettagli", !mb.Frame && mb.Objects[0].Details[1] == "due" && mb.Objects[0].Labels[0] == "{x}");
            var many = new global::System.Collections.Generic.Dictionary<string, object> { { "objects", new object[] { new global::System.Collections.Generic.Dictionary<string, object> { { "type", "points" },
                { "data", new global::System.Collections.Generic.Dictionary<string, object> { { "rows", Enumerable.Range(0, 200).Select(i => (object)new object[] { i, i, i }).ToArray() }, { "labels", Enumerable.Range(0, 200).Select(i => i < 80 ? "a" : "").ToArray() } } } } } } };
            Is("80 etichette su 200 punti", SceneBuilder.Build(many, global::System.Threading.CancellationToken.None).Objects[0].Labels != null);

            // più viste della stessa scena e schede da leggere (la mappa della memoria)
            var two = js("{\"private\":true,\"show\":1,\"cards\":[[\"domanda\",\"risposta\",\"nota\"]],\"views\":[{\"name\":\"A\",\"objects\":[{\"type\":\"surface\",\"z\":\"0\",\"back\":false}]}," +
                         "{\"name\":\"B\",\"flat\":true,\"objects\":[{\"type\":\"points\",\"data\":{\"rows\":[[1,2,0],[2,1,0]],\"cards\":[0,7]}}]}]}");
            var vb = SceneBuilder.Build(two, global::System.Threading.CancellationToken.None);
            Is("nomi delle viste", string.Join(",", SceneBuilder.ViewNames(two)) == "A,B" && SceneBuilder.ViewNames(map).Count == 0);
            Is("si vede la seconda, piatta dall'alto", SceneBuilder.Shown(two) == 1 && vb.Flat && vb.Pitch > 89 && vb.Objects.Count == 1 && vb.Objects[0].Kind == "points");
            Is("schede", vb.Objects[0].Cards[0][1] == "risposta" && vb.Objects[0].Cards[1] == null);
            ((global::System.Collections.Generic.IDictionary<string, object>)two)["show"] = 0;
            vb = SceneBuilder.Build(two, global::System.Threading.CancellationToken.None);
            Is("la prima", !vb.Flat && vb.Objects[0].Kind == "surface" && !vb.Objects[0].Back);
            Is("le schede non vanno all'assistente", !SceneBuilder.ForAi(two, vb).Contains("risposta"));

            // muovendo un cursore si ricalcola solo quello che ne dipende
            var mv = js("{\"params\":[{\"name\":\"d\",\"min\":0,\"max\":9,\"value\":1}],\"objects\":[{\"type\":\"surface\",\"x\":\"u\",\"y\":\"v\",\"z\":\"0\"},{\"type\":\"surface\",\"z\":\"d*u\"},{\"type\":\"points\",\"data\":{\"rows\":[[1,2,3]]},\"x\":\"c1*d\"}]}");
            var m1 = SceneBuilder.Build(mv, global::System.Threading.CancellationToken.None);
            ((global::System.Collections.Generic.IDictionary<string, object>)AiJson.Get(mv, "params", 0))["value"] = 4;
            var m2 = SceneBuilder.Build(mv, global::System.Threading.CancellationToken.None, m1);
            Is("superficie ferma riusata, le altre no", ReferenceEquals(m1.Objects[0], m2.Objects[0]) && !ReferenceEquals(m1.Objects[1], m2.Objects[1]) && m2.Objects[2].X[0] == 4);

            Console.WriteLine(ok + " prove superate, " + bad + " fallite");
            return bad == 0 ? 0 : 1;
        }
    }
}
