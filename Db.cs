using System;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
namespace EkopaDairy
{
    static class Session { public static string User = "", Role = ""; }

    static class Db
    {
        public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EkopaDairy");
        public static readonly string FilePath = Path.Combine(Folder, "dairy.db");
        public static string ConnStr { get { return "Data Source=" + FilePath + ";Version=3;"; } }

        public static SQLiteConnection Open() { var c = new SQLiteConnection(ConnStr); c.Open(); return c; }

        static void Bind(SQLiteCommand m, object[] p)
        {
            for (int i = 0; i + 1 < p.Length; i += 2)
                m.Parameters.AddWithValue((string)p[i], p[i + 1] ?? DBNull.Value);
        }
        public static DataTable Q(string sql, params object[] p)
        {
            var dt = new DataTable();
            using (var c = Open())
            using (var m = new SQLiteCommand(sql, c))
            {
                Bind(m, p);
                using (var r = m.ExecuteReader()) dt.Load(r);
            }
            return dt;
        }
        public static int X(string sql, params object[] p)
        {
            using (var c = Open())
            using (var m = new SQLiteCommand(sql, c)) { Bind(m, p); return m.ExecuteNonQuery(); }
        }
        public static object S(string sql, params object[] p)
        {
            using (var c = Open())
            using (var m = new SQLiteCommand(sql, c)) { Bind(m, p); return m.ExecuteScalar(); }
        }
        public static double D(string sql, params object[] p)
        {
            object o = S(sql, p);
            if (o == null || o == DBNull.Value) return 0;
            return Convert.ToDouble(o, CultureInfo.InvariantCulture);
        }
        public static string Setting(string k, string def)
        {
            object o = S("SELECT v FROM settings WHERE k=@k", "@k", k);
            return (o == null || o == DBNull.Value) ? def : Convert.ToString(o);
        }
        public static void SetSetting(string k, string v)
        {
            X("INSERT OR REPLACE INTO settings(k,v) VALUES(@k,@v)", "@k", k, "@v", v);
        }
        public static string Hash(string s)
        {
            using (var h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "");
        }

        // Rate for a fat value, from the latest rate chart dated on/before the entry date.
        public static double? RateFor(string branch, string animal, DateTime date, double fat)
        {
            DataTable dt = Q("SELECT fat, rate FROM rates WHERE branch=@b AND animal=@a AND rate_date=(SELECT MAX(rate_date) FROM rates WHERE branch=@b AND animal=@a AND rate_date<=@d) ORDER BY fat",
                "@b", branch, "@a", animal, "@d", UI.D8(date));
            int n = dt.Rows.Count;
            if (n == 0) return null;
            double[] f = new double[n], r = new double[n];
            for (int i = 0; i < n; i++) { f[i] = UI.Val(dt.Rows[i][0]); r[i] = UI.Val(dt.Rows[i][1]); }
            if (fat < f[0] - 1e-9 || fat > f[n - 1] + 1e-9) return null;
            for (int i = 0; i < n; i++)
            {
                if (Math.Abs(f[i] - fat) < 1e-9) return r[i];
                if (f[i] > fat)
                {
                    int p = i - 1;
                    return Math.Round(r[p] + (r[i] - r[p]) * (fat - f[p]) / (f[i] - f[p]), 2);
                }
            }
            return null;
        }

        public static void Init()
        {
            Directory.CreateDirectory(Folder);
            using (var c = Open())
            {
                using (var m = new SQLiteCommand(@"
CREATE TABLE IF NOT EXISTS users(id INTEGER PRIMARY KEY AUTOINCREMENT, username TEXT UNIQUE NOT NULL, password TEXT NOT NULL, role TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS settings(k TEXT PRIMARY KEY, v TEXT);
CREATE TABLE IF NOT EXISTS branches(id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT UNIQUE NOT NULL);
CREATE TABLE IF NOT EXISTS producers(code INTEGER PRIMARY KEY, name TEXT NOT NULL, mobile TEXT, bank TEXT, account TEXT, ifsc TEXT, route TEXT, milk_type TEXT, branch TEXT);
CREATE TABLE IF NOT EXISTS customers(id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, mobile TEXT, route TEXT);
CREATE TABLE IF NOT EXISTS rates(id INTEGER PRIMARY KEY AUTOINCREMENT, rate_date TEXT NOT NULL, branch TEXT NOT NULL, animal TEXT NOT NULL, fat REAL NOT NULL, snf REAL, rate REAL NOT NULL);
CREATE TABLE IF NOT EXISTS collection(id INTEGER PRIMARY KEY AUTOINCREMENT, c_date TEXT NOT NULL, shift TEXT NOT NULL, branch TEXT NOT NULL, code INTEGER NOT NULL, animal TEXT NOT NULL, litres REAL NOT NULL, fat REAL NOT NULL, rate REAL NOT NULL, amount REAL NOT NULL);
CREATE INDEX IF NOT EXISTS ix_col ON collection(c_date, branch, code);
CREATE TABLE IF NOT EXISTS deductions(id INTEGER PRIMARY KEY AUTOINCREMENT, branch TEXT NOT NULL, code INTEGER NOT NULL, p_from TEXT NOT NULL, p_to TEXT NOT NULL, deposit REAL, feed REAL, advance REAL, milksale REAL, addition REAL);
CREATE TABLE IF NOT EXISTS ledger(id INTEGER PRIMARY KEY AUTOINCREMENT, l_date TEXT NOT NULL, code INTEGER NOT NULL, kind TEXT NOT NULL, head TEXT, amount REAL NOT NULL, remark TEXT);
CREATE TABLE IF NOT EXISTS sales(id INTEGER PRIMARY KEY AUTOINCREMENT, s_date TEXT NOT NULL, shift TEXT NOT NULL, kind TEXT NOT NULL, customer TEXT, litres REAL NOT NULL, rate REAL NOT NULL, amount REAL NOT NULL);", c))
                    m.ExecuteNonQuery();
            }
            foreach (string col in new string[] { "name_en", "address", "phone", "bank_branch", "status", "taluka", "district", "pin", "member_type", "class", "shares", "email", "ac_type", "rfid", "short_name", "aadhaar", "rate_group", "dpu_id" })
            {
                try { X("ALTER TABLE producers ADD COLUMN " + col + " TEXT"); } catch { }
            }
            if (Convert.ToInt64(S("SELECT COUNT(*) FROM users")) == 0)
                X("INSERT INTO users(username,password,role) VALUES(@u,@p,'Admin')", "@u", "admin", "@p", Hash("admin123"));
            if (Convert.ToInt64(S("SELECT COUNT(*) FROM branches")) == 0)
                X("INSERT INTO branches(name) VALUES(@n)", "@n", "घराळवाडी");
        }

        public static void AutoBackup()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "EkopaDairyBackup");
                Directory.CreateDirectory(dir);
                File.Copy(FilePath, Path.Combine(dir, "dairy_" + DateTime.Now.ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture) + ".db"), true);
                string[] files = Directory.GetFiles(dir, "dairy_*.db");
                Array.Sort(files);
                for (int i = 0; i < files.Length - 15; i++) File.Delete(files[i]);
            }
            catch { }
        }
    }
}
