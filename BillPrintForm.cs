using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
namespace EkopaDairy
{
    // Bill print: choose producers and layout, preview and print A4 bills, bank NEFT file.
    class BillPrintForm : Form
    {
        class Item { public int Code; public string Text; public override string ToString() { return Text; } }

        ComboBox cbB = UI.Cb(80, 55, 190);
        DateTimePicker dA = UI.Dtp(350, 55, 130), dZ = UI.Dtp(550, 55, 130), dB = UI.Dtp(790, 55, 130);
        RadioButton rT = new RadioButton { Text = "एकत्रीत", Left = 0, Top = 4, AutoSize = true, Checked = true, BackColor = Color.Transparent };
        RadioButton rCB = new RadioButton { Text = "गाय व म्हैस", Left = 120, Top = 4, AutoSize = true, BackColor = Color.Transparent };
        RadioButton rC = new RadioButton { Text = "गाय", Left = 280, Top = 4, AutoSize = true, BackColor = Color.Transparent };
        RadioButton rB = new RadioButton { Text = "म्हैस", Left = 360, Top = 4, AutoSize = true, BackColor = Color.Transparent };
        CheckBox chkRound = new CheckBox { Text = "Round Bank NEFT", Left = 600, Top = 100, AutoSize = true, BackColor = Color.Transparent };
        CheckBox chkEn = new CheckBox { Text = "English (Marathi/Eng)", Left = 780, Top = 100, AutoSize = true, BackColor = Color.Transparent };
        ListBox lAll = new ListBox { SelectionMode = SelectionMode.MultiExtended, Left = 20, Top = 170, Width = 380, Height = 400 };
        ListBox lSel = new ListBox { SelectionMode = SelectionMode.MultiExtended, Left = 520, Top = 170, Width = 380, Height = 400 };

        public BillPrintForm()
        {
            UI.Setup(this, "बिल प्रिंट", 940, 680);
            UI.LoadBranches(cbB);
            var now = DateTime.Today;
            dA.Value = new DateTime(now.Year, now.Month, 1);
            dZ.Value = new DateTime(now.Year, now.Month, 1).AddMonths(1).AddDays(-1);
            Controls.Add(UI.Title("बिल प्रिंट", 940));
            Controls.Add(UI.Lbl("शाखा", 20, 55)); Controls.Add(cbB);
            Controls.Add(UI.Lbl("पासून", 290, 55)); Controls.Add(dA);
            Controls.Add(UI.Lbl("पर्यंत", 490, 55)); Controls.Add(dZ);
            Controls.Add(UI.Lbl("बिल तारीख", 700, 55)); Controls.Add(dB);
            var pm = new Panel { Left = 20, Top = 96, Width = 560, Height = 34, BackColor = Color.Transparent };
            pm.Controls.AddRange(new Control[] { rT, rCB, rC, rB });
            Controls.Add(pm); Controls.Add(chkRound); Controls.Add(chkEn);
            Controls.Add(UI.Lbl("उत्पादकाचे नाव (सर्व निवडलेले नसतील तर सर्वांचे बिल)", 20, 135));
            Controls.Add(UI.Lbl("प्रिंटर:", 560, 135)); Controls.Add(UI.PrinterCb(630, 135, 290, "bill_printer"));
            Controls.Add(lAll); Controls.Add(lSel);
            Controls.Add(UI.Bt(">>", 415, 230, 90, (s, e) => Move(lAll, lSel, true)));
            Controls.Add(UI.Bt(">", 415, 280, 90, (s, e) => Move(lAll, lSel, false)));
            Controls.Add(UI.Bt("<", 415, 330, 90, (s, e) => Move(lSel, lAll, false)));
            Controls.Add(UI.Bt("<<", 415, 380, 90, (s, e) => Move(lSel, lAll, true)));
            Controls.Add(UI.Bt("बिल (A4)", 20, 590, 120, (s, e) => ShowBills()));
            Controls.Add(UI.Bt("इतर पहा", 150, 590, 110, (s, e) => ShowStatement()));
            Controls.Add(UI.Bt("बँक एन ई एफ टी", 270, 590, 150, (s, e) => ExportNeft()));
            Controls.Add(UI.Bt("बँक एक्सेल", 430, 590, 120, (s, e) => ExportExcel()));
            Controls.Add(UI.Bt("बाहेर", 560, 590, 100, (s, e) => Close()));
            foreach (DataRow r in Db.Q("SELECT code, name FROM producers ORDER BY code").Rows)
                lAll.Items.Add(new Item { Code = Convert.ToInt32(r["code"]), Text = r["code"] + "   " + r["name"] });
        }

        void Move(ListBox src, ListBox dst, bool all)
        {
            var items = new List<object>();
            if (all) { foreach (object o in src.Items) items.Add(o); }
            else { foreach (object o in src.SelectedItems) items.Add(o); }
            foreach (object o in items) { dst.Items.Add(o); src.Items.Remove(o); }
        }

