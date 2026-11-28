using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Dairy register: day-wise collection and sales summary.
    class RegisterForm : Form
    {
        DateTimePicker dA = UI.Dtp(120, 55, 140), dZ = UI.Dtp(330, 55, 140);
        DataGridView g = UI.Grid();
        DataTable result;

        public RegisterForm()
        {
            UI.Setup(this, "डेअरी रजिस्टर", 1100, 650);
            var now = DateTime.Today;
            dA.Value = new DateTime(now.Year, now.Month, 1); dZ.Value = now;
            Controls.Add(UI.Title("डेअरी रजिस्टर", 1100));
            Controls.Add(UI.Lbl("पासून", 20, 55)); Controls.Add(dA);
            Controls.Add(UI.Lbl("ते", 290, 55)); Controls.Add(dZ);
            Controls.Add(UI.Bt("पहा", 500, 50, 90, (s, e) => Show2()));
            Controls.Add(UI.Bt("CSV निर्यात", 600, 50, 120, (s, e) => { if (result != null) UI.ExportCsv(result, "dairy_register.csv"); }));
            Controls.Add(UI.Bt("बाहेर", 730, 50, 90, (s, e) => Close()));
            g.SetBounds(20, 100, 1060, 530); g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(g);
            Show2();
        }

        static Dictionary<string, double[]> Group(string sql, params object[] p)
        {
            var m = new Dictionary<string, double[]>();
            foreach (DataRow r in Db.Q(sql, p).Rows)
                m[Convert.ToString(r[0])] = new double[] { UI.Val(r[1]), UI.Val(r[2]), UI.Val(r[3]), UI.Val(r[4]) };
            return m;
        }

        void Show2()
        {
            string a = UI.D8(dA.Value), z = UI.D8(dZ.Value);
            var col = Group("SELECT c_date, SUM(CASE shift WHEN 'M' THEN litres ELSE 0 END), SUM(CASE shift WHEN 'E' THEN litres ELSE 0 END), SUM(litres), SUM(amount) FROM collection WHERE c_date>=@a AND c_date<=@z GROUP BY c_date", "@a", a, "@z", z);
            var sal = Group("SELECT s_date, SUM(litres), SUM(amount), 0, 0 FROM sales WHERE s_date>=@a AND s_date<=@z GROUP BY s_date", "@a", a, "@z", z);
            var t = new DataTable();
            foreach (string c in new string[] { "दिनांक", "सकाळ लि.", "सायंकाळ लि.", "एकूण संकलन लि.", "संकलन रक्कम", "विक्री लि.", "विक्री रक्कम", "फरक (विक्री - संकलन)" }) t.Columns.Add(c);
            double[] tot = new double[7];
            for (DateTime d = dA.Value.Date; d <= dZ.Value.Date; d = d.AddDays(1))
            {
                string k = UI.D8(d);
                double[] c1, s1;
                if (!col.TryGetValue(k, out c1)) c1 = new double[4];
                if (!sal.TryGetValue(k, out s1)) s1 = new double[4];
                double[] v = { c1[0], c1[1], c1[2], c1[3], s1[0], s1[1], s1[1] - c1[3] };
                for (int i = 0; i < 7; i++) tot[i] += v[i];
                t.Rows.Add(UI.DMY(d), UI.N1(v[0]), UI.N1(v[1]), UI.N1(v[2]), UI.N2(v[3]), UI.N1(v[4]), UI.N2(v[5]), UI.N2(v[6]));
            }
            t.Rows.Add("एकूण", UI.N1(tot[0]), UI.N1(tot[1]), UI.N1(tot[2]), UI.N2(tot[3]), UI.N1(tot[4]), UI.N2(tot[5]), UI.N2(tot[6]));
            result = t; g.DataSource = t;
        }
    }
}
