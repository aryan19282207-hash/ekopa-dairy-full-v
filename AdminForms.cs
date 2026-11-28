using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Add / remove login users.
    class UsersForm : Form
    {
        TextBox tU = UI.Tb(110, 55, 180), tP = UI.Tb(400, 55, 180);
        ComboBox cbR = UI.Cb(660, 55, 120);
        DataGridView g = UI.Grid();

        public UsersForm()
        {
            UI.Setup(this, "वापरकर्ते", 900, 500);
            tP.UseSystemPasswordChar = true;
            cbR.Items.AddRange(new object[] { "Operator", "Admin" }); cbR.SelectedIndex = 0;
            Controls.Add(UI.Title("वापरकर्ते", 900));
            Controls.Add(UI.Lbl("वापरकर्ता", 20, 55)); Controls.Add(tU);
            Controls.Add(UI.Lbl("पासवर्ड", 310, 55)); Controls.Add(tP);
            Controls.Add(UI.Lbl("भूमिका", 595, 55)); Controls.Add(cbR);
            Controls.Add(UI.Bt("जतन करा", 20, 100, 120, (s, e) => Add()));
            Controls.Add(UI.Bt("काढा", 150, 100, 100, (s, e) => Del()));
            Controls.Add(UI.Bt("बाहेर", 260, 100, 100, (s, e) => Close()));
            g.SetBounds(20, 150, 860, 330); g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(g);
            Reload();
        }

        void Add()
        {
            string u = tU.Text.Trim();
            if (u == "" || tP.Text.Length < 4) { MessageBox.Show("नाव भरा व पासवर्ड किमान 4 अक्षरे ठेवा."); return; }
            try
            {
                Db.X("INSERT OR REPLACE INTO users(id, username, password, role) VALUES((SELECT id FROM users WHERE username=@u), @u, @p, @r)",
                    "@u", u, "@p", Db.Hash(tP.Text), "@r", cbR.Text);
                tU.Text = ""; tP.Text = ""; Reload();
            }
            catch (Exception ex) { MessageBox.Show("त्रुटी: " + ex.Message); }
        }

        void Del()
        {
            if (g.CurrentRow == null) return;
            string u = Convert.ToString(g.CurrentRow.Cells["username"].Value);
            if (u == "admin") { MessageBox.Show("admin काढता येत नाही."); return; }
            if (MessageBox.Show("खात्रीने काढायचे?", "पुष्टी", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            Db.X("DELETE FROM users WHERE username=@u", "@u", u);
            Reload();
        }

        void Reload()
        {
            g.DataSource = Db.Q("SELECT username, role FROM users ORDER BY id");
            g.Columns["username"].HeaderText = "वापरकर्ता"; g.Columns["role"].HeaderText = "भूमिका";
        }
    }

    // Dairy name, logo and printers.
    class SettingsForm : Form
    {
        TextBox tName = UI.Tb(200, 70, 470);
        ComboBox cbBill = UI.PrinterCb(200, 120, 470, "bill_printer");
        ComboBox cbRec = UI.PrinterCb(200, 165, 330, "receipt_printer");
        ComboBox cbMm = UI.Cb(550, 165, 120);

        public SettingsForm()
        {
            UI.Setup(this, "सेटिंग", 700, 330);
            tName.Text = UI.Dairy;
            cbMm.Items.AddRange(new object[] { "58 mm", "80 mm" });
            cbMm.SelectedIndex = Db.Setting("receipt_mm", "58") == "80" ? 1 : 0;
            cbMm.SelectedIndexChanged += (s, e) => Db.SetSetting("receipt_mm", cbMm.SelectedIndex == 1 ? "80" : "58");
            Controls.Add(UI.Title("सेटिंग", 700));
            Controls.Add(UI.Lbl("डेअरीचे नाव", 20, 70)); Controls.Add(tName);
            Controls.Add(UI.Lbl("बिल प्रिंटर (A4)", 20, 120)); Controls.Add(cbBill);
            Controls.Add(UI.Lbl("पावती प्रिंटर", 20, 165)); Controls.Add(cbRec); Controls.Add(cbMm);
            Controls.Add(UI.Bt("जतन करा", 20, 230, 120, (s, e) =>
            {
                Db.SetSetting("dairy", tName.Text.Trim());
                MessageBox.Show("जतन झाले. बिल / पावतीवर नवीन नाव दिसेल.");
            }));
            Controls.Add(UI.Bt("लोगो बदला", 150, 230, 140, (s, e) => ChangeLogo()));
            Controls.Add(UI.Bt("मूळ लोगो", 300, 230, 120, (s, e) => ResetLogo()));
            Controls.Add(UI.Bt("बंद", 430, 230, 100, (s, e) => Close()));
        }

        void ChangeLogo()
        {
            using (var o = new OpenFileDialog { Filter = "Image|*.png;*.jpg;*.jpeg;*.bmp" })
            {
                if (o.ShowDialog() != DialogResult.OK) return;
                try
                {
                    File.Copy(o.FileName, Path.Combine(Db.Folder, "logo.png"), true);
                    UI.ResetLogo();
                    MessageBox.Show("लोगो बदलला. बिल / पावतीवर नवीन लोगो दिसेल.");
                }
                catch (Exception ex) { MessageBox.Show("त्रुटी: " + ex.Message); }
            }
        }

        void ResetLogo()
        {
            try { File.Delete(Path.Combine(Db.Folder, "logo.png")); UI.ResetLogo(); MessageBox.Show("मूळ लोगो परत आला."); }
            catch (Exception ex) { MessageBox.Show("त्रुटी: " + ex.Message); }
        }
    }
}
