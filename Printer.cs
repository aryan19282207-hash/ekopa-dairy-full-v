using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;
namespace EkopaDairy
{
    class DayRow { public DateTime Date; public double ML, MA, MW, EL, EA, EW; }

    class BillData
    {
        public int Code; public string Name = "", Branch = "", BillDate = "";
        public DateTime From, To;
        public List<DayRow> Days = new List<DayRow>();
        public double CowL, CowA, BufL, BufA, Deposit, Feed, Advance, MilkSale, Addition, Balance;
        public bool HasCow, HasBuf, Round, English;
        public double Amount { get { return CowA + BufA; } }
        public double Deduct { get { return Deposit + Feed + Advance + MilkSale; } }
        public double Net
        {
            get
            {
                double n = Amount - Deduct + Addition;
                return Round ? Math.Round(n, MidpointRounding.AwayFromZero) : Math.Round(n, 2);
            }
        }
        public string TypeText(bool en)
        {
            if (HasCow && HasBuf) return en ? "Cow & Buffalo" : "गाय व म्हैस";
            if (HasCow) return en ? "Cow" : "गाय";
            return en ? "Buffalo" : "म्हैस";
        }
    }

    static class BillBuilder
    {
        // mode: T = together, CB = cow and buffalo, C = cow only, B = buffalo only. codes = null means everyone.
        public static List<BillData> Build(string branch, DateTime dFrom, DateTime dTo, string mode, List<int> codes)
        {
            var res = new Dictionary<int, BillData>();
            int nd = (int)(dTo.Date - dFrom.Date).TotalDays + 1;
            if (nd < 1) nd = 1;
            if (nd > 62) nd = 62;
            DataTable dt = Db.Q("SELECT code, c_date, shift, animal, litres, fat, amount FROM collection WHERE branch=@b AND c_date>=@a AND c_date<=@z ORDER BY c_date",
                "@b", branch, "@a", UI.D8(dFrom), "@z", UI.D8(dTo));
            foreach (DataRow r in dt.Rows)
            {
                string an = Convert.ToString(r["animal"]);
                if (mode == "C" && an != "COW") continue;
                if (mode == "B" && an != "BUF") continue;
                int code = Convert.ToInt32(r["code"]);
                if (codes != null && !codes.Contains(code)) continue;
                BillData b;
                if (!res.TryGetValue(code, out b))
                {
                    b = new BillData { Code = code, Branch = branch, From = dFrom.Date, To = dTo.Date };
                    for (int i = 0; i < nd; i++) b.Days.Add(new DayRow { Date = dFrom.Date.AddDays(i) });
                    res[code] = b;
                }
                DateTime d = DateTime.ParseExact(Convert.ToString(r["c_date"]), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                int idx = (int)(d.Date - dFrom.Date).TotalDays;
                if (idx < 0 || idx >= b.Days.Count) continue;
                double l = UI.Val(r["litres"]), f = UI.Val(r["fat"]), a = UI.Val(r["amount"]);
                DayRow dr = b.Days[idx];
                if (Convert.ToString(r["shift"]) == "M") { dr.ML += l; dr.MA += a; dr.MW += f * l; }
                else { dr.EL += l; dr.EA += a; dr.EW += f * l; }
                if (an == "COW") { b.CowL += l; b.CowA += a; b.HasCow = true; }
                else { b.BufL += l; b.BufA += a; b.HasBuf = true; }
            }
            var names = new Dictionary<int, string>();
            foreach (DataRow r in Db.Q("SELECT code, name FROM producers").Rows) names[Convert.ToInt32(r["code"])] = Convert.ToString(r["name"]);
            var list = new List<BillData>(res.Values);
            list.Sort((x, y) => x.Code.CompareTo(y.Code));
            foreach (BillData b in list)
            {
                string nm;
                b.Name = names.TryGetValue(b.Code, out nm) ? nm : "";
                DataTable q = Db.Q("SELECT deposit, feed, advance, milksale, addition FROM deductions WHERE branch=@b AND code=@c AND p_from=@a AND p_to=@z ORDER BY id DESC LIMIT 1",
                    "@b", branch, "@c", b.Code, "@a", UI.D8(dFrom), "@z", UI.D8(dTo));
                if (q.Rows.Count > 0)
                {
                    b.Deposit = UI.Val(q.Rows[0]["deposit"]); b.Feed = UI.Val(q.Rows[0]["feed"]);
                    b.Advance = UI.Val(q.Rows[0]["advance"]); b.MilkSale = UI.Val(q.Rows[0]["milksale"]);
                    b.Addition = UI.Val(q.Rows[0]["addition"]);
                }
                b.Balance = Db.D("SELECT COALESCE(SUM(CASE kind WHEN 'N' THEN amount WHEN 'J' THEN -amount ELSE 0 END),0) FROM ledger WHERE code=@c AND l_date<=@z",
                    "@c", b.Code, "@z", UI.D8(dTo));
            }
            return list;
        }
    }

