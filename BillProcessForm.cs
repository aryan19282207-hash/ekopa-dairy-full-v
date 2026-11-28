using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Bill process: month (or any period) bill per producer, deductions, A4 preview and print.
    class BillProcessForm : Form
    {
        ComboBox cbB = UI.Cb(80, 55, 190);
        DateTimePicker dA = UI.Dtp(350, 55, 130), dZ = UI.Dtp(520, 55, 130);
        DataGridView g = new DataGridView();
        DataTable dt;
        Label tot = new Label { Left = 20, Top = 615, Width = 1060, Height = 70, Font = UI.F(11, true), BackColor = Color.Transparent };
        List<BillData> bills = new List<BillData>();

        public BillProcessForm()
        {
            UI.Setup(this, "बिल प्रोसेस", 1100, 700);
            UI.LoadBranches(cbB);
            var now = DateTime.Today;
            dA.Value = new DateTime(now.Year, now.Month, 1);
            dZ.Value = new DateTime(now.Year, now.Month, 1).AddMonths(1).AddDays(-1);
            g.BackgroundColor = Color.White; g.AllowUserToAddRows = false; g.AllowUserToDeleteRows = false;
            g.RowHeadersVisible = false; g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.SetBounds(20, 140, 1060, 465); g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            g.DataError += (s, e) => { e.ThrowException = false; };
            g.CellEndEdit += (s, e) => { Recalc(e.RowIndex); Totals(); };
            tot.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(UI.Title("बिल प्रोसेस", 1100));
            Controls.Add(UI.Lbl("शाखा", 20, 55)); Controls.Add(cbB);
            Controls.Add(UI.Lbl("पासून", 290, 55)); Controls.Add(dA);
            Controls.Add(UI.Lbl("ते", 495, 55)); Controls.Add(dZ);
            Controls.Add(UI.Lbl("बिल प्रिंटर (A4):", 20, 100)); Controls.Add(UI.PrinterCb(190, 100, 420, "bill_printer"));
            Controls.Add(UI.Bt("पहा", 680, 50, 90, (s, e) => { LoadBills(); ShowPreview(); }));
            Controls.Add(UI.Bt("सेव", 780, 50, 90, (s, e) => SaveDed()));
            Controls.Add(UI.Bt("A4 प्रिंट", 880, 50, 110, (s, e) => ShowPreview()));
            Controls.Add(UI.Bt("बाहेर", 1000, 50, 80, (s, e) => Close()));
            Controls.Add(g); Controls.Add(tot);
        }

        void LoadBills()
        {
            if (cbB.Text == "") return;
            bills = BillBuilder.Build(cbB.Text, dA.Value.Date, dZ.Value.Date, "T", null);
            dt = new DataTable();
            dt.Columns.Add("code", typeof(int)); dt.Columns.Add("name", typeof(string));
            foreach (string c in new string[] { "cowl", "bufl", "amount", "deposit", "feed", "advance", "milksale", "addition", "net" }) dt.Columns.Add(c, typeof(double));
            foreach (BillData b in bills)
            {
                dt.Rows.Add(b.Code, b.Name, b.CowL, b.BufL, b.Amount, b.Deposit, b.Feed, b.Advance, b.MilkSale, b.Addition, 0.0);
                Recalc(dt.Rows[dt.Rows.Count - 1]);
            }
            g.DataSource = dt;
            string[] h = { "कोड", "नाव", "गाय लि.", "म्हैस लि.", "ए. रक्कम", "ठेव", "पशुखाद्य", "उचल", "दू. विक्री", "अॅडिशन", "निव्वळ देय" };
            for (int i = 0; i < g.Columns.Count; i++)
            {
                g.Columns[i].HeaderText = h[i];
                g.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
                g.Columns[i].ReadOnly = (i < 5 || i == 10);
                if (i >= 2) g.Columns[i].DefaultCellStyle.Format = "0.00";
            }
            Totals();
        }

        static void Recalc(DataRow r)
        {
            double net = UI.Val(r["amount"]) - (UI.Val(r["deposit"]) + UI.Val(r["feed"]) + UI.Val(r["advance"]) + UI.Val(r["milksale"])) + UI.Val(r["addition"]);
            r["net"] = Math.Round(net, 2);
        }
        void Recalc(int rowIndex)
        {
            if (rowIndex < 0 || dt == null || rowIndex >= g.Rows.Count) return;
            var v = g.Rows[rowIndex].DataBoundItem as DataRowView;
            if (v != null) Recalc(v.Row);
        }

        void Totals()
        {
            if (dt == null) return;
            double cl = 0, bl = 0, am = 0, dd = 0, ad = 0, net = 0;
            foreach (DataRow r in dt.Rows)
            {
                cl += UI.Val(r["cowl"]); bl += UI.Val(r["bufl"]); am += UI.Val(r["amount"]);
                dd += UI.Val(r["deposit"]) + UI.Val(r["feed"]) + UI.Val(r["advance"]) + UI.Val(r["milksale"]);
                ad += UI.Val(r["addition"]); net += UI.Val(r["net"]);
            }
            tot.Text = "गाय लि: " + UI.N1(cl) + "   म्हैस लि: " + UI.N1(bl) + "   ए. लि: " + UI.N1(cl + bl) + "\r\n" +
                "ए. रक्कम: " + UI.N2(am) + "   कपात: " + UI.N2(dd) + "   अॅडिशन: " + UI.N2(ad) + "   निव्वळ देय: " + UI.N2(net);
        }

        List<BillData> Collect()
        {
            if (dt == null) LoadBills();
            var map = new Dictionary<int, DataRow>();
            foreach (DataRow r in dt.Rows) map[Convert.ToInt32(r["code"])] = r;
            string today = UI.DMY(DateTime.Today);
            foreach (BillData b in bills)
            {
                DataRow r;
                if (!map.TryGetValue(b.Code, out r)) continue;
                b.Deposit = UI.Val(r["deposit"]); b.Feed = UI.Val(r["feed"]); b.Advance = UI.Val(r["advance"]);
                b.MilkSale = UI.Val(r["milksale"]); b.Addition = UI.Val(r["addition"]); b.BillDate = today;
            }
            return bills;
        }

        void ShowPreview()
        {
            g.EndEdit();
            List<BillData> l = Collect();
            if (l.Count == 0) { MessageBox.Show("या कालावधीत संकलन नाही."); return; }
            Printer.Preview(this, Printer.BillDoc(l));
        }

        void SaveDed()
        {
            if (dt == null) { MessageBox.Show("आधी 'पहा' दाबा."); return; }
            g.EndEdit();
            string br = cbB.Text, a = UI.D8(dA.Value), z = UI.D8(dZ.Value);
            foreach (DataRow r in dt.Rows)
            {
                int c = Convert.ToInt32(r["code"]);
                Db.X("DELETE FROM deductions WHERE branch=@b AND code=@c AND p_from=@a AND p_to=@z", "@b", br, "@c", c, "@a", a, "@z", z);
                Db.X("INSERT INTO deductions(branch,code,p_from,p_to,deposit,feed,advance,milksale,addition) VALUES(@b,@c,@a,@z,@d,@f,@v,@m,@x)",
                    "@b", br, "@c", c, "@a", a, "@z", z, "@d", UI.Val(r["deposit"]), "@f", UI.Val(r["feed"]), "@v", UI.Val(r["advance"]), "@m", UI.Val(r["milksale"]), "@x", UI.Val(r["addition"]));
            }
            MessageBox.Show("कपात / अॅडिशन जतन झाले.");
        }
    }
}
