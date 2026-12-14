// L'elenco dei passi del taccuino, disegnato a mano: ogni passo è alto quanto il suo testo
// (la ListBox di Windows si ferma a 255 pixel per riga e taglierebbe i ragionamenti lunghi).
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CorbolZ
{
    class StepView : ScrollableControl
    {
        List<Step> steps = new List<Step>();
        readonly List<Rectangle> rects = new List<Rectangle>();   // senza lo scorrimento
        int selected = -1;

        readonly Font fBadge = new Font("Segoe UI", 8.5f, FontStyle.Bold), fTitle = new Font("Segoe UI", 10.5f, FontStyle.Bold), fText = new Font("Segoe UI", 10f), fDh = new Font("Segoe UI", 9f, FontStyle.Italic);
        const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

        public event Action Opened;   // doppio clic o Invio

        public StepView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Color.White;
            AutoScroll = true;
            TabStop = true;
        }

        public int SelectedIndex { get { return selected < steps.Count ? selected : -1; } }

        public void SetSteps(List<Step> list)
        {
            if (!ReferenceEquals(list, steps)) { selected = -1; AutoScrollPosition = Point.Empty; }
            steps = list;
            if (selected >= steps.Count) selected = -1;
            Arrange();
        }

        bool arranging;
        void Arrange()
        {
            if (arranging || Width < 40) return;
            arranging = true;
            // lo spazio della barra è sempre riservato: così l'altezza non cambia quando compare
            int w = Width - SystemInformation.VerticalScrollBarWidth - 4, y = 0;
            rects.Clear();
            using (var g = CreateGraphics())
                foreach (var s in steps)
                {
                    int h = Item(s, g, new Rectangle(0, y, w, 0), false);
                    rects.Add(new Rectangle(0, y, w, h));
                    y += h;
                }
            AutoScrollMinSize = new Size(0, y);
            arranging = false;
            Invalidate();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Arrange(); }
        protected override void OnScroll(ScrollEventArgs se) { base.OnScroll(se); Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(); }

        public static Color StatusColor(string s)
        {
            switch (s)
            {
                case "known": return Color.FromArgb(30, 130, 70);
                case "derived": return Color.FromArgb(30, 100, 190);
                case "numeric": return Color.FromArgb(120, 90, 190);
                case "conjecture": return Color.FromArgb(200, 120, 0);
                case "gap": return Color.FromArgb(200, 60, 30);
                case "refuted": return Color.FromArgb(130, 130, 130);
                default: return Color.FromArgb(90, 100, 120);
            }
        }

        int Item(Step s, Graphics g, Rectangle r, bool draw)
        {
            int x = r.X + 14, y = r.Y + 8, w = Math.Max(60, r.Width - 26);
            Action<string, Font, Color> line = (text, font, color) =>
            {
                if (string.IsNullOrEmpty(text)) return;
                var sz = TextRenderer.MeasureText(g, text, font, new Size(w, 0), Wrap);
                if (draw) TextRenderer.DrawText(g, text, font, new Rectangle(x, y, w, sz.Height), color, Wrap);
                y += sz.Height + 2;
            };
            line(Step.StatusText(s.Status) + (s.Scene != null ? "   ▣ " + L.T("scena", "scene") : ""), fBadge, StatusColor(s.Status));
            line(s.Title, fTitle, Color.Black);
            line(s.Text, fText, Color.FromArgb(60, 60, 60));
            line(Step.DhText(s.Dh), fDh, s.Dh == "pass" ? Color.FromArgb(30, 130, 70) : Color.FromArgb(190, 90, 0));
            return y - r.Y + 10;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            for (int i = 0; i < rects.Count && i < steps.Count; i++)
            {
                var r = rects[i];
                r.Offset(0, AutoScrollPosition.Y);
                if (r.Bottom < 0 || r.Top > Height) continue;
                if (i == selected) using (var b = new SolidBrush(Color.FromArgb(225, 236, 252))) g.FillRectangle(b, r);
                using (var b = new SolidBrush(StatusColor(steps[i].Status))) g.FillRectangle(b, r.X, r.Y + 4, 5, r.Height - 8);
                Item(steps[i], g, r, true);
                using (var pen = new Pen(Color.FromArgb(225, 228, 232))) g.DrawLine(pen, r.X, r.Bottom - 1, r.Right, r.Bottom - 1);
            }
            ControlPaint.DrawBorder(g, ClientRectangle, Color.FromArgb(190, 195, 202), ButtonBorderStyle.Solid);
        }

        void Select(int i)
        {
            selected = i;
            if (i >= 0)
            {
                int top = -AutoScrollPosition.Y;
                if (rects[i].Top < top) AutoScrollPosition = new Point(0, rects[i].Top);
                else if (rects[i].Bottom > top + ClientSize.Height) AutoScrollPosition = new Point(0, Math.Min(rects[i].Top, rects[i].Bottom - ClientSize.Height));
            }
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            var p = new Point(e.X, e.Y - AutoScrollPosition.Y);
            int hit = rects.FindIndex(r => r.Contains(p));
            if (hit < 0) { selected = -1; Invalidate(); return; }
            Select(hit);
            if (e.Clicks == 2 && Opened != null) Opened();
        }

        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || k == Keys.Enter || base.IsInputKey(k); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Down && selected + 1 < steps.Count) Select(selected + 1);
            else if (e.KeyCode == Keys.Up && selected > 0) Select(selected - 1);
            else if (e.KeyCode == Keys.Enter && SelectedIndex >= 0 && Opened != null) Opened();
        }
    }
}