        string Mode()
        {
            if (rCB.Checked) return "CB";
            if (rC.Checked) return "C";
            if (rB.Checked) return "B";
            return "T";
        }

        List<int> Codes()
        {
            if (lSel.Items.Count == 0) return null;
            var l = new List<int>();
            foreach (object o in lSel.Items) l.Add(((Item)o).Code);
            return l;
        }

        List<BillData> Build(bool round)
        {
            List<BillData> l = BillBuilder.Build(cbB.Text, dA.Value.Date, dZ.Value.Date, Mode(), Codes());
            foreach (BillData b in l) { b.Round = round; b.English = chkEn.Checked; b.BillDate = UI.DMY(dB.Value); }
            return l;
        }

        void ShowBills()
        {
            List<BillData> l = Build(chkRound.Checked);
            if (l.Count == 0) { MessageBox.Show("या कालावधीत संकलन नाही."); return; }
            Printer.Preview(this, Printer.BillDoc(l));
        }

        // Statement of all selected producers (one line each) on A4.
        void ShowStatement()
        {
            List<BillData> l = Build(chkRound.Checked);
            if (l.Count == 0) { MessageBox.Show("या कालावधीत संकलन नाही."); return; }
            var t = new DataTable();
            foreach (string c in new string[] { "कोड", "नाव", "गाय लि.", "म्हैस लि.", "एकूण लि.", "रक्कम", "कपात", "अॅडिशन", "निव्वळ देय" }) t.Columns.Add(c);
            double s1 = 0, s2 = 0, s3 = 0, s4 = 0, s5 = 0, s6 = 0;
            foreach (BillData b in l)
            {
                t.Rows.Add(b.Code.ToString(), b.Name, UI.N1(b.CowL), UI.N1(b.BufL), UI.N1(b.CowL + b.BufL), UI.N2(b.Amount), UI.N2(b.Deduct), UI.N2(b.Addition), UI.N2(b.Net));
                s1 += b.CowL; s2 += b.BufL; s3 += b.Amount; s4 += b.Deduct; s5 += b.Addition; s6 += b.Net;
            }
            t.Rows.Add("", "एकूण", UI.N1(s1), UI.N1(s2), UI.N1(s1 + s2), UI.N2(s3), UI.N2(s4), UI.N2(s5), UI.N2(s6));
            Printer.Preview(this, Printer.TableDoc("बिल यादी " + UI.DMY(dA.Value) + " ते " + UI.DMY(dZ.Value), t));
        }

        // Excel (CSV) file with amounts and bank details.
        void ExportExcel()
        {
            List<BillData> l = Build(chkRound.Checked);
            if (l.Count == 0) { MessageBox.Show("या कालावधीत संकलन नाही."); return; }
            var info = new Dictionary<int, DataRow>();
            foreach (DataRow r in Db.Q("SELECT code, bank, account, ifsc FROM producers").Rows) info[Convert.ToInt32(r["code"])] = r;
            var t = new DataTable();
            foreach (string c in new string[] { "Code", "Name", "Cow litres", "Buffalo litres", "Amount", "Deduction", "Addition", "Net payable", "Bank", "Account", "IFSC" }) t.Columns.Add(c);
            foreach (BillData b in l)
            {
                DataRow r; string bank = "", acc = "", ifsc = "";
                if (info.TryGetValue(b.Code, out r)) { bank = Convert.ToString(r["bank"]); acc = Convert.ToString(r["account"]); ifsc = Convert.ToString(r["ifsc"]); }
                t.Rows.Add(b.Code.ToString(), b.Name, UI.N1(b.CowL), UI.N1(b.BufL), UI.N2(b.Amount), UI.N2(b.Deduct), UI.N2(b.Addition), UI.N2(b.Net), bank, acc, ifsc);
            }
            UI.ExportCsv(t, "bill_excel.csv");
        }

        void ExportNeft()
        {
            List<BillData> l = Build(true);
            if (l.Count == 0) { MessageBox.Show("या कालावधीत संकलन नाही."); return; }
            var info = new Dictionary<int, DataRow>();
            foreach (DataRow r in Db.Q("SELECT code, bank, account, ifsc FROM producers").Rows) info[Convert.ToInt32(r["code"])] = r;
            var t = new DataTable();
            foreach (string c in new string[] { "Code", "Name", "Bank", "Account", "IFSC", "Amount" }) t.Columns.Add(c);
            foreach (BillData b in l)
            {
                if (b.Net <= 0) continue;
                DataRow r; string bank = "", acc = "", ifsc = "";
                if (info.TryGetValue(b.Code, out r)) { bank = Convert.ToString(r["bank"]); acc = Convert.ToString(r["account"]); ifsc = Convert.ToString(r["ifsc"]); }
                t.Rows.Add(b.Code, b.Name, bank, acc, ifsc, UI.N2(b.Net));
            }
            UI.ExportCsv(t, "bank_neft.csv");
        }
    }
}
