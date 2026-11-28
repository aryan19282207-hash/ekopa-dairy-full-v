using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Globalization;
using System.Windows.Forms;
namespace EkopaDairy
{
    class MainForm : Form
    {
        static readonly string[][] Groups = {
            new[] { "मास्टर", "उत्पादक मास्टर|prod", "शाखा मास्टर|branch", "ग्राहक मास्टर|cust", "दर पत्रक|rate" },
            new[] { "दैनिक व्यवहार", "नावे|nave", "जमा|jama", "सभासद पेमेंट|pay" },
            new[] { "दैनिक संकलन", "सकाळ संकलन|mor", "सायंकाळ संकलन|eve", "बिल प्रोसेस|bp", "बिल प्रिंट|bpr" },
            new[] { "दैनिक विक्री", "सकाळ दूध विक्री|salm", "सायंकाळ विक्री|sale", "संघ दूध विक्री|sangh" },
            new[] { "रिपोर्ट", "डेअरी रजिस्टर|reg", "येणे बाकी|due" } };
        static readonly string[] Side = {
            "सकाळ संकलन|mor", "सायंकाळ संकलन|eve", "बिल कपात|bp", "बिल प्रोसेस|bp", "बिल प्रिंट|bpr",
            "नावे|nave", "जमा|jama", "सकाळ दूध विक्री|salm", "सायंकाळ विक्री|sale", "सभासद पेमेंट|pay",
            "संघ दूध विक्री|sangh", "येणे बाकी|due", "डेअरी रजिस्टर|reg", "दर पत्रक|rate" };
        const string AdminKeys = "|prod|branch|cust|rate|";

        public MainForm()
        {
            Text = "Ekopa Dudh Dairy Pro - " + Session.User + " (" + Session.Role + ")";
            Font = new Font("Mangal", 13f);
            WindowState = FormWindowState.Maximized;
            BackColor = UI.Win2;

            var pic = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = UI.Logo(), BackColor = Color.White };
            var side = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 230, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(6) };
            var tree = new TreeView { Dock = DockStyle.Left, Width = 240, Font = new Font("Mangal", 12f) };
            var head = new Label { Dock = DockStyle.Top, Height = 40, Text = "  " + UI.Dairy, Font = new Font("Mangal", 14f, FontStyle.Bold), BackColor = Color.FromArgb(236, 236, 236), TextAlign = ContentAlignment.MiddleLeft };
            var status = new Label { Dock = DockStyle.Bottom, Height = 28, Text = "  User: " + Session.User + "   |   Version 1.0   |   Marathi", Font = new Font("Mangal", 10f), BackColor = Color.FromArgb(236, 236, 236), TextAlign = ContentAlignment.MiddleLeft };
            var menu = new MenuStrip { Font = new Font("Mangal", 11f) };
            var mf = new ToolStripMenuItem("फाईल");
            mf.DropDownItems.Add("बॅकअप घ्या", null, (s, e) => Backup());
            mf.DropDownItems.Add("रिस्टोअर (बॅकअप परत आणा)", null, (s, e) => Restore());
            mf.DropDownItems.Add("बाहेर", null, (s, e) => Close());
            var mu = new ToolStripMenuItem("उपयुक्तता");
            mu.DropDownItems.Add("वापरकर्ते", null, (s, e) => { if (AdminOnly()) Open(new UsersForm()); });
            mu.DropDownItems.Add("सेटिंग / लोगो", null, (s, e) => { if (AdminOnly()) Open(new SettingsForm()); });
            menu.Items.Add(mf); menu.Items.Add(mu);
            MainMenuStrip = menu;
            // The Fill control is added first so it is docked last.
            Controls.Add(pic); Controls.Add(side); Controls.Add(tree); Controls.Add(head); Controls.Add(menu); Controls.Add(status);

            foreach (var g in Groups)
            {
                var n = tree.Nodes.Add(g[0]);
                for (int i = 1; i < g.Length; i++) { var p = g[i].Split('|'); var k = n.Nodes.Add(p[0]); k.Tag = p[1]; }
                n.Expand();
            }
            tree.NodeMouseClick += (s, e) => { if (e.Node.Tag != null) Go((string)e.Node.Tag); };

