using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Rate chart: Fat -> Rate (SNF optional), per date + branch + animal.
    // Collection uses the latest chart dated on or before the entry date.
    class RateChartForm : Form
    {
        DateTimePicker dtp = UI.Dtp(110, 55, 150);
        ComboBox cb = UI.Cb(340, 55, 200);
        RadioButton rbC = new RadioButton { Text = "गाय", Left = 580, Top = 57, AutoSize = true, Checked = true, BackColor = Color.Transparent };
        RadioButton rbB = new RadioButton { Text = "म्हैस", Left = 660, Top = 57, AutoSize = true, BackColor = Color.Transparent };
        DataGridView g = new DataGridView();
        TextBox tInc = UI.Tb(110, 150, 90);
        ComboBox cbDates = UI.Cb(640, 150, 180);

        public RateChartForm()
        {
            UI.Setup(this, "दर पत्रक", 900, 650);
            UI.LoadBranches(cb);
            g.BackgroundColor = Color.White; g.AllowUserToAddRows = true; g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.SetBounds(20, 205, 860, 390); g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            g.Columns.Add("fat", "फॅट"); g.Columns.Add("snf", "एस एन एफ (ऐच्छिक)"); g.Columns.Add("rate", "दर (प्रति लिटर)");
            Controls.Add(UI.Title("दर पत्रक", 900));
            Controls.Add(UI.Lbl("दिनांक", 20, 55)); Controls.Add(dtp);
            Controls.Add(UI.Lbl("शाखा", 280, 55)); Controls.Add(cb);
            Controls.Add(rbC); Controls.Add(rbB);
            Controls.Add(UI.Bt("दाखवा", 20, 100, 100, (s, e) => LoadRates()));
            Controls.Add(UI.Bt("जतन करा", 130, 100, 110, (s, e) => { if (SaveRows(dtp.Value)) MessageBox.Show("जतन झाले."); }));
            Controls.Add(UI.Bt("दुसऱ्या तारखेस कॉपी", 250, 100, 190, (s, e) => CopyTo()));
            Controls.Add(UI.Bt("CSV निर्यात", 450, 100, 110, (s, e) => ExportCsv()));
            Controls.Add(UI.Bt("CSV आयात", 570, 100, 110, (s, e) => ImportCsv()));
            Controls.Add(UI.Bt("बंद", 690, 100, 90, (s, e) => Close()));
            Controls.Add(UI.Lbl("वाढीव दर", 20, 150)); Controls.Add(tInc);
            Controls.Add(UI.Bt("लागू करा", 210, 146, 110, (s, e) => ApplyInc()));
            Controls.Add(UI.Bt("तक्ता तयार करा", 330, 146, 180, (s, e) => Generate()));
            Controls.Add(UI.Lbl("मागील दिनांक", 520, 150)); Controls.Add(cbDates);
            cbDates.SelectionChangeCommitted += (s, e) => PickDate();
            cb.SelectedIndexChanged += (s, e) => LoadDates();
            rbC.CheckedChanged += (s, e) => LoadDates();
            Controls.Add(g);
            LoadRates();
            LoadDates();
        }

        string Animal() { return rbC.Checked ? "COW" : "BUF"; }

        void LoadRates()
        {
            g.Rows.Clear();
            if (cb.SelectedItem == null) return;
            DataTable dt = Db.Q("SELECT fat, snf, rate FROM rates WHERE rate_date=@d AND branch=@b AND animal=@a ORDER BY fat",
                "@d", UI.D8(dtp.Value), "@b", cb.SelectedItem.ToString(), "@a", Animal());
            foreach (DataRow r in dt.Rows)
                g.Rows.Add(UI.N2(UI.Val(r[0])), r[1] == DBNull.Value ? "" : UI.N2(UI.Val(r[1])), UI.N2(UI.Val(r[2])));
        }

        void LoadDates()
        {
            cbDates.Items.Clear();
            if (cb.SelectedItem == null) return;
            foreach (DataRow r in Db.Q("SELECT DISTINCT rate_date FROM rates WHERE branch=@b AND animal=@a ORDER BY rate_date DESC", "@b", cb.SelectedItem.ToString(), "@a", Animal()).Rows)
                cbDates.Items.Add(Convert.ToString(r[0]));
        }

        void PickDate()
        {
            DateTime d;
            if (DateTime.TryParseExact(cbDates.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) { dtp.Value = d; LoadRates(); }
        }

        // Add (or subtract) a fixed amount to every rate in the table.
        void ApplyInc()
        {
            double inc;
            if (!UI.Num(tInc.Text, out inc)) { MessageBox.Show("वाढीव दर बरोबर भरा (उदा. 1 किंवा -0.5)."); return; }
            g.EndEdit();
            foreach (DataGridViewRow row in g.Rows)
            {
                if (row.IsNewRow) continue;
                double rt;
                if (UI.Num(Convert.ToString(row.Cells[2].Value), out rt)) row.Cells[2].Value = UI.N2(rt + inc);
            }
        }

        // Makes the whole fat table: from, to, step, first rate, rate increase per step.
        void Generate()
        {
            using (var f = new Form())
            {
                f.Text = "तक्ता तयार करा"; f.Font = Font; f.ClientSize = new Size(420, 300); f.StartPosition = FormStartPosition.CenterParent;
                f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = false; f.MinimizeBox = false;
                string[] lab = { "फॅट पासून", "फॅट पर्यंत", "फॅट फरक (उदा. 0.1)", "सुरुवातीचा दर", "प्रत्येक फरकावर दर वाढ" };
                string[] def = { "3.0", "9.0", "0.1", "30", "0.5" };
                var tb = new TextBox[5];
                for (int i = 0; i < 5; i++)
                {
                    f.Controls.Add(UI.Lbl(lab[i], 20, 15 + i * 45));
                    tb[i] = UI.Tb(240, 15 + i * 45, 150); tb[i].Text = def[i]; f.Controls.Add(tb[i]);
                }
                var ok = new Button { Text = "ठीक", Left = 20, Top = 245, Width = 120, DialogResult = DialogResult.OK };
                f.Controls.Add(ok); f.AcceptButton = ok;
                if (f.ShowDialog(this) != DialogResult.OK) return;
                double fa, fb, st, r0, rs;
                if (!UI.Num(tb[0].Text, out fa) || !UI.Num(tb[1].Text, out fb) || !UI.Num(tb[2].Text, out st) || !UI.Num(tb[3].Text, out r0) || !UI.Num(tb[4].Text, out rs) || st <= 0 || fb < fa)
                { MessageBox.Show("किंमती बरोबर भरा."); return; }
                g.Rows.Clear();
                int n = (int)Math.Round((fb - fa) / st);
                for (int k = 0; k <= n && k < 500; k++)
                    g.Rows.Add(UI.N2(fa + k * st), "", UI.N2(r0 + k * rs));
            }
        }

        bool SaveRows(DateTime d)
        {
            if (cb.SelectedItem == null) { MessageBox.Show("आधी शाखा मास्टरमध्ये शाखा तयार करा."); return false; }
            g.EndEdit();
            var list = new List<double[]>();
            foreach (DataGridViewRow row in g.Rows)
            {
                if (row.IsNewRow) continue;
                if (row.Cells[0].Value == null && row.Cells[1].Value == null && row.Cells[2].Value == null) continue;
                double f, rt, sv;
                bool okF = UI.Num(Convert.ToString(row.Cells[0].Value), out f);
                bool okR = UI.Num(Convert.ToString(row.Cells[2].Value), out rt);
                if (!okF || !okR) { MessageBox.Show("फॅट व दर बरोबर भरा."); return false; }
                bool okS = UI.Num(Convert.ToString(row.Cells[1].Value), out sv);
                list.Add(new double[] { f, okS ? sv : double.NaN, rt });
            }
            string ds = UI.D8(d), br = cb.SelectedItem.ToString(), an = Animal();
            try
            {
                Db.X("DELETE FROM rates WHERE rate_date=@d AND branch=@b AND animal=@a", "@d", ds, "@b", br, "@a", an);
                foreach (var x in list)
                    Db.X("INSERT INTO rates(rate_date,branch,animal,fat,snf,rate) VALUES(@d,@b,@a,@f,@s,@r)",
                        "@d", ds, "@b", br, "@a", an, "@f", x[0], "@s", double.IsNaN(x[1]) ? (object)DBNull.Value : x[1], "@r", x[2]);
                return true;
            }
            catch (Exception ex) { MessageBox.Show("त्रुटी: " + ex.Message); return false; }
        }

        void CopyTo()
        {
            using (var f = new Form())
            {
                f.Text = "नवीन दिनांक"; f.Font = Font; f.ClientSize = new Size(300, 120); f.StartPosition = FormStartPosition.CenterParent;
                f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = false; f.MinimizeBox = false;
                var p = UI.Dtp(20, 15, 200); p.Value = dtp.Value.AddDays(1);
                var ok = new Button { Text = "ठीक", Left = 20, Top = 60, Width = 100, DialogResult = DialogResult.OK };
                f.Controls.Add(p); f.Controls.Add(ok); f.AcceptButton = ok;
                if (f.ShowDialog(this) != DialogResult.OK) return;
                if (SaveRows(p.Value)) { dtp.Value = p.Value; LoadRates(); MessageBox.Show("कॉपी झाले."); }
            }
        }

        void ExportCsv()
        {
            using (var s = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "rate_chart.csv" })
            {
                if (s.ShowDialog() != DialogResult.OK) return;
                var sb = new StringBuilder("fat,snf,rate\r\n");
                foreach (DataGridViewRow r in g.Rows)
                {
                    if (r.IsNewRow) continue;
                    sb.AppendFormat("{0},{1},{2}\r\n", r.Cells[0].Value, r.Cells[1].Value, r.Cells[2].Value);
                }
                File.WriteAllText(s.FileName, sb.ToString(), new UTF8Encoding(true));
            }
        }

        void ImportCsv()
        {
            using (var o = new OpenFileDialog { Filter = "CSV|*.csv" })
            {
                if (o.ShowDialog() != DialogResult.OK) return;
                foreach (string line in File.ReadAllLines(o.FileName, Encoding.UTF8))
                {
                    var a = line.Split(',');
                    double d;
                    if (a.Length < 3 || !UI.Num(a[0], out d)) continue;
                    g.Rows.Add(a[0].Trim(), a[1].Trim(), a[2].Trim());
                }
            }
        }
    }
}
