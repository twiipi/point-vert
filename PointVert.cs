// Point Vert : un point près de l'horloge de Windows.
// Vert = le PC est calme, orange = le PC travaille.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Point Vert")]
[assembly: AssemblyProduct("Point Vert")]
[assembly: AssemblyDescription("Indique quand le PC est calme ou quand il travaille")]
[assembly: AssemblyVersion("1.0.0.0")]

// Fonctions de Windows utilisées pour les mesures.
static class Native
{
    [DllImport("kernel32.dll")]
    public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();
    [DllImport("ntdll.dll")]
    public static extern int NtQuerySystemInformation(int cls, IntPtr buf, int len, out int ret);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    public static extern uint PdhOpenQueryW(string src, IntPtr user, out IntPtr query);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    public static extern uint PdhAddEnglishCounterW(IntPtr query, string path, IntPtr user, out IntPtr counter);
    [DllImport("pdh.dll")]
    public static extern uint PdhCollectQueryData(IntPtr query);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    public static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint fmt, ref uint size, out uint count, IntPtr buf);
}

// Décide de la couleur, avec un délai pour éviter que le point clignote.
class Etat
{
    public const double SeuilCpu = 20;     // % de processeur à partir duquel le PC « travaille »
    public const double SeuilDisque = 30;  // % de disque à partir duquel le PC « travaille »
    public const double CalmeSec = 15;     // secondes de calme avant de passer au vert
    public const double OccupeSec = 5;     // secondes d'activité avant de passer à l'orange

    public bool Vert;
    double calme, occupe;

    public void Mesure(double cpu, double disque, double dt)
    {
        // Plus de 10 s entre deux mesures : le PC sort sans doute de veille, on repart de zéro.
        if (dt > 10) { Vert = false; calme = occupe = 0; return; }
        if (cpu >= SeuilCpu || disque >= SeuilDisque)
        {
            occupe += dt; calme = 0;
            if (occupe >= OccupeSec) Vert = false;
        }
        else
        {
            calme += dt; occupe = 0;
            if (calme >= CalmeSec) Vert = true;
        }
    }
}

// Lit l'activité du processeur, des disques et le programme le plus actif.
class Mesures
{
    long pIdle, pTotal;
    IntPtr query, counter;
    bool disqueOk;
    IntPtr buf = IntPtr.Zero;
    int bufLen;
    IntPtr dbuf = IntPtr.Zero;
    uint dbufLen;
    Dictionary<long, long[]> avant = new Dictionary<long, long[]>();
    public double Cpu;
    public double Disque = -1;  // -1 = mesure indisponible
    public string TopCpu = "";
    public string TopDisque = "";

    public Mesures()
    {
        try
        {
            disqueOk = Native.PdhOpenQueryW(null, IntPtr.Zero, out query) == 0
                && Native.PdhAddEnglishCounterW(query, "\\PhysicalDisk(*)\\% Idle Time", IntPtr.Zero, out counter) == 0;
            if (disqueOk) Native.PdhCollectQueryData(query);
        }
        catch { disqueOk = false; }
        LireCpu();
        try { LireProgrammes(); } catch { }
    }

    public void Lire()
    {
        LireCpu();
        try { LireDisque(); } catch { Disque = -1; }
        try { LireProgrammes(); } catch { TopCpu = TopDisque = ""; }
    }

    void LireCpu()
    {
        long idle, kernel, user;
        if (!Native.GetSystemTimes(out idle, out kernel, out user)) return;
        long total = kernel + user;
        long dt = total - pTotal, di = idle - pIdle;
        if (dt > 0) Cpu = Math.Max(0, Math.Min(100, 100.0 * (dt - di) / dt));
        pTotal = total; pIdle = idle;
    }

    // Garde la valeur du disque le plus occupé.
    void LireDisque()
    {
        Disque = -1;
        if (!disqueOk || Native.PdhCollectQueryData(query) != 0) return;
        uint taille = dbufLen, nb;
        uint r = Native.PdhGetFormattedCounterArrayW(counter, 0x200, ref taille, out nb, dbuf);
        if (r == 0x800007D2) // tampon trop petit
        {
            if (dbuf != IntPtr.Zero) Marshal.FreeHGlobal(dbuf);
            dbufLen = taille + 1024;
            dbuf = Marshal.AllocHGlobal((int)dbufLen);
            taille = dbufLen;
            r = Native.PdhGetFormattedCounterArrayW(counter, 0x200, ref taille, out nb, dbuf);
        }
        if (r != 0) return;
        for (int i = 0; i < nb; i++)
        {
            IntPtr p = new IntPtr(dbuf.ToInt64() + 24L * i);
            string nom = Marshal.PtrToStringUni(Marshal.ReadIntPtr(p)) ?? "";
            int statut = Marshal.ReadInt32(p, 8);
            if (nom == "_Total" || (statut != 0 && statut != 1)) continue;
            double v = 100 - BitConverter.Int64BitsToDouble(Marshal.ReadInt64(p, 16));
            Disque = Math.Max(Disque, Math.Max(0, Math.Min(100, v)));
        }
    }

