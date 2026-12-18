using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml.Linq;
using Microsoft.Win32;

namespace Dosoli
{
    internal struct Shortcut
    {
        internal const uint Alt = 1, Control = 2, Shift = 4, Windows = 8;
        internal readonly Keys Key;
        internal readonly uint Modifiers;

        internal Shortcut(Keys key, uint modifiers)
        {
            Key = key;
            Modifiers = modifiers;
        }

        internal int Code { get { return ((int)Key << 16) | (int)Modifiers; } }

        internal bool IsValid
        {
            get
            {
                return Modifiers > 0 && Modifiers <= (Alt | Control | Shift | Windows)
                    && Key >= Keys.Back && Key <= Keys.OemBackslash && Key != Keys.F12
                    && Key != Keys.ShiftKey && Key != Keys.ControlKey && Key != Keys.Menu
                    && Key != Keys.LWin && Key != Keys.RWin
                    && (Key < Keys.LShiftKey || Key > Keys.RMenu)
                    && (Key != Keys.F4 || Modifiers != Alt)
                    && (Key != Keys.Tab || (Modifiers & Alt) == 0)
                    && (Key != Keys.Escape || (Modifiers & (Alt | Control)) == 0);
            }
        }

        internal string DisplayName(Language language)
        {
            var parts = new List<string>();
            if ((Modifiers & Control) != 0) parts.Add("Ctrl");
            if ((Modifiers & Alt) != 0) parts.Add("Alt");
            if ((Modifiers & Shift) != 0) parts.Add("Shift");
            if ((Modifiers & Windows) != 0) parts.Add("Win");
            parts.Add(Native.KeyName(Key, language));
            return string.Join(" + ", parts);
        }
    }

    internal sealed class Destination
    {
        internal string Path;
        internal Shortcut Shortcut;
        internal bool MoveFiles;
    }

    internal sealed class Settings
    {
        internal const int SlotCount = 10;
        internal readonly Destination[] Destinations = new Destination[SlotCount];
        internal Language Language;

        internal Settings()
        {
            for (int i = 0; i < SlotCount; i++)
                Destinations[i] = new Destination { Path = "", Shortcut = new Shortcut(Keys.D0 + ((i + 1) % 10), Shortcut.Alt) };
        }

        internal static string ExpandPath(string path)
        {
            return Environment.ExpandEnvironmentVariables(path.Trim().Trim('"').Trim());
        }

        internal static bool IsAbsoluteFolderPath(string path)
        {
            // Accept drive roots, UNC shares and extended-length forms of either.
            const string drive = @"[A-Za-z]:[\\/]";
            const string share = @"[^\\/:*?""<>|]+[\\/][^\\/:*?""<>|]+(?:[\\/]|$)";
            if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
                return Regex.IsMatch(path.Substring(8), "^" + share);
            if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
                return Regex.IsMatch(path.Substring(4), "^" + drive);
            return Regex.IsMatch(path, "^(?:" + drive + @"|[\\/]{2}(?![.?][\\/])" + share + ")");
        }
    }

    internal sealed class SettingsStore
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValue = "dosoli";
        private readonly string settingsPath;
        private readonly string legacyPath;

        internal SettingsStore(string settingsDirectory)
        {
            settingsPath = Path.Combine(settingsDirectory, "settings.xml");
            legacyPath = Path.Combine(settingsDirectory, "ayarlar.xml");
        }

        internal Settings Load()
        {
            var settings = new Settings();
            XElement root = ReadSettings();
            settings.Language = (string)root.Attribute("language") == "tr" ? Language.Turkish : Language.English;
            string legacyOperation = (string)root.Attribute("operation");
            foreach (Destination destination in settings.Destinations)
                destination.MoveFiles = legacyOperation == "move";
            var codes = new HashSet<int>();
            var slots = new HashSet<int>();
            foreach (XElement element in root.Elements("destination"))
            {
                int index = (int)element.Attribute("slot");
                var shortcut = new Shortcut((Keys)(int)element.Attribute("key"), (uint)element.Attribute("modifiers"));
                if (index < 0 || index >= Settings.SlotCount || !slots.Add(index) || !shortcut.IsValid)
                    throw new FormatException("The settings file contains an invalid shortcut.");
                settings.Destinations[index] = new Destination
                {
                    Path = element.Value,
                    Shortcut = shortcut,
                    MoveFiles = ((string)element.Attribute("operation") ?? legacyOperation) == "move"
                };
            }
            foreach (Destination destination in settings.Destinations)
                if (!codes.Add(destination.Shortcut.Code))
                    throw new FormatException("The settings file contains duplicate shortcuts.");
            return settings;
        }

        private XElement ReadSettings()
        {
            MigrateLegacySettings();
            if (!File.Exists(settingsPath)) return new XElement("dosoli");
            XElement root = XElement.Load(settingsPath);
            if (root.Name != "dosoli") throw new FormatException("The settings file format is invalid.");
            return root;
        }

        private void MigrateLegacySettings()
        {
            if (File.Exists(settingsPath) || !File.Exists(legacyPath)) return;

            try { File.Move(legacyPath, settingsPath); }
            catch (IOException)
            {
                // Another instance can migrate the file between the checks and the move.
                if (!File.Exists(settingsPath)) throw;
            }
        }

        internal void Save(Settings settings, bool startWithWindows)
        {
            var root = new XElement("dosoli");
            SetLanguage(root, settings.Language);
            for (int i = 0; i < Settings.SlotCount; i++)
            {
                Destination destination = settings.Destinations[i];
                root.Add(new XElement("destination", new XAttribute("slot", i),
                    new XAttribute("key", (int)destination.Shortcut.Key),
                    new XAttribute("modifiers", destination.Shortcut.Modifiers),
                    new XAttribute("operation", destination.MoveFiles ? "move" : "copy"), destination.Path));
            }

            object previousRunValue = ReadStartupValue();
            string startupCommand = startWithWindows ? '"' + Application.ExecutablePath + "\" --tray" : null;
            if (startupCommand != null && startupCommand.Length > 260)
                throw new IOException(Strings.StartupPathTooLong.In(settings.Language));

            WriteSettings(root, startupCommand, previousRunValue);
        }

        internal void SaveLanguage(Language language)
        {
            XElement root = ReadSettings();
            SetLanguage(root, language);
            WriteSettings(root);
        }

        private static void SetLanguage(XElement root, Language language)
        {
            root.SetAttributeValue("language", language == Language.Turkish ? "tr" : "en");
        }

        private void WriteSettings(XElement root, string startupCommand = null, object previousRunValue = null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));
            string temporaryPath = settingsPath + ".tmp";
            bool startupChanged = !Equals(previousRunValue, startupCommand);
            try
            {
                root.Save(temporaryPath);
                if (startupChanged) WriteStartupValue(startupCommand);
                try
                {
                    if (File.Exists(settingsPath)) File.Replace(temporaryPath, settingsPath, null);
                    else File.Move(temporaryPath, settingsPath);
                }
                catch
                {
                    if (startupChanged) WriteStartupValue(previousRunValue);
                    throw;
                }
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }

        internal static bool StartsWithWindows()
        {
            return ReadStartupValue() != null;
        }

        private static object ReadStartupValue()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                return key == null ? null : key.GetValue(RunValue, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        }

        private static void WriteStartupValue(object value)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (value == null) key.DeleteValue(RunValue, false);
                else key.SetValue(RunValue, Convert.ToString(value, CultureInfo.InvariantCulture), RegistryValueKind.String);
            }
        }
    }
}
