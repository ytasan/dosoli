using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Dosoli
{
    internal static class Native
    {
        internal const int WmHotkey = 0x0312;
        internal const int ModNoRepeat = 0x4000;
        internal const uint ForegroundEvent = 3;

        internal delegate void WinEventCallback(IntPtr hook, uint eventType, IntPtr window,
            int objectId, int childId, uint thread, uint time);

        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        internal static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        internal static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        internal static extern bool IsChild(IntPtr parent, IntPtr child);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, StringBuilder className, int capacity);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern int RegisterWindowMessage(string message);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern bool SendNotifyMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

        [DllImport("user32.dll")]
        internal static extern bool UnregisterHotKey(IntPtr window, int id);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module,
            WinEventCallback callback, uint process, uint thread, uint flags);

        [DllImport("user32.dll")]
        internal static extern bool UnhookWinEvent(IntPtr hook);

        [DllImport("user32.dll")]
        internal static extern short GetKeyState(int key);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint MapVirtualKey(uint key, uint mapType);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetKeyNameText(int parameter, StringBuilder text, int capacity);

        internal static bool IsExplorerWindow(IntPtr window)
        {
            if (window == IntPtr.Zero) return false;
            var name = new StringBuilder(32);
            GetClassName(window, name, name.Capacity);
            return name.ToString() == "CabinetWClass" || name.ToString() == "ExploreWClass";
        }

        internal static IntPtr VisibleExplorerTab(IntPtr window)
        {
            IntPtr tab = IntPtr.Zero;
            while ((tab = FindWindowEx(window, tab, "ShellTabWindowClass", null)) != IntPtr.Zero)
                if (IsWindowVisible(tab)) return tab;
            return IntPtr.Zero;
        }

        internal static string KeyName(Keys key, Language language)
        {
            bool turkish = language == Language.Turkish;
            if (key >= Keys.D0 && key <= Keys.D9) return (key - Keys.D0).ToString();
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                return (turkish ? "Sayısal tuş " : "Num Pad ") + (key - Keys.NumPad0);
            switch (key)
            {
                case Keys.Space: return turkish ? "Boşluk" : "Space";
                case Keys.Enter: return "Enter";
                case Keys.Back: return turkish ? "Geri silme" : "Backspace";
                case Keys.Delete: return turkish ? "Sil" : "Delete";
                case Keys.Left: return turkish ? "Sol ok" : "Left Arrow";
                case Keys.Right: return turkish ? "Sağ ok" : "Right Arrow";
                case Keys.Up: return turkish ? "Yukarı ok" : "Up Arrow";
                case Keys.Down: return turkish ? "Aşağı ok" : "Down Arrow";
            }
            uint scanCode = MapVirtualKey((uint)key, 4);
            var text = new StringBuilder(64);
            int parameter = (int)((scanCode & 0xff) << 16);
            if (scanCode > 0xff) parameter |= 1 << 24;
            return GetKeyNameText(parameter, text, text.Capacity) > 0 ? text.ToString() : key.ToString();
        }
    }
}