    // Parcourt la liste des programmes de Windows (64 bits uniquement).
    void LireProgrammes()
    {
        if (IntPtr.Size != 8) return;
        int besoin, r;
        while ((r = Native.NtQuerySystemInformation(5, buf, bufLen, out besoin)) == unchecked((int)0xC0000004))
        {
            if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf);
            bufLen = Math.Max(besoin, bufLen) + 65536;
            buf = Marshal.AllocHGlobal(bufLen);
        }
        if (r != 0) return;
        var maintenant = new Dictionary<long, long[]>();
        long maxCpu = 0, maxIo = 0;
        string topCpu = "", topIo = "";
        IntPtr p = buf;
        while (true)
        {
            long pid = Marshal.ReadInt64(p, 0x50);
            if (pid != 0)
            {
                long cpu = Marshal.ReadInt64(p, 0x28) + Marshal.ReadInt64(p, 0x30);
                long io = Marshal.ReadInt64(p, 0xE8) + Marshal.ReadInt64(p, 0xF0);
                long debut = Marshal.ReadInt64(p, 0x20);
                maintenant[pid] = new long[] { cpu, io, debut };
                long[] a;
                long dCpu = 0, dIo = 0;
                if (avant.TryGetValue(pid, out a) && a[2] == debut) { dCpu = cpu - a[0]; dIo = io - a[1]; }
                if (dCpu > maxCpu) { maxCpu = dCpu; topCpu = Nom(p, pid); }
                if (dIo > maxIo) { maxIo = dIo; topIo = Nom(p, pid); }
            }
            int suivant = Marshal.ReadInt32(p, 0);
            if (suivant == 0) break;
            p = new IntPtr(p.ToInt64() + suivant);
        }
        avant = maintenant;
        TopCpu = topCpu;
        TopDisque = topIo;
    }

    static string Nom(IntPtr p, long pid)
    {
        if (pid == 4) return "Windows";
        int n = Marshal.ReadInt16(p, 0x38) / 2;
        IntPtr s = Marshal.ReadIntPtr(p, 0x40);
        string nom = s == IntPtr.Zero || n <= 0 ? "Windows" : Marshal.PtrToStringUni(s, n);
        return nom.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? nom.Substring(0, nom.Length - 4) : nom;
    }
}

// L'icône près de l'horloge et son menu (clic droit).
class Appli : ApplicationContext
{
    NotifyIcon icone = new NotifyIcon();
    Icon vert, orange;
    Etat etat = new Etat();
    Mesures mesures = new Mesures();
    Stopwatch montre = Stopwatch.StartNew();
    System.Windows.Forms.Timer minuteur = new System.Windows.Forms.Timer();
    ToolStripMenuItem demarrage;

    public Appli()
    {
        vert = Point_(Color.FromArgb(40, 200, 80));
        orange = Point_(Color.FromArgb(255, 145, 0));
        var menu = new ContextMenuStrip();
        demarrage = new ToolStripMenuItem("Lancer au démarrage de Windows");
        demarrage.Checked = Program.AuDemarrage();
        demarrage.Click += delegate
        {
            try { Program.ReglerDemarrage(!demarrage.Checked); } catch { }
            demarrage.Checked = Program.AuDemarrage();
        };
        menu.Items.Add(demarrage);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Désinstaller", null, delegate
        {
            if (MessageBox.Show("Supprimer Point Vert de ce PC ?", "Point Vert", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Program.Desinstaller();
                Quitter();
            }
        });
        menu.Items.Add("Quitter", null, delegate { Quitter(); });
        icone.ContextMenuStrip = menu;
        icone.Icon = orange;
        icone.Text = "Le PC travaille";
        icone.Visible = true;
        minuteur.Interval = 2000;
        minuteur.Tick += delegate { Tour(); };
        minuteur.Start();
    }

    void Tour()
    {
        double dt = montre.Elapsed.TotalSeconds;
        montre.Restart();
        mesures.Lire();
        etat.Mesure(mesures.Cpu, mesures.Disque, dt);
        Icon i = etat.Vert ? vert : orange;
        if (icone.Icon != i) icone.Icon = i;
        string t = Texte(etat.Vert, mesures.Cpu, mesures.Disque, mesures.TopCpu, mesures.TopDisque);
        if (icone.Text != t) icone.Text = t;
    }

