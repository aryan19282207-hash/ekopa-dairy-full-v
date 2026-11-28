using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Morning / evening milk collection: save, print prompt, modify, delete, previous litres / fat.
    class CollectionForm : Form
    {
        string shift; int editId = 0; DataTable cur;
        DateTimePicker dtp = UI.Dtp(100, 55, 140);
        ComboBox cbB = UI.Cb(330, 55, 200), cbA = UI.Cb(630, 100, 120);
        TextBox tCode = UI.Tb(100, 100, 90), tName = UI.Tb(260, 100, 300), tL = UI.Tb(100, 145, 90), tF = UI.Tb(260, 145, 90), tR = UI.Tb(410, 145, 90), tA = UI.Tb(580, 145, 110);
        CheckBox chkPrev = new CheckBox { Text = "मागील फॅट", Left = 550, Top = 57, AutoSize = true, BackColor = Color.Transparent };
        Button btnSave;
        DataGridView g = UI.Grid();
        Label sB = new Label(), sC = new Label(), sT = new Label();
        Label lPrev = new Label { Left = 20, Top = 228, AutoSize = true, BackColor = Color.Transparent, ForeColor = UI.Blue };

        public CollectionForm(string shift)
        {
            this.shift = shift;
            string title = shift == "M" ? "सकाळ संकलन" : "सायंकाळ दूध संकलन";
            UI.Setup(this, title, 1000, 700);
            cbA.Items.AddRange(new object[] { "म्हैस", "गाय" }); cbA.SelectedIndex = 0;
            UI.LoadBranches(cbB);
            tName.ReadOnly = true; tR.ReadOnly = true; tA.ReadOnly = true;
            btnSave = UI.Bt("सेव", 20, 190, 110, (s, e) => Save());
            Controls.Add(UI.Title(title, 1000));
            Controls.Add(UI.Lbl("दिनांक", 20, 55)); Controls.Add(dtp);
            Controls.Add(UI.Lbl("शाखा", 270, 55)); Controls.Add(cbB); Controls.Add(chkPrev);
            Controls.Add(UI.PrinterCb(690, 55, 290, "receipt_printer"));
            Controls.Add(UI.Lbl("कोड", 20, 100)); Controls.Add(tCode);
            Controls.Add(UI.Lbl("नाव", 210, 100)); Controls.Add(tName);
            Controls.Add(UI.Lbl("दूध", 580, 100)); Controls.Add(cbA);
            Controls.Add(UI.Lbl("वजन", 20, 145)); Controls.Add(tL);
            Controls.Add(UI.Lbl("फॅट", 210, 145)); Controls.Add(tF);
            Controls.Add(UI.Lbl("दर", 370, 145)); Controls.Add(tR);
            Controls.Add(UI.Lbl("रक्कम", 520, 145)); Controls.Add(tA);
            Controls.Add(btnSave);
            Controls.Add(UI.Bt("Fresh", 140, 190, 100, (s, e) => ClearEntry()));
            Controls.Add(UI.Bt("काढा", 250, 190, 90, (s, e) => { if (g.CurrentRow != null) DeleteRow(g.CurrentRow.Index); }));
            Controls.Add(UI.Bt("उत्पादक लिस्ट", 350, 190, 140, (s, e) => NonDelivery()));
            Controls.Add(UI.Bt("लिस्ट", 500, 190, 100, (s, e) => PrintList()));
            Controls.Add(UI.Bt("बाहेर", 610, 190, 100, (s, e) => Close()));
            Controls.Add(lPrev);
            AddBox("म्हैस", 20, sB, 300); AddBox("गाय", 330, sC, 300); AddBox("एकूण", 640, sT, 340);
            g.SetBounds(20, 360, 960, 325); g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(g);

            tCode.TextChanged += (s, e) => OnCode();
            tL.TextChanged += (s, e) => Calc();
            tF.TextChanged += (s, e) => Calc();
            cbA.SelectedIndexChanged += (s, e) => Calc();
            dtp.ValueChanged += (s, e) => { Reload(); Calc(); ShowPrev(); };
            cbB.SelectedIndexChanged += (s, e) => { Reload(); Calc(); ShowPrev(); };
            tCode.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; tL.Focus(); } };
            tL.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; tF.Focus(); } };
            tF.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Save(); } };
            g.CellContentClick += (s, e) => { if (e.RowIndex >= 0 && g.Columns[e.ColumnIndex].Name == "del") DeleteRow(e.RowIndex); };
            g.CellClick += (s, e) => { if (e.RowIndex >= 0 && g.Columns[e.ColumnIndex].Name != "del") ModifyRow(e.RowIndex); };
            Shown += (s, e) => tCode.Focus();
            Reload();
        }

        void AddBox(string title, int x, Label lb, int w)
        {
            var gb = new GroupBox { Text = title, Left = x, Top = 252, Width = w, Height = 100, BackColor = Color.Transparent };
            lb.Dock = DockStyle.Fill; lb.Font = UI.F(10);
            gb.Controls.Add(lb); Controls.Add(gb);
        }

        string Animal() { return cbA.SelectedIndex == 1 ? "COW" : "BUF"; }

        void OnCode()
        {
            int code; tName.Text = ""; lPrev.Text = "";
            if (!int.TryParse(tCode.Text, out code)) return;
            DataTable dt = Db.Q("SELECT name, milk_type FROM producers WHERE code=@c", "@c", code);
            if (dt.Rows.Count == 0) return;
            tName.Text = Convert.ToString(dt.Rows[0]["name"]);
            string mt = Convert.ToString(dt.Rows[0]["milk_type"]);
            if (mt == "गाय") cbA.SelectedIndex = 1; else if (mt == "म्हैस") cbA.SelectedIndex = 0;
            ShowPrev();
            if (chkPrev.Checked && editId == 0)
            {
                double? pf = PrevFat(code, Animal());
                if (pf != null) tF.Text = UI.N1(pf.Value);
            }
            Calc();
        }

        double? PrevFat(int code, string animal)
        {
            DataTable dt = Db.Q("SELECT fat FROM collection WHERE code=@c AND shift=@s AND animal=@a AND branch=@b AND c_date<@d ORDER BY c_date DESC LIMIT 1",
                "@c", code, "@s", shift, "@a", animal, "@b", cbB.Text, "@d", UI.D8(dtp.Value));
            if (dt.Rows.Count == 0) return null;
            return UI.Val(dt.Rows[0][0]);
        }

        // Previous litres and fat of this producer (cow and buffalo).
        void ShowPrev()
        {
            int code; lPrev.Text = "";
            if (!int.TryParse(tCode.Text, out code) || cbB.Text == "") return;
            string t = "मागील - ";
            foreach (string an in new string[] { "COW", "BUF" })
            {
                DataTable dt = Db.Q("SELECT litres, fat FROM collection WHERE code=@c AND shift=@s AND animal=@a AND branch=@b AND c_date<@d ORDER BY c_date DESC LIMIT 1",
                    "@c", code, "@s", shift, "@a", an, "@b", cbB.Text, "@d", UI.D8(dtp.Value));
                t += (an == "COW" ? "गाय" : "म्हैस") + ": " + (dt.Rows.Count > 0 ? "लिटर " + UI.N1(UI.Val(dt.Rows[0][0])) + " फॅट " + UI.N1(UI.Val(dt.Rows[0][1])) : "-") + "      ";
            }
            lPrev.Text = t;
        }

        void Calc()
        {
            tR.Text = ""; tA.Text = "";
            double f, l;
            if (cbB.Text == "" || !UI.Num(tF.Text, out f)) return;
            double? r = Db.RateFor(cbB.Text, Animal(), dtp.Value.Date, f);
            if (r == null) return;
            tR.Text = UI.N2(r.Value);
            if (UI.Num(tL.Text, out l)) tA.Text = UI.N2(Math.Round(r.Value * l, 2));
        }

        void ClearEntry()
        {
            editId = 0; btnSave.Text = "सेव";
            tCode.Text = ""; tName.Text = ""; tL.Text = ""; tF.Text = ""; tR.Text = ""; tA.Text = ""; lPrev.Text = "";
            tCode.Focus();
        }

        void Save()
        {
            int code;
            if (!int.TryParse(tCode.Text, out code) || tName.Text == "") { MessageBox.Show("उत्पादक सापडला नाही. कोड तपासा."); return; }
            double l, f;
            if (!UI.Num(tL.Text, out l) || l <= 0 || !UI.Num(tF.Text, out f)) { MessageBox.Show("वजन व फॅट बरोबर भरा."); return; }
            string an = Animal(), br = cbB.Text; DateTime d = dtp.Value.Date;
            double? r = Db.RateFor(br, an, d, f);
            if (r == null) { MessageBox.Show("या फॅटसाठी दर पत्रकात दर नाही. आधी दर पत्रक तपासा."); return; }
            double amt = Math.Round(r.Value * l, 2);
            if (editId > 0)
            {
                Db.X("UPDATE collection SET code=@c, animal=@a, litres=@l, fat=@f, rate=@r, amount=@m WHERE id=@i",
                    "@c", code, "@a", an, "@l", l, "@f", f, "@r", r.Value, "@m", amt, "@i", editId);
            }
            else
            {
                object ex = Db.S("SELECT id FROM collection WHERE c_date=@d AND shift=@s AND branch=@b AND code=@c AND animal=@a",
                    "@d", UI.D8(d), "@s", shift, "@b", br, "@c", code, "@a", an);
                if (ex != null)
                {
                    if (MessageBox.Show("या उत्पादकाची नोंद आधीच आहे. बदलायची?", "पुष्टी", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    Db.X("DELETE FROM collection WHERE id=@i", "@i", ex);
                }
                Db.X("INSERT INTO collection(c_date,shift,branch,code,animal,litres,fat,rate,amount) VALUES(@d,@s,@b,@c,@a,@l,@f,@r,@m)",
                    "@d", UI.D8(d), "@s", shift, "@b", br, "@c", code, "@a", an, "@l", l, "@f", f, "@r", r.Value, "@m", amt);
            }
            string name = tName.Text, animal = cbA.Text;
            Reload(); ClearEntry();
            if (MessageBox.Show("प्रिंट करायचे का?", "प्रिंट", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                Printer.PrintReceipt(this, UI.DMY(d), shift == "M" ? "सकाळ" : "सायंकाळ", code, name, animal, l, f, r.Value, amt);
            tCode.Focus();
        }

        void ModifyRow(int i)
        {
            if (MessageBox.Show("बदल करायचा का?", "बदल", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            DataGridViewRow r = g.Rows[i];
            editId = Convert.ToInt32(r.Cells["id"].Value);
            tCode.Text = Convert.ToString(r.Cells["code"].Value);
            cbA.SelectedIndex = Convert.ToString(r.Cells["a"].Value) == "COW" ? 1 : 0;
            tL.Text = UI.N1(UI.Val(r.Cells["litres"].Value));
            tF.Text = UI.N1(UI.Val(r.Cells["fat"].Value));
            btnSave.Text = "बदल";
            tL.Focus(); tL.SelectAll();
        }

        void DeleteRow(int i)
        {
            if (i < 0 || i >= g.Rows.Count) return;
            object id = g.Rows[i].Cells["id"].Value;
            if (MessageBox.Show("रेकॉर्ड काढायचा का?", "पुष्टी", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            Db.X("DELETE FROM collection WHERE id=@i", "@i", id);
            if (editId > 0) ClearEntry();
            Reload();
        }

        void NonDelivery()
        {
            DataTable dt = Db.Q("SELECT code AS 'कोड', name AS 'नाव' FROM producers WHERE (branch=@b OR branch IS NULL OR branch='') AND code NOT IN (SELECT code FROM collection WHERE c_date=@d AND shift=@s AND branch=@b) ORDER BY code",
                "@b", cbB.Text, "@d", UI.D8(dtp.Value), "@s", shift);
            GridDialog.Open(this, "न आलेले उत्पादक", dt);
        }

        void PrintList()
        {
            if (cur == null || cur.Rows.Count == 0) { MessageBox.Show("यादी रिकामी आहे."); return; }
            var t = new DataTable();
            foreach (string c in new string[] { "कोड", "नाव", "प्रकार", "लिटर", "फॅट", "दर", "रक्कम" }) t.Columns.Add(c);
            double tl = 0, ta = 0;
            foreach (DataRow r in cur.Rows)
            {
                t.Rows.Add(Convert.ToString(r["code"]), Convert.ToString(r["name"]), Convert.ToString(r["animal"]),
                    UI.N1(UI.Val(r["litres"])), UI.N1(UI.Val(r["fat"])), UI.N2(UI.Val(r["rate"])), UI.N2(UI.Val(r["amount"])));
                tl += UI.Val(r["litres"]); ta += UI.Val(r["amount"]);
            }
            t.Rows.Add("", "एकूण", "", UI.N1(tl), "", "", UI.N2(ta));
            Printer.Preview(this, Printer.TableDoc((shift == "M" ? "सकाळ संकलन यादी" : "सायंकाळ संकलन यादी") + " - " + UI.DMY(dtp.Value) + " - " + cbB.Text, t));
        }

        static string Sum(int n, double l, double a, double fw)
        {
            return "सदस्य: " + n + "\r\nलिटर: " + UI.N1(l) + "    रक्कम: " + UI.N2(a) + "\r\nस. फॅट: " + (l > 0 ? UI.N2(fw / l) : "0") + "    स. दर: " + (l > 0 ? UI.N2(a / l) : "0");
        }

        void Reload()
        {
            if (cbB.Text == "") return;
            DataTable dt = Db.Q("SELECT c.id AS id, c.code AS code, p.name AS name, CASE c.animal WHEN 'COW' THEN 'गाय' ELSE 'म्हैस' END AS animal, c.animal AS a, c.litres AS litres, c.fat AS fat, c.rate AS rate, c.amount AS amount FROM collection c LEFT JOIN producers p ON p.code = c.code WHERE c.c_date=@d AND c.shift=@s AND c.branch=@b ORDER BY c.id DESC",
                "@d", UI.D8(dtp.Value), "@s", shift, "@b", cbB.Text);
            cur = dt;
            g.DataSource = dt;
            if (!g.Columns.Contains("del"))
                g.Columns.Add(new DataGridViewButtonColumn { Name = "del", HeaderText = "आटो", Text = "✖", UseColumnTextForButtonValue = true, FillWeight = 30 });
            g.Columns["id"].Visible = false; g.Columns["a"].Visible = false;
            g.Columns["code"].HeaderText = "कोड"; g.Columns["name"].HeaderText = "नाव"; g.Columns["animal"].HeaderText = "प्रकार";
            g.Columns["litres"].HeaderText = "लिटर"; g.Columns["fat"].HeaderText = "फॅट"; g.Columns["rate"].HeaderText = "दर"; g.Columns["amount"].HeaderText = "रक्कम";
            double[] l = new double[2], a = new double[2], fw = new double[2];
            var hs = new HashSet<int>[] { new HashSet<int>(), new HashSet<int>() };
            var all = new HashSet<int>();
            foreach (DataRow r in dt.Rows)
            {
                int i = Convert.ToString(r["a"]) == "BUF" ? 0 : 1;
                double li = UI.Val(r["litres"]);
                l[i] += li; a[i] += UI.Val(r["amount"]); fw[i] += UI.Val(r["fat"]) * li;
                int code = Convert.ToInt32(r["code"]);
                hs[i].Add(code); all.Add(code);
            }
            sB.Text = Sum(hs[0].Count, l[0], a[0], fw[0]);
            sC.Text = Sum(hs[1].Count, l[1], a[1], fw[1]);
            sT.Text = "एकूण सदस्य: " + all.Count + "\r\nएकूण लिटर: " + UI.N1(l[0] + l[1]) + "\r\nएकूण रक्कम: " + UI.N2(a[0] + a[1]);
        }
    }
}