            foreach (var s in Side)
            {
                var p = s.Split('|'); string key = p[1];
                var b = UI.Btn(p[0], (x, y) => Go(key));
                b.AutoSize = false; b.Width = 200; b.Height = 40;
                side.Controls.Add(b);
            }
            var ex = UI.Btn("बाहेर", (x, y) => Close());
            ex.AutoSize = false; ex.Width = 200; ex.Height = 40; ex.BackColor = Color.FromArgb(198, 40, 40); ex.ForeColor = Color.White;
            side.Controls.Add(ex);
            FormClosing += (s, e) => Db.AutoBackup();
        }

        bool AdminOnly()
        {
            if (Session.Role == "Admin") return true;
            MessageBox.Show("हा भाग फक्त Admin साठी आहे.");
            return false;
        }

        void Open(Form f)
        {
            using (f) f.ShowDialog(this);
        }

        void Go(string key)
        {
            if (AdminKeys.Contains("|" + key + "|") && !AdminOnly()) return;
            switch (key)
            {
                case "prod": Open(new ProducerForm()); break;
                case "branch":
                    Open(new MasterForm("शाखा मास्टर", "branches", "name", new Dictionary<string, string> { { "name", "शाखेचे नाव" } }));
                    break;
                case "cust":
                    Open(new MasterForm("ग्राहक मास्टर", "customers", "name", new Dictionary<string, string> {
                        { "name", "नाव" }, { "mobile", "मोबाईल" }, { "route", "रूट" } }));
                    break;
                case "rate": Open(new RateChartForm()); break;
                case "mor": Open(new CollectionForm("M")); break;
                case "eve": Open(new CollectionForm("E")); break;
                case "bp": Open(new BillProcessForm()); break;
                case "bpr": Open(new BillPrintForm()); break;
                case "nave": Open(new LedgerForm("N")); break;
                case "jama": Open(new LedgerForm("J")); break;
                case "pay": Open(new LedgerForm("P")); break;
                case "salm": Open(new SalesForm("M", "LOCAL")); break;
                case "sale": Open(new SalesForm("E", "LOCAL")); break;
                case "sangh": Open(new SalesForm("M", "SANGH")); break;
                case "reg": Open(new RegisterForm()); break;
                case "due":
                    GridDialog.Open(this, "येणे बाकी (उत्पादक)", Db.Q("SELECT l.code AS 'कोड', p.name AS 'नाव', ROUND(SUM(CASE l.kind WHEN 'N' THEN l.amount WHEN 'J' THEN -l.amount ELSE 0 END),2) AS 'येणे बाकी' FROM ledger l LEFT JOIN producers p ON p.code=l.code GROUP BY l.code HAVING SUM(CASE l.kind WHEN 'N' THEN l.amount WHEN 'J' THEN -l.amount ELSE 0 END) <> 0 ORDER BY l.code"));
                    break;
            }
        }

        void Backup()
        {
            using (var sd = new SaveFileDialog { Filter = "Dairy backup|*.db", FileName = "dairy_backup_" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".db" })
            {
                if (sd.ShowDialog() != DialogResult.OK) return;
                try { File.Copy(Db.FilePath, sd.FileName, true); MessageBox.Show("बॅकअप तयार झाला."); }
                catch (Exception ex) { MessageBox.Show("त्रुटी: " + ex.Message); }
            }
        }

        void Restore()
        {
            if (!AdminOnly()) return;
            using (var o = new OpenFileDialog { Filter = "Dairy backup|*.db" })
            {
                if (o.ShowDialog() != DialogResult.OK) return;
                if (MessageBox.Show("सध्याचा सर्व डेटा बदलला जाईल. पुढे जायचे?", "पुष्टी", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                try
                {
                    System.Data.SQLite.SQLiteConnection.ClearAllPools();
                    File.Copy(o.FileName, Db.FilePath, true);
                    MessageBox.Show("रिस्टोअर झाले. सॉफ्टवेअर बंद करून पुन्हा उघडा.");
                    Application.Exit();
                }
                catch (Exception ex) { MessageBox.Show("त्रुटी: " + ex.Message); }
            }
        }
    }
}
