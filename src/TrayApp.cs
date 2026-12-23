using System;
using System.Drawing;
using System.Windows.Forms;

namespace StayAwake
{
    /// <summary>The whole app: a tray icon, its menu, and a timer that keeps the PC awake.</summary>
    public sealed class TrayApp : ApplicationContext
    {
        static readonly int[] DurationMinutes = { 0, 15, 30, 60, 120, 240, 480 };
        static readonly int[] NudgeChoices = { 30, 60, 120, 240 };

        readonly Settings settings;
        readonly NotifyIcon tray;
        readonly Icon iconOn, iconOff;
        readonly Timer timer;

        readonly ToolStripMenuItem statusItem, activeItem, durationMenu, displayItem, lockItem, nudgeMenu, startupItem;

        DateTime? untilLocal;   // null = indefinitely
        int chosenMinutes;      // the "Keep awake for" choice (0 = indefinitely)

        public TrayApp(Settings s)
        {
            settings = s;
            Size sz = SystemInformation.SmallIconSize;
            iconOn = CupIcon.Create(sz.Width, true);
            iconOff = CupIcon.Create(sz.Width, false);

            ContextMenuStrip menu = new ContextMenuStrip();
            statusItem = new ToolStripMenuItem("StayAwake") { Enabled = false };
            statusItem.Font = new Font(statusItem.Font, FontStyle.Bold);
            activeItem = new ToolStripMenuItem("Keep awake", null, delegate { SetActive(!settings.Active, 0); });

            durationMenu = new ToolStripMenuItem("Keep awake for");
            foreach (int m in DurationMinutes)
            {
                int minutes = m;
                ToolStripMenuItem it = new ToolStripMenuItem(DurationLabel(m), null, delegate
                {
                    SetActive(true, minutes);
                });
                it.Tag = m;
                durationMenu.DropDownItems.Add(it);
            }

            displayItem = new ToolStripMenuItem("Keep screen on", null, delegate
            {
                settings.KeepDisplayOn = !settings.KeepDisplayOn; settings.Save(); Refresh();
            });
            lockItem = new ToolStripMenuItem("Prevent auto-lock", null, delegate
            {
                settings.PreventLock = !settings.PreventLock; settings.Save(); Refresh();
            });
            lockItem.ToolTipText = "When you've been idle, sends an invisible F15 key press so Windows doesn't lock the screen.";

            nudgeMenu = new ToolStripMenuItem("Nudge after idle for");
            foreach (int sec in NudgeChoices)
            {
                int seconds = sec;
                ToolStripMenuItem it = new ToolStripMenuItem(sec < 60 ? sec + " seconds" : (sec / 60) + (sec == 60 ? " minute" : " minutes"), null, delegate
                {
                    settings.NudgeSeconds = seconds; settings.Save(); Refresh();
                });
                it.Tag = sec;
                nudgeMenu.DropDownItems.Add(it);
            }

            startupItem = new ToolStripMenuItem("Start with Windows", null, delegate { ToggleStartup(); });

            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(activeItem);
            menu.Items.Add(durationMenu);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(displayItem);
            menu.Items.Add(lockItem);
            menu.Items.Add(nudgeMenu);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(startupItem);
            menu.Items.Add(new ToolStripMenuItem("Exit", null, delegate { ExitThread(); }));
            menu.Opening += delegate { Refresh(); };

            tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
            tray.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) SetActive(!settings.Active, 0);
            };

            timer = new Timer { Interval = 5000 };
            timer.Tick += delegate { Tick(); };
            timer.Start();

            Refresh();

            if (!settings.Welcomed)
            {
                settings.Welcomed = true;
                settings.Save();
                tray.ShowBalloonTip(5000, "StayAwake is running",
                    "Your PC will stay awake and unlocked. Click the cup to pause, right-click for options.", ToolTipIcon.Info);
            }
        }

        void SetActive(bool active, int minutes)
        {
            settings.Active = active;
            chosenMinutes = active ? minutes : 0;
            untilLocal = active && minutes > 0 ? DateTime.Now.AddMinutes(minutes) : (DateTime?)null;
            settings.Save();
            Refresh();
        }

        void Tick()
        {
            if (settings.Active && untilLocal.HasValue && DateTime.Now >= untilLocal.Value)
            {
                SetActive(false, 0);
                tray.ShowBalloonTip(4000, "StayAwake paused", "The timer ran out. Your PC can sleep and lock normally again.", ToolTipIcon.Info);
                return;
            }
            if (!settings.Active) return;

            Native.Apply(true, settings.KeepDisplayOn);
            if (settings.PreventLock && Native.IdleMilliseconds() >= (uint)settings.NudgeSeconds * 1000u)
            {
                Native.SendF15();
            }
            UpdateTooltip();
        }

        /// <summary>Applies the current state to Windows and redraws the icon/menu.</summary>
        void Refresh()
        {
            Native.Apply(settings.Active, settings.KeepDisplayOn);

            tray.Icon = settings.Active ? iconOn : iconOff;
            statusItem.Text = settings.Active ? "StayAwake - " + RemainingText() : "StayAwake - paused";
            activeItem.Checked = settings.Active;
            foreach (ToolStripMenuItem it in durationMenu.DropDownItems)
            {
                it.Checked = settings.Active && (int)it.Tag == chosenMinutes;
            }
            displayItem.Checked = settings.KeepDisplayOn;
            lockItem.Checked = settings.PreventLock;
            nudgeMenu.Enabled = settings.PreventLock;
            foreach (ToolStripMenuItem it in nudgeMenu.DropDownItems) it.Checked = (int)it.Tag == settings.NudgeSeconds;
            try { startupItem.Checked = Settings.IsStartupEnabled(Application.ExecutablePath); } catch (Exception) { }
            UpdateTooltip();
        }

        void UpdateTooltip()
        {
            string t;
            if (!settings.Active) t = "StayAwake: paused";
            else
            {
                t = "StayAwake: on, " + RemainingText();
                t += settings.PreventLock ? "\nNo sleep, no auto-lock" : (settings.KeepDisplayOn ? "\nNo sleep, screen on" : "\nNo sleep");
            }
            if (t.Length > 63) t = t.Substring(0, 63);   // Windows limit for tray tooltips
            tray.Text = t;
            if (settings.Active) statusItem.Text = "StayAwake - " + RemainingText();
        }

        string RemainingText()
        {
            if (!untilLocal.HasValue) return "indefinitely";
            TimeSpan left = untilLocal.Value - DateTime.Now;
            if (left < TimeSpan.Zero) left = TimeSpan.Zero;
            return "until " + untilLocal.Value.ToShortTimeString() + " (" +
                   (left.TotalHours >= 1 ? (int)left.TotalHours + "h " + left.Minutes + "m" : Math.Max(1, (int)Math.Ceiling(left.TotalMinutes)) + "m") + " left)";
        }

        void ToggleStartup()
        {
            try
            {
                string exe = Application.ExecutablePath;
                Settings.SetStartup(exe, !Settings.IsStartupEnabled(exe));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Couldn't change the startup setting:\n" + ex.Message, "StayAwake", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            Refresh();
        }

        static string DurationLabel(int minutes)
        {
            if (minutes == 0) return "Indefinitely";
            if (minutes < 60) return minutes + " minutes";
            return (minutes / 60) + (minutes == 60 ? " hour" : " hours");
        }

        protected override void ExitThreadCore()
        {
            timer.Stop();
            Native.Apply(false, false);  // hand power management back to Windows
            tray.Visible = false;
            tray.Dispose();
            base.ExitThreadCore();
        }
    }
}
