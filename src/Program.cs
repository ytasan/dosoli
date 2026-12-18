using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Dosoli")]
[assembly: AssemblyDescription("Copy and move shortcuts for File Explorer")]
[assembly: AssemblyProduct("Dosoli")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Dosoli
{
    internal static class Program
    {
        private const string InstanceId = "dosoli.611eaa3b-4d69-4a1c-b245-5dccf8a8c94b";
        internal static readonly int OpenMessage = Native.RegisterWindowMessage(InstanceId + ".OpenSettings");

        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool startInTray = Array.IndexOf(args, "--tray") >= 0;
            bool firstInstance;
            using (var instance = new Mutex(true, @"Local\" + InstanceId, out firstInstance))
            {
                if (!firstInstance)
                {
                    if (!startInTray && OpenMessage != 0) Native.SendNotifyMessage(new IntPtr(0xffff), OpenMessage, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                string settingsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "dosoli");
                using (Stream trayIconStream = typeof(Program).Assembly.GetManifestResourceStream("Dosoli.TrayIcon"))
                using (var icon = new Icon(trayIconStream, SystemInformation.IconSize))
                using (var trayIcon = new Icon(icon, SystemInformation.SmallIconSize))
                using (var context = new DosoliContext(icon, trayIcon, new SettingsStore(settingsDirectory), startInTray))
                    Application.Run(context);
            }
        }
    }

    internal sealed class DosoliContext : ApplicationContext
    {
        private readonly SettingsStore store;
        private readonly SettingsForm form;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem openSettings;
        private readonly ToolStripMenuItem exit;
        private readonly ExplorerHotkeys hotkeys;
        private Settings settings;
        private bool transferring;
        private bool disposed;

        internal DosoliContext(Icon icon, Icon trayIcon, SettingsStore store, bool startInTray)
        {
            this.store = store;
            LocalizedText loadError = null;
            bool autoStart = false;
            try { settings = store.Load(); }
            catch (Exception)
            {
                settings = new Settings();
                loadError = Strings.LoadFailed;
            }
            try { autoStart = SettingsStore.StartsWithWindows(); }
            catch (Exception)
            {
                loadError = Strings.StartupReadFailed;
            }

            form = new SettingsForm(icon, settings, autoStart, Save, ChangeLanguage);
            form.FormClosed += delegate { ExitThread(); };
            form.OpenRequested += ShowSettings;
            form.HotkeyPressed += OnHotkey;
            menu = new ContextMenuStrip();
            openSettings = new ToolStripMenuItem();
            openSettings.Click += delegate { ShowSettings(); };
            exit = new ToolStripMenuItem();
            exit.Click += delegate { ExitFromTray(); };
            menu.Items.AddRange(new ToolStripItem[] { openSettings, new ToolStripSeparator(), exit });
            UpdateTrayLanguage();
            tray = new NotifyIcon { Icon = trayIcon, Text = "dosoli", ContextMenuStrip = menu, Visible = true };
            tray.DoubleClick += delegate { ShowSettings(); };
            hotkeys = new ExplorerHotkeys(form.Handle, ReportWarning);
            hotkeys.Apply(settings);
            if (loadError != null) ReportWarning(loadError.In(settings.Language));
            if (!startInTray) ShowSettings();
        }

        private string Save(Settings updated, bool startWithWindows)
        {
            try { store.Save(updated, startWithWindows); }
            catch (Exception error)
            {
                return Strings.SaveFailed.In(settings.Language, error.Message);
            }

            settings = updated;
            hotkeys.Apply(updated);
            return null;
        }

        private string ChangeLanguage(Language language)
        {
            try { store.SaveLanguage(language); }
            catch (Exception error)
            {
                return Strings.LanguageSaveFailed.In(settings.Language, error.HResult);
            }

            settings.Language = language;
            UpdateTrayLanguage();
            return null;
        }

        private void UpdateTrayLanguage()
        {
            openSettings.Text = Strings.OpenSettings.In(settings.Language);
            exit.Text = Strings.Exit.In(settings.Language);
        }

        private void ShowSettings()
        {
            if (disposed) return;
            form.Show();
            if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
            // The launcher can override the first ShowWindow call with a hidden startup state.
            if (!Native.IsWindowVisible(form.Handle)) Native.ShowWindow(form.Handle, 5);
            form.Activate();
        }

        private void OnHotkey(int id, int shortcutCode)
        {
            IntPtr explorer = Native.GetForegroundWindow();
            int index = id - ExplorerHotkeys.FirstId;
            if (disposed || !Native.IsExplorerWindow(explorer) || !hotkeys.IsRegistered(index)) return;
            Destination destination = settings.Destinations[index];
            if (shortcutCode != destination.Shortcut.Code) return;
            if (transferring)
            {
                ReportWarning(Strings.TransferInProgress.In(settings.Language));
                return;
            }

            transferring = true;
            var worker = new Thread(delegate()
            {
                LocalizedText message;
                try { message = ExplorerFiles.Transfer(explorer, destination.Path, destination.MoveFiles); }
                catch (Exception error) { message = Strings.TransferFailed.With(error.Message); }

                try
                {
                    form.BeginInvoke((Action)delegate
                    {
                        transferring = false;
                        if (message != null) ReportWarning(message.In(settings.Language));
                    });
                }
                catch (InvalidOperationException) { } // The Windows session can end during a transfer.
            });
            worker.IsBackground = true;
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }

        private void ReportWarning(string message)
        {
            if (disposed) return;
            form.SetStatus(message, true);
            tray.ShowBalloonTip(4500, "Dosoli", message, ToolTipIcon.Warning);
        }

        private void ExitFromTray()
        {
            if (transferring)
            {
                ReportWarning(Strings.WaitForTransfer.In(settings.Language));
                return;
            }
            form.ExitRequested = true;
            form.Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !disposed)
            {
                disposed = true;
                hotkeys.Dispose();
                tray.Visible = false;
                tray.Dispose();
                menu.Dispose();
                form.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class ExplorerHotkeys : IDisposable
    {
        internal const int FirstId = 100;
        private readonly IntPtr window;
        private readonly IntPtr hook;
        private readonly Action<string> report;
        private readonly Native.WinEventCallback callback;
        private readonly System.Windows.Forms.Timer foregroundCheck;
        private readonly bool[] registered = new bool[Settings.SlotCount];
        private Settings settings;
        private bool explorerWasActive;
        private string lastConflict;

        internal ExplorerHotkeys(IntPtr window, Action<string> report)
        {
            this.window = window;
            this.report = report;
            callback = ForegroundChanged;
            hook = Native.SetWinEventHook(Native.ForegroundEvent, Native.ForegroundEvent, IntPtr.Zero, callback, 0, 0, 0);
            // Explorer activation can change without a foreground event reaching this message loop.
            foregroundCheck = new System.Windows.Forms.Timer { Interval = 150 };
            foregroundCheck.Tick += delegate { UpdateForForeground(); };
            foregroundCheck.Start();
        }

        internal bool IsRegistered(int index)
        {
            return index >= 0 && index < registered.Length && registered[index];
        }

        internal void Apply(Settings updated)
        {
            Unregister();
            settings = updated;
            lastConflict = null;
            explorerWasActive = false;
            UpdateForForeground();
        }

        private void ForegroundChanged(IntPtr ignoredHook, uint eventType, IntPtr changedWindow,
            int objectId, int childId, uint thread, uint timestamp)
        {
            UpdateForForeground();
        }

        private void UpdateForForeground()
        {
            if (settings == null) return;
            bool active = Native.IsExplorerWindow(Native.GetForegroundWindow());
            if (active == explorerWasActive) return;
            explorerWasActive = active;
            if (!active)
            {
                Unregister();
                return;
            }

            var conflicts = new List<string>();
            for (int i = 0; i < registered.Length; i++)
            {
                Destination destination = settings.Destinations[i];
                if (destination.Path.Length == 0) continue;
                Shortcut shortcut = destination.Shortcut;
                registered[i] = Native.RegisterHotKey(window, FirstId + i, shortcut.Modifiers | Native.ModNoRepeat, (uint)shortcut.Key);
                if (!registered[i]) conflicts.Add(shortcut.DisplayName(settings.Language));
            }
            string conflict = conflicts.Count == 0 ? null : string.Join(", ", conflicts);
            if (conflict != null && conflict != lastConflict)
                report(Strings.UnavailableShortcuts.In(settings.Language, conflict));
            lastConflict = conflict;
        }

        private void Unregister()
        {
            for (int i = 0; i < registered.Length; i++)
            {
                if (!registered[i]) continue;
                Native.UnregisterHotKey(window, FirstId + i);
                registered[i] = false;
            }
        }

        public void Dispose()
        {
            foregroundCheck.Dispose();
            if (hook != IntPtr.Zero) Native.UnhookWinEvent(hook);
            Unregister();
            GC.KeepAlive(callback);
        }
    }
}
