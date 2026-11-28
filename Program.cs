using System;
using System.Windows.Forms;
namespace EkopaDairy
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Db.Init(); }
            catch (Exception ex) { MessageBox.Show("डेटाबेस त्रुटी: " + ex.Message); return; }
            using (var l = new LoginForm()) { if (l.ShowDialog() != DialogResult.OK) return; }
            Application.Run(new MainForm());
        }
    }
}
