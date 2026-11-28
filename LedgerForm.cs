using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Nave (debit) / Jama (credit) / member payment entries per producer.
    class LedgerForm : Form
    {
        string kind;
        DateTimePicker dtp = UI.Dtp(110, 55, 140);
        TextBox tCode = UI.Tb(110, 100, 90), tName = UI.Tb(260, 100, 300), tAmt = UI.Tb(400, 145, 110), tRem = UI.Tb(600, 145, 330);
        ComboBox cbHead = new ComboBox { Left = 110, Top = 145, Width = 200, DropDownStyle = ComboBoxStyle.DropDown };
        Label lBal = new Label { Left = 580, Top = 104, AutoSize = true, BackColor = Color.Transparent, ForeColor = UI.Blue };
        DataGridView g = UI.Grid();

        public LedgerForm(string kind)
        {
            this.kind = kind;
            string title = kind == "N" ? "नावे" : (kind == "J" ? "जमा" : "सभासद पेमेंट");
            UI.Setup(this, title, 1000, 650);
            tName.ReadOnly = true;
            cbHead.Items.AddRange(new object[] { "पशुखाद्य", "अॅडव्हान्स", "उचल", "ठेव", "बिल पेमेंट", "इतर" });
            cbHead.Text = kind == "P" ? "बिल पेमेंट" : "उचल";
            Controls.Add(UI.Title(title, 1000));
            Controls.Add(UI.Lbl("दिनांक", 20, 55)); Controls.Add(dtp);
            Controls.Add(UI.Lbl("कोड", 20, 100)); Controls.Add(tCode);
            Controls.Add(UI.Lbl("नाव", 210, 100)); Controls.Add(tName); Controls.Add(lBal);
            Controls.Add(UI.Lbl("तपशील", 20, 145)); Controls.Add(cbHead);
            Controls.Add(UI.Lbl("रक्कम", 330, 145)); Controls.Add(tAmt);
            Controls.Add(UI.Lbl("शेरा", 530, 145)); Controls.Add(tRem);
            Controls.Add(UI.Bt("जतन करा", 20, 195, 120, (s, e) => Save()));
            Controls.Add(UI.Bt("काढा", 150, 195, 100, (s, e) => Del()));
            Controls.Add(UI.Bt("बाहेर", 260, 195, 100, (s, e) => Close()));
            g.SetBounds(20, 245, 960, 385); g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(g);
            tCode.TextChanged += (s, e) => OnCode();
            tAmt.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Save(); } };
            Reload();
        }

        void OnCode()
        {
            int c; tName.Text = ""; lBal.Text = "";
            if (!int.TryParse(tCode.Text, out c)) return;
            DataTable dt = Db.Q("SELECT name FROM producers WHERE code=@c", "@c", c);
            if (dt.Rows.Count == 0) return;
            tName.Text = Convert.ToString(dt.Rows[0][0]);
            double bal = Db.D("SELECT COALESCE(SUM(CASE kind WHEN 'N' THEN amount WHEN 'J' THEN -amount ELSE 0 END),0) FROM ledger WHERE code=@c", "@c", c);
            lBal.Text = "येणे बाकी: " + UI.N2(bal);
        }

        void Save()
        {
            int code; double amt;
            if (!int.TryParse(tCode.Text, out code) || tName.Text == "") { MessageBox.Show("उत्पादक सापडला नाही. कोड तपासा."); return; }
            if (!UI.Num(tAmt.Text, out amt) || amt <= 0) { MessageBox.Show("रक्कम बरोबर भरा."); return; }
            Db.X("INSERT INTO ledger(l_date,code,kind,head,amount,remark) VALUES(@d,@c,@k,@h,@a,@r)",
                "@d", UI.D8(dtp.Value), "@c", code, "@k", kind, "@h", cbHead.Text, "@a", amt, "@r", tRem.Text);
            tAmt.Text = ""; tRem.Text = ""; OnCode(); Reload(); tCode.Focus(); tCode.SelectAll();
        }

        void Del()
        {
            if (g.CurrentRow == null) return;
            if (MessageBox.Show("खात्रीने काढायचे?", "पुष्टी", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            Db.X("DELETE FROM ledger WHERE id=@i", "@i", g.CurrentRow.Cells["id"].Value);
            OnCode(); Reload();
        }

        void Reload()
        {
            DataTable dt = Db.Q("SELECT l.id AS id, l.l_date AS d, l.code AS code, p.name AS name, l.head AS head, l.amount AS amount, l.remark AS remark FROM ledger l LEFT JOIN producers p ON p.code=l.code WHERE l.kind=@k ORDER BY l.id DESC LIMIT 300", "@k", kind);
            g.DataSource = dt;
            g.Columns["id"].Visible = false;
            g.Columns["d"].HeaderText = "दिनांक"; g.Columns["code"].HeaderText = "कोड"; g.Columns["name"].HeaderText = "नाव";
            g.Columns["head"].HeaderText = "तपशील"; g.Columns["amount"].HeaderText = "रक्कम"; g.Columns["remark"].HeaderText = "शेरा";
        }
    }
}
