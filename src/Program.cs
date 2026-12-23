using System;
using System.Threading;
using System.Windows.Forms;

namespace StayAwake
{
    internal static class Program
    {
        /// <summary>
        /// Usage: StayAwake.exe [--paused]
        ///   --paused   start in the tray without keeping the PC awake (click the cup to start)
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            bool created;
            using (Mutex single = new Mutex(true, @"Local\StayAwake.SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show("StayAwake is already running - look for the coffee cup in the system tray\n(you may need to click the ^ arrow).",
                        "StayAwake", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Settings s = Settings.Load();
                foreach (string a in args)
                    if (a.Equals("--paused", StringComparison.OrdinalIgnoreCase)) s.Active = false;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp(s));
                GC.KeepAlive(single);
            }
        }
    }
}