    static class Printer
    {
        public static void Preview(IWin32Window owner, PrintDocument doc)
        {
            try
            {
                using (var pv = new PrintPreviewDialog())
                {
                    pv.Document = doc; pv.UseAntiAlias = true; pv.WindowState = FormWindowState.Maximized;
                    pv.ShowDialog(owner);
                }
            }
            catch (Exception ex) { MessageBox.Show("प्रिंटर / प्रिव्ह्यू त्रुटी (प्रिंटर इन्स्टॉल आहे का?): " + ex.Message); }
        }

        // ---------- Receipt ----------
        static void Apply(PrintDocument doc, string printerName)
        {
            if (string.IsNullOrEmpty(printerName)) return;
            try { doc.PrinterSettings.PrinterName = printerName; } catch { }
        }

        static PrintDocument ReceiptDoc(string date, string shift, int code, string name, string animal, double l, double f, double r, double a)
        {
            var doc = new PrintDocument();
            Apply(doc, Db.Setting("receipt_printer", ""));
            float pw = Db.Setting("receipt_mm", "58") == "80" ? 315 : 220;
            try { doc.DefaultPageSettings.PaperSize = new PaperSize("Receipt", (int)pw, 560); doc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0); } catch { }
            doc.PrintPage += (s, e) =>
            {
                DrawReceipt(e.Graphics, pw, date, shift, code, name, animal, l, f, r, a);
                e.HasMorePages = false;
            };
            return doc;
        }

        // Prints the receipt straight to the receipt printer (no preview).
        public static void PrintReceipt(IWin32Window owner, string date, string shift, int code, string name, string animal, double l, double f, double r, double a)
        {
            try
            {
                PrintDocument doc = ReceiptDoc(date, shift, code, name, animal, l, f, r, a);
                doc.PrintController = new StandardPrintController();
                doc.Print();
            }
            catch (Exception ex)
            {
                MessageBox.Show("पावती थेट प्रिंट झाली नाही (" + ex.Message + "). प्रिव्ह्यू उघडत आहे.");
                Preview(owner, ReceiptDoc(date, shift, code, name, animal, l, f, r, a));
            }
        }

        public static void ShowReceipt(IWin32Window owner, string date, string shift, int code, string name, string animal, double l, double f, double r, double a)
        {
            Preview(owner, ReceiptDoc(date, shift, code, name, animal, l, f, r, a));
        }

        // ---------- Generic list / table on A4 ----------
        static PaperSize FindA4(PrintDocument doc)
        {
            foreach (PaperSize ps in doc.PrinterSettings.PaperSizes)
                if (ps.Kind == PaperKind.A4) return ps;
            return null;
        }

        public static PrintDocument TableDoc(string title, DataTable dt)
        {
            var doc = new PrintDocument();
            Apply(doc, Db.Setting("bill_printer", ""));
            int row = 0;
            try
            {
                doc.DefaultPageSettings.PaperSize = FindA4(doc) ?? new PaperSize("A4", 827, 1169);
                doc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
            }
            catch { }
            doc.BeginPrint += (s, e) => { row = 0; };
            doc.PrintPage += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                float pw = e.PageBounds.Width, ph = e.PageBounds.Height, x0 = 36, W = pw - 72, y = 30, rh = 21;
                Font fb = UI.F(9, true), fn = UI.F(9), ft = UI.F(13, true);
                var sc = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                Image lg = UI.Logo();
                if (lg != null) g.DrawImage(lg, x0, y, 52, 52);
                g.DrawString(UI.Dairy, ft, Brushes.Black, new RectangleF(x0 + 60, y, W - 60, 28), sc);
                g.DrawString(title, fb, Brushes.Black, new RectangleF(x0 + 60, y + 28, W - 60, 24), sc);
                y += 62;
                int n = dt.Columns.Count;
                float[] cw = new float[n];
                float tot = 0;
                for (int i = 0; i < n; i++)
                {
                    int len = dt.Columns[i].ColumnName.Length;
                    for (int j = 0; j < dt.Rows.Count && j < 60; j++) len = Math.Max(len, Convert.ToString(dt.Rows[j][i]).Length);
                    cw[i] = Math.Max(len, 4);
                    tot += cw[i];
                }
                float x = x0;
                for (int i = 0; i < n; i++)
                {
                    cw[i] = W * cw[i] / tot;
                    Cell(g, x, y, cw[i], rh, dt.Columns[i].ColumnName, fb, sc, true);
                    x += cw[i];
                }
                y += rh;
                while (row < dt.Rows.Count && y + rh < ph - 40)
                {
                    x = x0;
                    for (int i = 0; i < n; i++)
                    {
                        Cell(g, x, y, cw[i], rh, Convert.ToString(dt.Rows[row][i]), fn, sc, false);
                        x += cw[i];
                    }
                    y += rh; row++;
                }
                e.HasMorePages = row < dt.Rows.Count;
            };
            return doc;
        }

