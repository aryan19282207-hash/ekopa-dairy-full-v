EKOPA DUDH DAIRY PRO - FULL VERSION (Windows 7 SP1, .NET Framework 4.0 or newer)

Modules: login + users, branch / producer (full form) / customer masters, rate chart (cow & buffalo),
morning & evening collection with receipt print popup, bill process (deductions),
A4 bill preview and print (with logo), bill print (select farmers, NEFT file),
nave / jama / member payment, milk sales and sangh sales, dairy register, balance due,
backup / restore (auto backup on exit), settings (dairy name, logo).

BUILD (GitHub):
1. Create a new PRIVATE repository, e.g. ekopa-dairy-full.
2. Upload the 17 files from this zip (all in the main folder, no sub-folders):
   EkopaDairyPro.csproj, Logo.png, .gitignore and the 15 .cs files.
3. Create the file .github/workflows/build.yml (Add file > Create new file) and paste build.yml.
4. Actions tab > wait for the green tick > download artifact EkopaDairyPro-Win7.

RUN on the dairy PC (Windows 7 SP1 + any .NET Framework 4.x (4.0 is enough)):
Unzip the artifact, run EkopaDairyPro.exe. First login: admin / admin123.
Order: Branch > Producers (milk type: गाय or म्हैस) > Rate chart > Collection.
Data file: %LocalAppData%\EkopaDairy\dairy.db
Auto backups: Documents\EkopaDairyBackup