    // Texte de l'infobulle, limité à 63 caractères par Windows.
    public static string Texte(bool vert, double cpu, double disque, string topCpu, string topDisque)
    {
        bool surtoutDisque = disque >= Etat.SeuilDisque && cpu < Etat.SeuilCpu;
        string top = surtoutDisque ? topDisque : topCpu;
        string t = (vert ? "PC calme" : "Le PC travaille") + "\nProc. " + Math.Round(cpu) + " % - Disque " + (disque < 0 ? "?" : Math.Round(disque) + " %");
        if (top != "") t += "\nActif : " + top;
        return t.Length > 63 ? t.Substring(0, 62) + "…" : t;
    }

    void Quitter()
    {
        minuteur.Stop();
        icone.Visible = false;
        ExitThread();
    }

    static Icon Point_(Color c)
    {
        int n = Math.Max(16, SystemInformation.SmallIconSize.Width);
        using (var b = new Bitmap(n, n))
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float m = n * 0.14f;
            using (var br = new SolidBrush(c)) g.FillEllipse(br, m, m, n - 2 * m, n - 2 * m);
            return Icon.FromHandle(b.GetHicon());
        }
    }
}

// Lancement, installation et désinstallation (sans droits administrateur).
static class Program
{
    const string Cle = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string NomCle = "PointVert";
    static string Dossier { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PointVert"); } }
    static string Cible { get { return Path.Combine(Dossier, "PointVert.exe"); } }

    public static bool AuDemarrage()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Cle)) return k != null && k.GetValue(NomCle) != null;
    }

    public static void ReglerDemarrage(bool oui)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(Cle))
        {
            if (oui) k.SetValue(NomCle, "\"" + Cible + "\"");
            else k.DeleteValue(NomCle, false);
        }
    }

    public static void Desinstaller()
    {
        try { ReglerDemarrage(false); } catch { }
        // Un programme ne peut pas effacer son propre fichier : on le fait 3 secondes après la fermeture.
        var p = new ProcessStartInfo("cmd.exe", "/c ping -n 4 127.0.0.1 >nul & rd /s /q \"" + Dossier + "\"");
        p.CreateNoWindow = true;
        p.UseShellExecute = false;
        p.WorkingDirectory = Path.GetTempPath();
        try { Process.Start(p); } catch { }
    }

    [STAThread]
    static void Main(string[] args)
    {
        try { Native.SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles();
        string moi = Application.ExecutablePath;
        // Lancé depuis un autre dossier que le sien : c'est l'installateur.
        if (!string.Equals(moi, Cible, StringComparison.OrdinalIgnoreCase)) { Installer(moi); return; }
        bool premier;
        using (new Mutex(true, "PointVert_instance", out premier))
        {
            if (!premier) return;
            if (args.Length == 2 && args[0] == "--installe")
            {
                Effacer(args[1]);
                var t = new System.Windows.Forms.Timer();
                t.Interval = 500;
                t.Tick += delegate
                {
                    t.Dispose();
                    MessageBox.Show("C'est installé !\n\nSi tu ne vois pas le point à côté de l'horloge, clique sur la petite flèche ^ et fais-le glisser vers l'horloge.\n\nOrange : le PC travaille.\nVert : le PC est calme.", "Point Vert", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };
                t.Start();
            }
            Application.Run(new Appli());
        }
    }

    static void Installer(string moi)
    {
        try
        {
            foreach (var p in Process.GetProcessesByName("PointVert"))
            {
                try
                {
                    if (p.Id != Process.GetCurrentProcess().Id && string.Equals(p.MainModule.FileName, Cible, StringComparison.OrdinalIgnoreCase))
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                }
                catch { }
            }
            Directory.CreateDirectory(Dossier);
            File.Copy(moi, Cible, true);
            ReglerDemarrage(true);
            Process.Start(Cible, "--installe \"" + moi + "\"");
        }
        catch (Exception e)
        {
            MessageBox.Show("L'installation n'a pas marché :\n" + e.Message, "Point Vert", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Efface l'installateur une fois le travail fait (et seulement lui).
    static void Effacer(string f)
    {
        if (!string.Equals(Path.GetFileName(f), "Installer Point Vert.exe", StringComparison.OrdinalIgnoreCase)) return;
        for (int i = 0; i < 20; i++)
        {
            try { File.Delete(f); return; } catch { Thread.Sleep(200); }
        }
    }
}
