using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Milk sales: local customers (morning / evening) and sangh (dairy union) sales.
    class SalesForm : Form
    {
        string shift, kind;
        DateTimePicker dtp = UI.Dtp(110, 55, 140);
        ComboBox cbC = new ComboBox { Left = 110, Top = 100, Width = 260, DropDownStyle = ComboBoxStyle.DropDown };
        TextBox tL = UI.Tb(110, 145, 100), tR = UI.Tb(290, 145, 100), tA = UI.Tb(480, 145, 120);
        Label lTot = new Label { Left = 20, Top = 600, Width = 900, Height = 30, Font = UI.F(12, true), BackColor = Color.Transparent };
        DataGridView g = UI.Grid();

        public SalesForm(string shift, string kind)
        {
            this.shift = shift; this.kind = kind;
            string title = kind == "SANGH" ? "संघ दूध विक्री" : (shift == "M" ? "सकाळ दूध विक्री" : "सायंकाळ विक्री");
            UI.Setup(this, title, 1000, 650);
            tA.ReadOnly = true;
            foreach (DataRow r in Db.Q("SELECT name FROM customers ORDER BY name").Rows) cbC.Items.Add(Convert.ToString(r[0]));
            if (kind == "SANGH") cbC.Text = "संघ";
            Controls.Add(UI.Title(title, 1000));
            Controls.Add(UI.Lbl("दिनांक", 20, 55)); Controls.Add(dtp);
            Controls.Add(UI.Lbl("ग्राहक", 20, 100)); Controls.Add(cbC);
            Controls.Add(UI.Lbl("लिटर", 20, 145)); Controls.Add(tL);
            Controls.Add(UI.Lbl("दर", 240, 145)); Controls.Add(tR);
            Controls.Add(UI.Lbl("रक्कम", 410, 145)); Controls.Add(tA);
            Controls.Add(UI.Bt("जतन करा", 20, 195, 120, (s, e) => Save()));
            Controls.Add(UI.Bt("काढा", 150, 195, 100, (s, e) => Del()));
            Controls.Add(UI.Bt("बाहेर", 260, 195, 100, (s, e) => Close()));
            g.SetBounds(20, 245, 960, 345); g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lTot.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(g); Controls.Add(lTot);
            tL.TextChanged += (s, e) => Calc(); tR.TextChanged += (s, e) => Calc();
            dtp.ValueChanged += (s, e) => Reload();
            tR.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Save(); } };
            Reload();
        }

        void Calc()
        {
            double l, r; tA.Text = "";
            if (UI.Num(tL.Text, out l) && UI.Num(tR.Text, out r)) tA.Text = UI.N2(Math.Round(l * r, 2));
        }

        void Save()
        {
            double l, r;
            if (!UI.Num(tL.Text, out l) || l <= 0 || !UI.Num(tR.Text, out r) || r <= 0) { MessageBox.Show("लिटर व दर बरोबर भरा."); return; }
            if (cbC.Text.Trim() == "") { MessageBox.Show("ग्राहकाचे नाव भरा."); return; }
            Db.X("INSERT INTO sales(s_date,shift,kind,customer,litres,rate,amount) VALUES(@d,@s,@k,@c,@l,@r,@a)",
                "@d", UI.D8(dtp.Value), "@s", shift, "@k", kind, "@c", cbC.Text.Trim(), "@l", l, "@r", r, "@a", Math.Round(l * r, 2));
            tL.Text = ""; Reload(); tL.Focus();
        }

        void Del()
        {
            if (g.CurrentRow == null) return;
            if (MessageBox.Show("खात्रीने काढायचे?", "पुष्टी", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            Db.X("DELETE FROM sales WHERE id=@i", "@i", g.CurrentRow.Cells["id"].Value);
            Reload();
        }

        void Reload()
        {
            DataTable dt = Db.Q("SELECT id, customer, litres, rate, amount FROM sales WHERE s_date=@d AND shift=@s AND kind=@k ORDER BY id DESC",
                "@d", UI.D8(dtp.Value), "@s", shift, "@k", kind);
            g.DataSource = dt;
            g.Columns["id"].Visible = false;
            g.Columns["customer"].HeaderText = "ग्राहक"; g.Columns["litres"].HeaderText = "लिटर";
            g.Columns["rate"].HeaderText = "दर"; g.Columns["amount"].HeaderText = "रक्कम";
            double l = 0, a = 0;
            foreach (DataRow r in dt.Rows) { l += UI.Val(r["litres"]); a += UI.Val(r["amount"]); }
            lTot.Text = "एकूण लिटर: " + UI.N1(l) + "      एकूण रक्कम: " + UI.N2(a);
        }
    }
}
