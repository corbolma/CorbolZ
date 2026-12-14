// Tabelle da e verso le altre app Corbol (CorbolCalc, CorbolPad): una tabella CSV, TSV o Markdown diventa una scena
// con le colonne di numeri come x, y, z, w (quarta dimensione) e colore (quinta); una scena torna tabella CSV.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Corbol;

namespace CorbolZ
{
    static class TableData
    {
        // ---------- testo -> righe ----------

        public static List<string[]> Parse(string text)
        {
            text = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            var lines = text.Split('\n').Where(l => l.Trim().Length > 0).ToList();
            var rows = new List<string[]>();
            if (lines.Count == 0) return rows;
            if (lines.Count(l => l.TrimStart().StartsWith("|")) >= 2)
            {
                // tabella Markdown: | a | b |, la riga |---|---| si salta
                foreach (var l in lines)
                {
                    string t = l.Trim();
                    if (!t.StartsWith("|")) continue;
                    t = t.Trim('|');
                    var cells = t.Split('|').Select(c => c.Trim()).ToArray();
                    if (cells.All(c => c.Length > 0 && c.Trim('-', ':', ' ').Length == 0)) continue;
                    rows.Add(cells);
                }
                return rows;
            }
            char sep = Separator(lines);
            return Csv(text, sep);
        }

        static char Separator(List<string> lines)
        {
            var sample = lines.Take(50).ToList();
            if (sample.Any(l => l.IndexOf('\t') >= 0)) return '\t';
            foreach (char c in new[] { ';', ',' })
            {
                int n = sample[0].Count(ch => ch == c);
                if (n >= 1 && sample.All(l => l.Count(ch => ch == c) >= n)) return c;
            }
            return sample[0].IndexOf(';') >= 0 ? ';' : sample[0].IndexOf(',') >= 0 ? ',' : ' ';
        }

        // CSV con le virgolette ("a, b" e "" per una virgoletta); con lo spazio come separatore, più spazi contano uno
        static List<string[]> Csv(string text, char sep)
        {
            var rows = new List<string[]>();
            var row = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false, any = false;
            for (int i = 0; i <= text.Length; i++)
            {
                char c = i < text.Length ? text[i] : '\n';
                if (quoted)
                {
                    if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                    else if (c == '"') quoted = false;
                    else cell.Append(c);
                    continue;
                }
                if (c == '"' && cell.ToString().Trim().Length == 0) { quoted = true; cell.Clear(); any = true; }
                else if (c == sep)
                {
                    if (sep == ' ' && cell.Length == 0) continue;
                    row.Add(cell.ToString().Trim()); cell.Clear(); any = true;
                }
                else if (c == '\n')
                {
                    if (cell.Length > 0 || any) row.Add(cell.ToString().Trim());
                    if (row.Any(x => x.Length > 0)) rows.Add(row.ToArray());
                    row = new List<string>(); cell.Clear(); any = false;
                }
                else cell.Append(c);
            }
            return rows;
        }

