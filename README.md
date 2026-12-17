# Dosoli

Dosoli is a Windows system tray app that copies or moves selected files and folders from File Explorer to a destination folder using a keyboard shortcut.

## Usage

1. Open `dist\dosoli.exe`.
2. Enter a folder path in any of the ten destination fields or click **Browse…** to select a folder. The default shortcuts are `Alt+1` through `Alt+0`. To change a shortcut, click its button and press the new key combination.
3. Select **Copy** or **Move**. To launch Dosoli at sign-in, check **Start with Windows**. Click **Save**.
4. Select one or more items in File Explorer and press the shortcut for the destination. The destination folder must be accessible during the operation. If items with the same names already exist there, Windows displays a file conflict dialog.

Dosoli keeps running in the system tray when you close the settings window. Double-click the tray icon to reopen settings. To quit, right-click the icon and select **Exit**. If **Start with Windows** is enabled, Dosoli opens directly in the system tray when you sign in.

## Build

On Windows 10 or 11, run the command below from the project folder. The script uses the .NET Framework compiler included with Windows and produces `dist\dosoli.exe`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```
