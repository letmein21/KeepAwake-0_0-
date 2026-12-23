using System;
using Microsoft.Win32;

namespace StayAwake
{
    /// <summary>User preferences, stored per-user in HKCU\Software\StayAwake (no admin rights needed).</summary>
    public sealed class Settings
    {
        const string KeyPath = @"Software\StayAwake";
        const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunValueName = "StayAwake";

        public bool Active = true;          // keep the PC awake
        public bool KeepDisplayOn = true;   // also keep the monitor from turning off
        public bool PreventLock = true;     // simulate a harmless key press when idle so the PC doesn't auto-lock
        public int NudgeSeconds = 60;       // how long you must be idle before a simulated key press
        public bool Welcomed = false;       // first-run balloon already shown

        public static Settings Load()
        {
            Settings s = new Settings();
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KeyPath))
            {
                if (k == null) return s;
                s.Active = ReadBool(k, "Active", s.Active);
                s.KeepDisplayOn = ReadBool(k, "KeepDisplayOn", s.KeepDisplayOn);
                s.PreventLock = ReadBool(k, "PreventLock", s.PreventLock);
                s.Welcomed = ReadBool(k, "Welcomed", s.Welcomed);
                object n = k.GetValue("NudgeSeconds");
                if (n is int && (int)n >= 5 && (int)n <= 3600) s.NudgeSeconds = (int)n;
            }
            return s;
        }

        public void Save()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    k.SetValue("Active", Active ? 1 : 0, RegistryValueKind.DWord);
                    k.SetValue("KeepDisplayOn", KeepDisplayOn ? 1 : 0, RegistryValueKind.DWord);
                    k.SetValue("PreventLock", PreventLock ? 1 : 0, RegistryValueKind.DWord);
                    k.SetValue("Welcomed", Welcomed ? 1 : 0, RegistryValueKind.DWord);
                    k.SetValue("NudgeSeconds", NudgeSeconds, RegistryValueKind.DWord);
                }
            }
            catch (Exception) { /* settings are a convenience; never crash over them */ }
        }

        static bool ReadBool(RegistryKey k, string name, bool fallback)
        {
            object v = k.GetValue(name);
            return v is int ? (int)v != 0 : fallback;
        }

        // ---- Start with Windows (per-user Run key) ----

        static string RunCommand(string exePath) { return "\"" + exePath + "\""; }

        public static bool IsStartupEnabled(string exePath)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKeyPath))
            {
                string v = k == null ? null : k.GetValue(RunValueName) as string;
                return v != null && string.Equals(v, RunCommand(exePath), StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void SetStartup(string exePath, bool enabled)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            {
                if (enabled) k.SetValue(RunValueName, RunCommand(exePath), RegistryValueKind.String);
                else k.DeleteValue(RunValueName, false);
            }
        }
    }
}
