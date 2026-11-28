using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
namespace EkopaDairy
{
    class LoginForm : Form
    {
        TextBox u = new TextBox(), p = new TextBox();
        public LoginForm()
        {
            Text = "Ekopa Dudh Dairy Pro - लॉगिन";
            Font = new Font("Mangal", 13f);
            ClientSize = new Size(760, 400);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UI.Win;
            p.UseSystemPasswordChar = true;
            var left = new Panel { Left = 0, Top = 0, Width = 340, Height = 400, BackColor = Color.White };
            left.Controls.Add(new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = UI.Logo() });
            var t = new Label { Text = "Welcome to Dairy", Font = new Font("Mangal", 18f, FontStyle.Bold), ForeColor = UI.Blue, AutoSize = true, Left = 380, Top = 30 };
            var note = new Label { Text = "येथे तुम्ही डेअरीचे सर्व व्यवहार सांभाळू शकता.", Font = new Font("Mangal", 11f), AutoSize = true, Left = 380, Top = 80 };
            var l1 = new Label { Text = "वापरकर्ता", AutoSize = true, Left = 380, Top = 125 };
            var l2 = new Label { Text = "पासवर्ड", AutoSize = true, Left = 380, Top = 205 };
            u.SetBounds(380, 155, 320, 32); p.SetBounds(380, 235, 320, 32);
            var ok = new Button { Text = "लॉगिन", Left = 380, Top = 295, Width = 150, Height = 44, BackColor = Color.FromArgb(236, 236, 236), FlatStyle = FlatStyle.Flat };
            var ex = new Button { Text = "बाहेर", Left = 550, Top = 295, Width = 150, Height = 44, BackColor = Color.FromArgb(236, 236, 236), FlatStyle = FlatStyle.Flat };
            ok.Click += (s, e) => TryLogin();
            ex.Click += (s, e) => { DialogResult = DialogResult.Cancel; };
            AcceptButton = ok;
            Controls.AddRange(new Control[] { left, t, note, l1, l2, u, p, ok, ex });
        }
        void TryLogin()
        {
            try
            {
                DataTable dt = Db.Q("SELECT role FROM users WHERE username=@u AND password=@p", "@u", u.Text.Trim(), "@p", Db.Hash(p.Text));
                if (dt.Rows.Count == 0) { MessageBox.Show("वापरकर्ता किंवा पासवर्ड चुकीचा आहे."); return; }
                Session.User = u.Text.Trim(); Session.Role = Convert.ToString(dt.Rows[0][0]);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { MessageBox.Show("त्रुटी: " + ex.Message); }
        }
    }
}