        // "3.5", "3,5", "1e-3", "1.234,5", "12%": numeri; il resto no.
        // commaDecimal: la tabella usa la virgola per i decimali (come l'Excel italiano), quindi "1.350" è milletrecentocinquanta
        public static bool TryNumber(string s, out double x) { return TryNumber(s, false, out x); }
        public static bool TryNumber(string s, bool commaDecimal, out double x)
        {
            x = double.NaN;
            s = (s ?? "").Trim().Replace(" ", "").Replace(" ", "");
            if (s.Length == 0) return false;
            bool pct = s.EndsWith("%");
            if (pct) s = s.Substring(0, s.Length - 1);
            int dots = s.Count(c => c == '.'), commas = s.Count(c => c == ',');
            if (commaDecimal) s = s.Replace(".", "").Replace(',', '.');
            else if (commas > 0 && dots > 0)
                s = s.LastIndexOf(',') > s.LastIndexOf('.') ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
            else if (commas == 1) s = s.Replace(',', '.');
            else if (commas > 1) s = s.Replace(",", "");
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out x) || double.IsInfinity(x)) { x = double.NaN; return false; }
            if (pct) x /= 100;
            return true;
        }

        // ---------- righe -> scena ----------

        // Le colonne di numeri vanno nei dati (c1, c2, ...); la prima colonna di testo dà le etichette.
        // 1 colonna: y in funzione del numero di riga; 2: grafico x-y (piano verticale, vista di fronte);
        // 3: punti in 3D; 4: la quarta è w; 5 o più: la quinta è il colore.
        public static object ToScene(string title, string text)
        {
            var rows = Parse(text);
            if (rows.Count == 0) throw new Exception(L.T("nessuna tabella nel testo", "no table in the text"));
            int nc = rows.Max(r => r.Length);
            double tmp;
            // virgola decimale: qualche cella è "1,5" o "1.234,5" e nessuna è "1.5" senza virgola
            var rx = new System.Text.RegularExpressions.Regex(@"^-?[\d.]*\d,\d+%?$");
            var dotRx = new System.Text.RegularExpressions.Regex(@"^-?\d*\.\d{1,2}$|^-?\d+\.\d{4,}$");
            var all = rows.Take(500).SelectMany(r => r).Select(c => c.Trim()).ToList();
            bool commaDec = all.Any(c => rx.IsMatch(c)) && !all.Any(c => dotRx.IsMatch(c));
            Func<string, bool> num = c => TryNumber(c, commaDec, out tmp);
            // intestazione: la prima riga ha testo dove sotto ci sono numeri
            bool header = rows.Count > 1 && Enumerable.Range(0, rows[0].Length).Any(k =>
                rows[0][k].Length > 0 && !num(rows[0][k]) && rows.Skip(1).Take(20).Any(r => k < r.Length && num(r[k])));
            var body = header ? rows.Skip(1).ToList() : rows;
            if (body.Count == 0) throw new Exception(L.T("la tabella non ha righe di dati", "the table has no data rows"));
            if (body.Count > SceneBuilder.MaxData) body = body.Take(SceneBuilder.MaxData).ToList();
            var numeric = new List<int>();
            int labelCol = -1;
            for (int k = 0; k < nc; k++)
            {
                var cells = body.Where(r => k < r.Length && r[k].Length > 0).Select(r => r[k]).ToList();
                if (cells.Count == 0) continue;
                if (cells.Count(c => num(c)) >= cells.Count * 0.8) { if (numeric.Count < SceneBuilder.MaxDataCols) numeric.Add(k); }
                else if (labelCol < 0) labelCol = k;
            }
            if (numeric.Count == 0) throw new Exception(L.T("nella tabella non ci sono colonne di numeri", "the table has no numeric columns"));
            Func<int, string> name = k => header && k < rows[0].Length && rows[0][k].Length > 0 ? rows[0][k] : L.F("colonna {0}", "column {0}", k + 1);

            var data = new List<object>();
            foreach (var r in body)
                data.Add(numeric.Select(k => { double v; return k < r.Length && TryNumber(r[k], commaDec, out v) ? (object)v : null; }).ToList());
            var dataObj = new Dictionary<string, object> { { "columns", numeric.Select(name).ToList() }, { "rows", data } };
            if (labelCol >= 0) dataObj["labels"] = body.Select(r => labelCol < r.Length ? r[labelCol] : "").ToList();

            int m = numeric.Count;
            string[] v4 = { "x", "y", "z", "w" };
            var axes = new Dictionary<string, object>();
            var pts = new Dictionary<string, object> { { "type", "points" }, { "name", title ?? "" }, { "data", dataObj }, { "size", body.Count > 2000 ? 0.6 : 1.2 } };
            var scene = new Dictionary<string, object> { { "title", title ?? "" }, { "axes", axes } };
            var objects = new List<object>();
            if (m <= 2)
            {
                // grafico nel piano verticale x-z: la vista di fronte lo mostra come un grafico normale
                string xs = m == 1 ? "n" : "c1", zs = m == 1 ? "c1" : "c2";
                pts["x"] = xs; pts["y"] = "0"; pts["z"] = zs;
                axes["x"] = m == 1 ? L.T("riga", "row") : name(numeric[0]);
                axes["y"] = new Dictionary<string, object> { { "label", "" }, { "length", 20 } };   // piatto: niente profondità
                axes["z"] = name(numeric[m - 1]);
                bool increasing = true;
                if (m == 2)
                {
                    double prev = double.NegativeInfinity;
                    foreach (var r in data)
                    {
                        var x = ((List<object>)r)[0];
                        if (x == null) continue;
                        if ((double)x < prev) { increasing = false; break; }
                        prev = (double)x;
                    }
                }
                if (increasing)
                    objects.Add(new Dictionary<string, object> { { "type", "curve" }, { "name", title ?? "" }, { "data", new Dictionary<string, object> { { "rows", data } } },
                                                                { "x", xs }, { "y", "0" }, { "z", zs }, { "width", 1.5 }, { "color", "#4FB3FF" } });
                pts["color"] = "#FF8C28";
                scene["view"] = new Dictionary<string, object> { { "yaw", -90 }, { "pitch", 0 } };
            }
            else
            {
                for (int i = 0; i < Math.Min(4, m); i++) { pts[v4[i]] = "c" + (i + 1); axes[v4[i]] = name(numeric[i]); }
                if (m >= 5) { pts["color"] = "c5"; pts["colormap"] = "viridis"; }
            }
            objects.Add(pts);
            scene["objects"] = objects;
            var notes = new List<string>();
            if (m >= 5) notes.Add(L.F("colore = {0}", "color = {0}", name(numeric[4])));
            if (m > 5) notes.Add(L.F("colonne non disegnate: {0} (nelle formule: c6…c{1})", "columns not drawn: {0} (in formulas: c6…c{1})", string.Join(", ", numeric.Skip(5).Select(name)), m));
            if (notes.Count > 0) scene["note"] = string.Join("; ", notes);
            // la stessa forma che darebbe il JSON letto da file
            return AiJson.Parse(AiJson.Json.Serialize(scene));
        }

        // ---------- scena -> CSV ----------

        // I punti calcolati di ogni oggetto (non le scritte): oggetto, x, y, z [, w] [, colore] [, etichetta]
        public static string ToCsv(BuiltScene b)
        {
            if (b == null) return "";
            // senza le scritte e senza i doppioni (la linea che unisce i punti di un grafico 2D)
            var objs = new List<SceneObj>();
            foreach (var o in b.Objects)
                if (o.Kind != "text" && o.Count > 0 && !objs.Any(p => p.Count == o.Count && p.X.SequenceEqual(o.X) && p.Y.SequenceEqual(o.Y) && p.Z.SequenceEqual(o.Z) && p.W.SequenceEqual(o.W)))
                    objs.Add(o);
            // un oggetto con le etichette prende il posto del suo doppione senza
            for (int i = 0; i < objs.Count; i++)
            {
                var twin = b.Objects.FirstOrDefault(o => o != objs[i] && o.Labels != null && o.Count == objs[i].Count && o.X.SequenceEqual(objs[i].X) && o.Z.SequenceEqual(objs[i].Z));
                if (twin != null && objs[i].Labels == null) objs[i] = twin;
            }
            bool col = objs.Any(o => o.Col != null), lab = objs.Any(o => o.Labels != null);
            string[] letters = { "x", "y", "z", "w" };
            // un asse vuoto (senza nome e tutto a 0, come y nei grafici 2D) non diventa colonna
            var axes = Enumerable.Range(0, b.HasW ? 4 : 3).Where(i => b.Axes[i].Label.Length > 0 ||
                objs.Any(o => (i == 0 ? o.X : i == 1 ? o.Y : i == 2 ? o.Z : o.W).Any(v => v != 0))).ToList();
            var head = new List<string> { L.T("oggetto", "object") };
            foreach (int i in axes) head.Add(b.Axes[i].Label.Length > 0 ? b.Axes[i].Label : letters[i]);
            if (col) head.Add(L.T("colore", "color"));
            if (lab) head.Add(L.T("etichetta", "label"));
            var sb = new StringBuilder();
            sb.Append(string.Join(",", head.Select(Quote))).Append("\r\n");
            int rows = 0;
            foreach (var o in objs)
                for (int i = 0; i < o.Count && rows < 200000; i++, rows++)
                {
                    sb.Append(Quote(o.Name ?? o.Kind));
                    foreach (int k in axes) sb.Append(',').Append(N((k == 0 ? o.X : k == 1 ? o.Y : k == 2 ? o.Z : o.W)[i]));
                    if (col) sb.Append(',').Append(o.Col != null ? N(o.Col[i]) : "");
                    if (lab) sb.Append(',').Append(o.Labels != null && i < o.Labels.Length ? Quote(o.Labels[i] ?? "") : "");
                    sb.Append("\r\n");
                }
            return sb.ToString();
        }

        static string N(double v) { return double.IsNaN(v) || double.IsInfinity(v) ? "" : v.ToString("G10", CultureInfo.InvariantCulture); }

        static string Quote(string s)
        {
            s = s ?? "";
            return s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }

        // Un file .csv o .tsv letto come testo (UTF-8, o la codifica di Windows se non è UTF-8 valido)
        public static string ReadFile(string path)
        {
            var bytes = File.ReadAllBytes(path);
            try { return new UTF8Encoding(false, true).GetString(bytes).TrimStart('﻿'); }
            catch (DecoderFallbackException) { return Encoding.Default.GetString(bytes); }
        }
    }
}
