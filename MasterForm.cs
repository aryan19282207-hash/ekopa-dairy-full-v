using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Generic editable master: add / edit / delete rows directly in the grid.
    class MasterForm : Form
    {
        DataGridView g = new DataGridView();
        SQLiteDataAdapter ad; DataTable dt; string sql; Dictionary<string, string> hdr;
        public MasterForm(string title, string table, string order, Dictionary<string, string> headers)
        {
            UI.Setup(this, title, 1000, 600);
            hdr = headers; sql = "SELECT * FROM " + table + " ORDER BY " + order;
            g.Dock = DockStyle.Fill; g.AllowUserToAddRows = true; g.BackgroundColor = Color.White;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.DataError += (s, e) => { e.ThrowException = false; };
            var p = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(8) };
            p.Controls.Add(UI.Btn("जतन करा", (s, e) => Save()));
            p.Controls.Add(UI.Btn("काढा", (s, e) => Del()));
            p.Controls.Add(UI.Btn("बंद", (s, e) => Close()));
            Controls.Add(p); Controls.Add(g); g.BringToFront();
            Reload();
        }
        void Reload()
        {
            dt = new DataTable();
            ad = new SQLiteDataAdapter(sql, Db.ConnStr);
            new SQLiteCommandBuilder(ad);
            ad.Fill(dt);
            g.DataSource = dt;
            if (g.Columns.Contains("id")) g.Columns["id"].Visible = false;
            foreach (var k in hdr) if (g.Columns.Contains(k.Key)) g.Columns[k.Key].HeaderText = k.Value;
        }
        void Save()
        {
            try { g.EndEdit(); ad.Update(dt); Reload(); MessageBox.Show("जतन झाले."); }
            catch (Exception ex) { MessageBox.Show("त्रुटी: " + ex.Message); }
        }
        void Del()
        {
            if (g.CurrentRow == null || g.CurrentRow.IsNewRow) return;
            if (MessageBox.Show("खात्रीने काढायचे?", "पुष्टी", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            g.Rows.Remove(g.CurrentRow); Save();
        }
    }
}
