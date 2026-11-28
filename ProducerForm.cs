using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Producer master form (like Dairy Ultra Pro): all details, new / modify / delete.
    class ProducerForm : Form
    {
        static readonly string[] Names = { "code", "name", "name_en", "address", "phone", "mobile", "bank", "account", "ifsc", "bank_branch", "route", "milk_type", "branch", "status", "taluka", "district", "pin", "member_type", "class", "shares", "email", "ac_type", "rfid", "short_name", "aadhaar", "rate_group", "dpu_id" };
        Dictionary<string, Control> c = new Dictionary<string, Control>();
        DataGridView g = UI.Grid();
        bool isNew = true;
        Label lMode = new Label { Left = 20, Top = 435, AutoSize = true, BackColor = Color.Transparent, ForeColor = UI.Blue, Font = UI.F(11, true) };

        TextBox T(string key, string label, int lx, int cx, int y, int w, bool multi = false)
        {
            Controls.Add(UI.Lbl(label, lx, y));
            var t = new TextBox { Left = cx, Top = y, Width = w };
            if (multi) { t.Multiline = true; t.Height = 52; t.ScrollBars = ScrollBars.Vertical; }
            Controls.Add(t); c[key] = t; return t;
        }

        ComboBox C(string key, string label, int lx, int cx, int y, int w, bool editable, params string[] items)
        {
            Controls.Add(UI.Lbl(label, lx, y));
            var b = new ComboBox { Left = cx, Top = y, Width = w, DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList };
            b.Items.AddRange(items);
            Controls.Add(b); c[key] = b; return b;
        }

        public ProducerForm()
        {
            UI.Setup(this, "उत्पादक मास्टर", 1100, 740);
            Controls.Add(UI.Title("उत्पादक मास्टर", 1100));
            T("code", "कोड नं.", 20, 130, 55, 90);
            T("name", "मराठी नाव", 20, 130, 93, 300);
            T("name_en", "English नाव", 20, 130, 131, 300);
            T("address", "पत्ता", 20, 130, 169, 300, true);
            T("taluka", "तालुका", 20, 130, 231, 300);
            T("district", "जिल्हा", 20, 130, 269, 300);
            T("pin", "पिन कोड", 20, 130, 307, 120);
            T("email", "ई-मेल", 20, 130, 345, 300);
            T("aadhaar", "आधार नं.", 20, 130, 383, 300);
            T("phone", "फोन १", 450, 570, 55, 220);
            T("mobile", "मोबाईल नं.", 450, 570, 93, 220);
            C("bank", "बँकेचे नाव", 450, 570, 131, 220, true);
            T("account", "बँक खाते नं.", 450, 570, 169, 220);
            T("bank_branch", "बँक शाखा", 450, 570, 207, 220);
            T("ifsc", "IFSC", 450, 570, 245, 220);
            T("ac_type", "A/c Type", 450, 570, 283, 220);
            T("shares", "शेअर्स", 450, 570, 321, 220);
            T("short_name", "Short Name", 450, 570, 359, 220);
            C("branch", "सेंटर", 810, 900, 55, 180, false);
            C("route", "रूट", 810, 900, 93, 180, true);
            T("rate_group", "दर ग्रुप", 810, 900, 131, 180);
            T("rfid", "RFID", 810, 900, 169, 180);
            T("dpu_id", "Dpu Cow id", 810, 900, 207, 180);
            C("status", "स्टेटस", 810, 900, 245, 180, false, "चालू", "बंद");
            C("milk_type", "दुधाचे प्रकार", 810, 900, 283, 180, false, "गाय", "म्हैस", "गाय व म्हैस");
            C("member_type", "सभासद प्रकार", 810, 900, 321, 180, false, "सभासद", "बिगर सभासद");
            C("class", "वर्ग", 810, 900, 359, 180, false, "अ वर्ग", "ब वर्ग");

            var cbBranch = (ComboBox)c["branch"];
            foreach (DataRow r in Db.Q("SELECT name FROM branches ORDER BY name").Rows) cbBranch.Items.Add(Convert.ToString(r[0]));

            Controls.Add(lMode);
            Controls.Add(UI.Bt("नविन", 20, 470, 110, (s, e) => NewEntry()));
            Controls.Add(UI.Bt("सेव", 140, 470, 110, (s, e) => Save()));
            Controls.Add(UI.Bt("काढा", 260, 470, 110, (s, e) => Del()));
            Controls.Add(UI.Bt("रद्द", 380, 470, 110, (s, e) => NewEntry()));
            Controls.Add(UI.Bt("बाहेर", 500, 470, 110, (s, e) => Close()));
            g.SetBounds(20, 520, 1060, 200);
            g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            g.CellClick += (s, e) => { if (e.RowIndex >= 0) LoadRow(Convert.ToInt32(g.Rows[e.RowIndex].Cells["code"].Value)); };
            Controls.Add(g);
            Reload();
            NewEntry();
        }

        void FillDistinct(string key, string col)
        {
            var cb = (ComboBox)c[key];
            cb.Items.Clear();
            foreach (DataRow r in Db.Q("SELECT DISTINCT " + col + " FROM producers WHERE " + col + " IS NOT NULL AND " + col + " <> '' ORDER BY " + col).Rows)
                cb.Items.Add(Convert.ToString(r[0]));
        }

        void NewEntry()
        {
            foreach (string k in Names) c[k].Text = "";
            FillDistinct("bank", "bank"); FillDistinct("route", "route");
            long max = Convert.ToInt64(Db.D("SELECT COALESCE(MAX(code),0) FROM producers"));
            c["code"].Text = (max + 1).ToString();
            var cbB = (ComboBox)c["branch"]; if (cbB.Items.Count > 0) cbB.SelectedIndex = 0;
            ((ComboBox)c["status"]).SelectedIndex = 0;
            ((ComboBox)c["milk_type"]).SelectedIndex = 1;
            ((ComboBox)c["member_type"]).SelectedIndex = 0;
            ((ComboBox)c["class"]).SelectedIndex = 0;
            ((TextBox)c["code"]).ReadOnly = false;
            isNew = true; lMode.Text = "नवीन उत्पादक";
            c["name"].Focus();
        }

        void LoadRow(int code)
        {
            DataTable dt = Db.Q("SELECT * FROM producers WHERE code=@c", "@c", code);
            if (dt.Rows.Count == 0) return;
            DataRow r = dt.Rows[0];
            foreach (string k in Names)
                c[k].Text = (dt.Columns.Contains(k) && r[k] != DBNull.Value) ? Convert.ToString(r[k]) : "";
            ((TextBox)c["code"]).ReadOnly = true;
            isNew = false; lMode.Text = "बदल - कोड " + code;
        }

        void Save()
        {
            int code;
            if (!int.TryParse(c["code"].Text, out code) || code <= 0) { MessageBox.Show("कोड नंबर बरोबर भरा."); return; }
            if (c["name"].Text.Trim() == "") { MessageBox.Show("मराठी नाव भरा."); return; }
            if (c["milk_type"].Text == "") { MessageBox.Show("दुधाचा प्रकार निवडा."); return; }
            if (isNew && Convert.ToInt64(Db.S("SELECT COUNT(*) FROM producers WHERE code=@c", "@c", code)) > 0) { MessageBox.Show("हा कोड आधीच वापरला आहे."); return; }
            var p = new object[Names.Length * 2];
            for (int i = 0; i < Names.Length; i++)
            {
                p[2 * i] = "@" + Names[i];
                p[2 * i + 1] = Names[i] == "code" ? (object)code : c[Names[i]].Text.Trim();
            }
            string cols = string.Join(",", Names), pars = "@" + string.Join(",@", Names);
            try { Db.X("INSERT OR REPLACE INTO producers(" + cols + ") VALUES(" + pars + ")", p); }
            catch (Exception ex) { MessageBox.Show("त्रुटी: " + ex.Message); return; }
            MessageBox.Show("जतन झाले.");
            Reload(); NewEntry();
        }

        void Del()
        {
            int code;
            if (!int.TryParse(c["code"].Text, out code) || isNew) { MessageBox.Show("आधी यादीतून उत्पादक निवडा."); return; }
            if (MessageBox.Show("खात्रीने काढायचे?", "पुष्टी", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            Db.X("DELETE FROM producers WHERE code=@c", "@c", code);
            Reload(); NewEntry();
        }

        void Reload()
        {
            g.DataSource = Db.Q("SELECT code, name, mobile, milk_type, branch, status FROM producers ORDER BY code");
            g.Columns["code"].HeaderText = "कोड"; g.Columns["name"].HeaderText = "नाव"; g.Columns["mobile"].HeaderText = "मोबाईल";
            g.Columns["milk_type"].HeaderText = "दूध प्रकार"; g.Columns["branch"].HeaderText = "सेंटर"; g.Columns["status"].HeaderText = "स्टेटस";
        }
    }
}
