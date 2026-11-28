using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
namespace EkopaDairy
{
    static class UI
    {
        public static string Dairy { get { return Db.Setting("dairy", "जोतिर्लिंग एकोपा दूध डेअरी घराळवाडी"); } }
        public static readonly Color Win = Color.FromArgb(155, 211, 158);
        public static readonly Color Win2 = Color.FromArgb(191, 228, 193);
        public static readonly Color Blue = Color.FromArgb(26, 63, 181);
        static Image logo;

        public static Image Logo()
        {
            if (logo != null) return logo;
            try
            {
                string custom = Path.Combine(Db.Folder, "logo.png");
                if (File.Exists(custom)) { logo = Image.FromStream(new MemoryStream(File.ReadAllBytes(custom))); return logo; }
                using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("EkopaDairy.Logo.png"))
                    if (s != null) { var ms = new MemoryStream(); s.CopyTo(ms); logo = Image.FromStream(ms); }
            }
            catch { }
            return logo;
        }
        public static void ResetLogo() { logo = null; }

        public static Font F(float size, bool bold = false) { return new Font("Mangal", size, bold ? FontStyle.Bold : FontStyle.Regular); }
        public static string D8(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        public static string DMY(DateTime d) { return d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture); }
        public static string N2(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
        public static string N1(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        public static bool Num(string s, out double v)
        {
            return double.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
        public static double Val(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            double v;
            return Num(Convert.ToString(o, CultureInfo.InvariantCulture), out v) ? v : 0;
        }

        public static Button Btn(string text, EventHandler h)
        {
            var b = new Button { Text = text, AutoSize = true, Height = 40, Margin = new Padding(6), BackColor = Color.FromArgb(236, 236, 236), ForeColor = Color.Black, FlatStyle = FlatStyle.Flat };
            b.FlatAppearance.BorderColor = Color.FromArgb(111, 143, 114);
            b.Click += h; return b;
        }
        public static Button Bt(string text, int x, int y, int w, EventHandler h)
        {
            var b = Btn(text, h); b.AutoSize = false; b.SetBounds(x, y, w, 36); return b;
        }
        public static Label Lbl(string t, int x, int y)
        {
            return new Label { Text = t, Left = x, Top = y + 5, AutoSize = true, BackColor = Color.Transparent };
        }
        public static TextBox Tb(int x, int y, int w)
        {
            return new TextBox { Left = x, Top = y, Width = w };
        }
        public static DateTimePicker Dtp(int x, int y, int w)
        {
            return new DateTimePicker { Left = x, Top = y, Width = w, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
        }
        public static ComboBox Cb(int x, int y, int w)
        {
            return new ComboBox { Left = x, Top = y, Width = w, DropDownStyle = ComboBoxStyle.DropDownList };
        }
        public static DataGridView Grid()
        {
            var g = new DataGridView
            {
                BackgroundColor = Color.White, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false, MultiSelect = false
            };
            g.DataError += (s, e) => { e.ThrowException = false; };
            return g;
        }
        public static void LoadBranches(ComboBox cb)
        {
            cb.Items.Clear();
            foreach (DataRow r in Db.Q("SELECT name FROM branches ORDER BY name").Rows) cb.Items.Add(Convert.ToString(r[0]));
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }
        // Dropdown of installed printers; the choice is saved in settings under 'key'.
        public static ComboBox PrinterCb(int x, int y, int w, string key)
        {
            var cb = new ComboBox { Left = x, Top = y, Width = w, DropDownStyle = ComboBoxStyle.DropDownList };
            cb.Items.Add("(डीफॉल्ट प्रिंटर)");
            foreach (string p in System.Drawing.Printing.PrinterSettings.InstalledPrinters) cb.Items.Add(p);
            string saved = Db.Setting(key, "");
            if (saved == "" && key == "bill_printer")
            {
                foreach (string p in System.Drawing.Printing.PrinterSettings.InstalledPrinters)
                    if (p.ToLowerInvariant().Contains("hp")) { saved = p; Db.SetSetting(key, p); break; }
            }
            int idx = saved == "" ? 0 : cb.Items.IndexOf(saved);
            cb.SelectedIndex = idx < 0 ? 0 : idx;
            cb.SelectedIndexChanged += (s, e) => Db.SetSetting(key, cb.SelectedIndex == 0 ? "" : cb.Text);
            return cb;
        }
        public static Label Title(string text, int width)
        {
            return new Label { Text = text, Font = F(18, true), ForeColor = Blue, Left = 0, Top = 8, Width = width, Height = 36, TextAlign = ContentAlignment.MiddleCenter, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        }
        public static void Setup(Form f, string title, int w, int h)
        {
            f.Text = title; f.Font = F(11); f.BackColor = Win; f.ClientSize = new Size(w, h); f.StartPosition = FormStartPosition.CenterParent;
        }
        public static void ExportCsv(DataTable dt, string name)
        {
            using (var sd = new SaveFileDialog { Filter = "CSV|*.csv", FileName = name })
            {
                if (sd.ShowDialog() != DialogResult.OK) return;
                var sb = new StringBuilder();
                for (int i = 0; i < dt.Columns.Count; i++) sb.Append(i > 0 ? "," : "").Append(Quote(dt.Columns[i].ColumnName));
                sb.Append("\r\n");
                foreach (DataRow r in dt.Rows)
                {
                    for (int i = 0; i < dt.Columns.Count; i++) sb.Append(i > 0 ? "," : "").Append(Quote(Convert.ToString(r[i], CultureInfo.InvariantCulture)));
                    sb.Append("\r\n");
                }
                File.WriteAllText(sd.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show("फाईल तयार झाली.");
            }
        }
        static string Quote(string s) { return "\"" + (s ?? "").Replace("\"", "\"\"") + "\""; }
    }

    class GridDialog : Form
    {
        DataTable dt; string title;
        public static void Open(IWin32Window owner, string title, DataTable data)
        {
            using (var f = new GridDialog(title, data)) f.ShowDialog(owner);
        }
        GridDialog(string t, DataTable data)
        {
            dt = data; title = t;
            UI.Setup(this, t, 900, 600);
            var g = UI.Grid(); g.Dock = DockStyle.Fill; g.DataSource = dt;
            var p = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(8) };
            p.Controls.Add(UI.Btn("CSV निर्यात", (s, e) => UI.ExportCsv(dt, "report.csv")));
            p.Controls.Add(UI.Btn("प्रिंट (A4)", (s, e) => Printer.Preview(this, Printer.TableDoc(title, dt))));
            p.Controls.Add(UI.Btn("बंद", (s, e) => Close()));
            Controls.Add(p); Controls.Add(g); g.BringToFront();
        }
    }
}
