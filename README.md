# dosoli

dosoli is a Windows system tray app that copies or moves selected files and folders from File Explorer to a destination folder using a keyboard shortcut.

## Download for Windows

[**Download dosoli.exe for Windows 10 and 11**](https://github.com/ytasan/dosoli/releases/latest/download/dosoli.exe)

Open the downloaded `dosoli.exe` to start the app. No installation or build is required.

## Usage

1. Enter a folder path in any of the ten destination fields or click **Browse…** to select a folder. The default shortcuts are `Alt+1` through `Alt+0`. To change a shortcut, click its button and press the new key combination.
2. Select **Copy** or **Move** for each destination. Use **Set all destinations to** to apply the same operation to every row at once. To launch dosoli at sign-in, check **Start with Windows**. Click **Save**.
3. Select one or more items in File Explorer and press the shortcut for the destination. The destination folder must be accessible during the operation. If items with the same names already exist there, Windows displays a file conflict dialog.

Choose **Türkçe** or **English** from **Language** in Settings. The language changes immediately and is remembered when you restart dosoli.

dosoli keeps running in the system tray when you close the settings window. Double-click the tray icon to reopen settings. To quit, right-click the icon and select **Exit**. If **Start with Windows** is enabled, dosoli opens directly in the system tray when you sign in.

## Build

On Windows 10 or 11, run the command below from the project folder. The script uses the .NET Framework compiler included with Windows and produces `dist\dosoli.exe`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```