        static void DrawReceipt(Graphics g, float w, string date, string shift, int code, string name, string animal, double l, double f, double r, double a)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            bool small = w < 250;
            float y = 6, lh = small ? 21 : 24, ls = small ? 56 : 70;
            Font fb = UI.F(small ? 9 : 10, true), fn = UI.F(small ? 9 : 10), fa = UI.F(small ? 12 : 13, true);
            var cf = new StringFormat { Alignment = StringAlignment.Center };
            Image lg = UI.Logo();
            if (lg != null) { g.DrawImage(lg, (w - ls) / 2, y, ls, ls); y += ls + 6; }
            g.DrawString(UI.Dairy, fb, Brushes.Black, new RectangleF(4, y, w - 8, small ? 52 : 40), cf); y += small ? 54 : 42;
            g.DrawString("दूध पावती", fb, Brushes.Black, new RectangleF(0, y, w, 24), cf); y += 26;
            g.DrawLine(Pens.Black, 6, y, w - 6, y); y += 6;
            string[] lines = {
                "तारीख: " + date + " (" + shift + ")", "कोड: " + code, "नाव: " + name, "दूध: " + animal,
                "लिटर: " + UI.N1(l), "फॅट: " + UI.N1(f), "दर: " + UI.N2(r) };
            foreach (string t in lines) { g.DrawString(t, fn, Brushes.Black, 8, y); y += lh; }
            g.DrawLine(Pens.Black, 6, y, w - 6, y); y += 6;
            g.DrawString("रक्कम: " + UI.N2(a), fa, Brushes.Black, 8, y); y += 34;
            g.DrawString("धन्यवाद!", fn, Brushes.Black, new RectangleF(0, y, w, 24), cf);
        }

        // ---------- A4 bills ----------
        public static PrintDocument BillDoc(List<BillData> list)
        {
            var doc = new PrintDocument();
            Apply(doc, Db.Setting("bill_printer", ""));
            int i = 0;
            try
            {
                PaperSize a4 = null;
                foreach (PaperSize ps in doc.PrinterSettings.PaperSizes)
                    if (ps.Kind == PaperKind.A4) { a4 = ps; break; }
                doc.DefaultPageSettings.PaperSize = a4 ?? new PaperSize("A4", 827, 1169);
                doc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
                doc.DefaultPageSettings.Landscape = false;
            }
            catch { }
            doc.BeginPrint += (s, e) => { i = 0; };
            doc.PrintPage += (s, e) =>
            {
                DrawBill(e.Graphics, list[i], e.PageBounds.Width, e.PageBounds.Height);
                i++;
                e.HasMorePages = i < list.Count;
            };
            return doc;
        }

        static void Cell(Graphics g, float x, float y, float w, float h, string t, Font f, StringFormat sf, bool fill)
        {
            if (fill) g.FillRectangle(Brushes.Gainsboro, x, y, w, h);
            g.DrawRectangle(Pens.Black, x, y, w, h);
            if (!string.IsNullOrEmpty(t)) g.DrawString(t, f, Brushes.Black, new RectangleF(x + 1, y, w - 2, h), sf);
        }

        public static void DrawBill(Graphics g, BillData b, float pw, float ph)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            bool en = b.English;
            float x0 = 36, W = pw - 72, y = 28;
            Font fb = UI.F(9, true), fn = UI.F(8), fh = UI.F(8, true), ft = UI.F(14, true);
            var sc = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            var sl = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            var st = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near };

            // header
            Image lg = UI.Logo();
            if (lg != null) g.DrawImage(lg, x0, y, 62, 62);
            g.DrawString(UI.Dairy, ft, Brushes.Black, new RectangleF(x0 + 70, y, W - 70, 34), sc);
            bool monthly = b.From.Day == 1 && b.To.Date == new DateTime(b.From.Year, b.From.Month, 1).AddMonths(1).AddDays(-1);
            string title = monthly ? (en ? "Monthly Bill" : "मासिक बिल") : (en ? "Milk Bill" : "दूध बिल");
            g.DrawString(title, fb, Brushes.Black, new RectangleF(x0 + 70, y + 34, W - 70, 24), sc);
            y += 68;
            g.DrawString((en ? "Code " : "कोड नं. ") + b.Code + "     " + (en ? "Name " : "नाव ") + b.Name + "     " + (en ? "Type: " : "प्रकार: ") + b.TypeText(en),
                fb, Brushes.Black, new RectangleF(x0, y, W, 22), sl);
            y += 22;
            g.DrawString((en ? "Branch: " : "शाखा: ") + b.Branch + "     " + (en ? "From " : "दिनांक ") + UI.DMY(b.From) + (en ? " to " : " ते ") + UI.DMY(b.To),
                fb, Brushes.Black, new RectangleF(x0, y, W, 22), sl);
            y += 24;

            // columns
            float[] bw = { 45, 48, 38, 50, 70, 48, 38, 50, 70, 150, 75, 75 };
            float k = W / 757f;
            float[] cx = new float[13];
            cx[0] = x0;
            for (int i = 0; i < 12; i++) cx[i + 1] = cx[i] + bw[i] * k;
            float hh = 19;
            Cell(g, cx[0], y, cx[1] - cx[0], 2 * hh, en ? "Date" : "दिनांक", fh, sc, true);
            Cell(g, cx[1], y, cx[5] - cx[1], hh, en ? "Morning" : "सकाळ", fh, sc, true);
            Cell(g, cx[5], y, cx[9] - cx[5], hh, en ? "Evening" : "सायंकाळ", fh, sc, true);
            Cell(g, cx[9], y, cx[10] - cx[9], 2 * hh, en ? "Deduction" : "कपात", fh, sc, true);
            Cell(g, cx[10], y, cx[11] - cx[10], 2 * hh, en ? "Debit" : "नावे", fh, sc, true);
            Cell(g, cx[11], y, cx[12] - cx[11], 2 * hh, en ? "Credit" : "जमा", fh, sc, true);
            string[] sub = en ? new string[] { "Litre", "Fat", "Rate", "Amount" } : new string[] { "लिटर", "फॅट", "दर", "रक्कम" };
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < 4; i++)
                {
                    int c = 1 + s * 4 + i;
                    Cell(g, cx[c], y + hh, cx[c + 1] - cx[c], hh, sub[i], fh, sc, true);
                }
            y += 2 * hh;

            // day rows
            int nd = b.Days.Count;
            float rh = Math.Min(21f, (ph - 40 - y - 22 - 255) / nd);
            if (rh < 12) rh = 12;
            double mL = 0, mA = 0, mW = 0, eL = 0, eA = 0, eW = 0;
            for (int i = 0; i < nd; i++)
            {
                DayRow d = b.Days[i];
                float yy = y + i * rh;
                Cell(g, cx[0], yy, cx[1] - cx[0], rh, d.Date.ToString("dd/MM", CultureInfo.InvariantCulture), fn, sc, false);
                for (int s = 0; s < 2; s++)
                {
                    double l = s == 0 ? d.ML : d.EL, w = s == 0 ? d.MW : d.EW, a = s == 0 ? d.MA : d.EA;
                    string[] v = l > 0 ? new string[] { UI.N1(l), UI.N1(w / l), UI.N2(a / l), UI.N2(a) } : new string[] { "", "", "", "" };
                    for (int j = 0; j < 4; j++)
                    {
                        int c = 1 + s * 4 + j;
                        Cell(g, cx[c], yy, cx[c + 1] - cx[c], rh, v[j], fn, sc, false);
                    }
                }
                mL += d.ML; mA += d.MA; mW += d.MW; eL += d.EL; eA += d.EA; eW += d.EW;
            }
            float hSide = nd * rh;
            Cell(g, cx[9], y, cx[10] - cx[9], hSide, "", fn, sc, false);
            Cell(g, cx[10], y, cx[11] - cx[10], hSide, "", fn, sc, false);
            Cell(g, cx[11], y, cx[12] - cx[11], hSide, b.Addition > 0 ? UI.N2(b.Addition) : "", fn, st, false);
            string[] dl = {
                (en ? "Deposit: " : "मेंबर ठेव: ") + UI.N2(b.Deposit), (en ? "Cattle feed: " : "पशुखाद्य: ") + UI.N2(b.Feed),
                (en ? "Advance: " : "अॅडव्हान्स: ") + UI.N2(b.Advance), (en ? "Milk sale: " : "दूध विक्री: ") + UI.N2(b.MilkSale) };
            for (int i = 0; i < dl.Length; i++)
                g.DrawString(dl[i], fn, Brushes.Black, new RectangleF(cx[9] + 3, y + 3 + i * 16, cx[10] - cx[9] - 4, 16), st);
            y += hSide;

            // totals row
            Cell(g, cx[0], y, cx[1] - cx[0], 22, "", fh, sc, true);
            for (int s = 0; s < 2; s++)
            {
                double l = s == 0 ? mL : eL, w = s == 0 ? mW : eW, a = s == 0 ? mA : eA;
                string[] v = new string[] { UI.N1(l), l > 0 ? UI.N1(w / l) : "", l > 0 ? UI.N2(a / l) : "", UI.N2(a) };
                for (int j = 0; j < 4; j++)
                {
                    int c = 1 + s * 4 + j;
                    Cell(g, cx[c], y, cx[c + 1] - cx[c], 22, v[j], fh, sc, true);
                }
            }
            Cell(g, cx[9], y, cx[12] - cx[9], 22, "", fh, sc, true);
            y += 22 + 12;

            // summary tables
            string nb = en ? "Buffalo" : "म्हैस", nc = en ? "Cow" : "गाय";
            Cell(g, x0, y, 90, 20, "", fh, sc, true);
            Cell(g, x0 + 90, y, 80, 20, en ? "Litre" : "लिटर", fh, sc, true);
            Cell(g, x0 + 170, y, 90, 20, en ? "Amount" : "रक्कम", fh, sc, true);
            Cell(g, x0, y + 20, 90, 20, nb, fn, sc, false);
            Cell(g, x0 + 90, y + 20, 80, 20, UI.N1(b.BufL), fn, sc, false);
            Cell(g, x0 + 170, y + 20, 90, 20, UI.N2(b.BufA), fn, sc, false);
            Cell(g, x0, y + 40, 90, 20, nc, fn, sc, false);
            Cell(g, x0 + 90, y + 40, 80, 20, UI.N1(b.CowL), fn, sc, false);
            Cell(g, x0 + 170, y + 40, 90, 20, UI.N2(b.CowA), fn, sc, false);

            string[] hn = { en ? "Deposit" : "मेंबर ठेव", en ? "Cattle feed" : "पशुखाद्य", en ? "Advance" : "अॅडव्हान्स / उचल", en ? "Milk sale" : "दूध विक्री", en ? "Addition" : "अॅडिशन (जमा)" };
            double[] hv = { b.Deposit, b.Feed, b.Advance, b.MilkSale, b.Addition };
            float rx = x0 + 300;
            Cell(g, rx, y, 150, 20, en ? "Deduction head" : "कपात तपशील", fh, sc, true);
            Cell(g, rx + 150, y, 90, 20, en ? "Amount" : "रक्कम", fh, sc, true);
            for (int i = 0; i < 5; i++)
            {
                Cell(g, rx, y + 20 + i * 20, 150, 20, hn[i], fn, sl, false);
                Cell(g, rx + 150, y + 20 + i * 20, 90, 20, UI.N2(hv[i]), fn, sc, false);
            }

            // footer
            float fy = y + 128, fw = W / 4;
            Cell(g, x0, fy, fw, 30, (en ? "Total amount: " : "एकूण रक्कम: ") + UI.N2(b.Amount), fh, sl, false);
            Cell(g, x0 + fw, fy, fw, 30, (en ? "Total deduction: " : "एकूण कपात: ") + UI.N2(b.Deduct), fh, sl, false);
            Cell(g, x0 + 2 * fw, fy, fw, 30, (en ? "Net payable: " : "निव्वळ देय: ") + UI.N2(b.Net), fh, sl, true);
            Cell(g, x0 + 3 * fw, fy, fw, 30, (en ? "Balance due: " : "येणे बाकी: ") + UI.N2(b.Balance), fh, sl, false);
            g.DrawString((en ? "Producer sign: " : "उत्पादक सही: ") + "____________      " + (en ? "Dairy sign: " : "डेअरी सही: ") + "____________",
                fn, Brushes.Black, new RectangleF(x0, fy + 50, W, 22), sl);
            if (!string.IsNullOrEmpty(b.BillDate))
                g.DrawString((en ? "Bill date: " : "बिल तारीख: ") + b.BillDate, fn, Brushes.Black, new RectangleF(x0, fy + 72, W, 22), sl);
        }
    }
}
