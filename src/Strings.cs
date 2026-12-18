using System.Globalization;

namespace Dosoli
{
    internal enum Language { English, Turkish }

    internal sealed class LocalizedText
    {
        private readonly string english;
        private readonly string turkish;

        internal LocalizedText(string english, string turkish)
        {
            this.english = english;
            this.turkish = turkish;
        }

        internal string In(Language language)
        {
            return language == Language.Turkish ? turkish : english;
        }

        internal string In(Language language, params object[] arguments)
        {
            var culture = CultureInfo.GetCultureInfo(language == Language.Turkish ? "tr-TR" : "en-US");
            return string.Format(culture, In(language), arguments);
        }

        // Keep transfer results bilingual until the UI displays them.
        internal LocalizedText With(params object[] arguments)
        {
            return new LocalizedText(In(Language.English, arguments), In(Language.Turkish, arguments));
        }
    }

    internal static class Strings
    {
        internal static readonly LocalizedText LanguageLabel = new LocalizedText("Language", "Dil");
        internal static readonly LocalizedText Intro = new LocalizedText(
            "Use a shortcut to send selected items from File Explorer to a destination folder.",
            "Dosya Gezgini’nde seçili öğeleri bir hedef klasöre göndermek için kısayol kullanın.");
        internal static readonly LocalizedText Logo = new LocalizedText("Dosoli logo", "Dosoli logosu");
        internal static readonly LocalizedText DestinationFolder = new LocalizedText("Destination folder", "Hedef klasör");
        internal static readonly LocalizedText DestinationField = new LocalizedText("Destination folder {0}", "Hedef klasör {0}");
        internal static readonly LocalizedText Browse = new LocalizedText("Browse…", "Gözat…");
        internal static readonly LocalizedText BrowseDestination = new LocalizedText("Choose destination folder {0}", "{0}. hedef klasörü seç");
        internal static readonly LocalizedText ChooseFolder = new LocalizedText("Select the destination folder", "Hedef klasörü seçin");
        internal static readonly LocalizedText Shortcut = new LocalizedText("Shortcut", "Kısayol");
        internal static readonly LocalizedText ShortcutButton = new LocalizedText("Shortcut {0}, {1}", "{0}. kısayol, {1}");
        internal static readonly LocalizedText Operation = new LocalizedText("Operation", "İşlem");
        internal static readonly LocalizedText DestinationOperation = new LocalizedText("Operation for destination {0}", "{0}. hedef için işlem");
        internal static readonly LocalizedText BulkOperation = new LocalizedText("Set all destinations to", "Tüm hedefler için işlem");
        internal static readonly LocalizedText Copy = new LocalizedText("Copy", "Kopyala");
        internal static readonly LocalizedText Move = new LocalizedText("Move", "Taşı");
        internal static readonly LocalizedText CopyAll = new LocalizedText("Set all destinations to Copy", "Tüm hedefler için kopyalama işlemini seç");
        internal static readonly LocalizedText MoveAll = new LocalizedText("Set all destinations to Move", "Tüm hedefler için taşıma işlemini seç");
        internal static readonly LocalizedText StartWithWindows = new LocalizedText("Start with Windows", "Windows ile başlat");
        internal static readonly LocalizedText Save = new LocalizedText("Save", "Kaydet");
        internal static readonly LocalizedText OpenSettings = new LocalizedText("Open settings", "Ayarları aç");
        internal static readonly LocalizedText Exit = new LocalizedText("Exit", "Çıkış");
        internal static readonly LocalizedText Cancel = new LocalizedText("Cancel", "İptal");
        internal static readonly LocalizedText ChangeShortcut = new LocalizedText("Change shortcut", "Kısayolu değiştir");
        internal static readonly LocalizedText ShortcutPrompt = new LocalizedText(
            "Press the new key combination.\nCurrent shortcut is {0}",
            "Yeni tuş birleşimine basın.\nMevcut kısayol {0}");
        internal static readonly LocalizedText InvalidShortcut = new LocalizedText(
            "Press a key with Alt, Ctrl, Shift, or Win.\nWindows reserves some shortcuts.",
            "Alt, Ctrl, Shift veya Win ile birlikte bir tuşa basın.\nBazı kısayollar Windows’a ayrılmıştır.");
        internal static readonly LocalizedText ShortcutHint = new LocalizedText(
            "Shortcuts are active only for destinations with a folder path.",
            "Kısayollar, yalnızca klasör yolu girilen hedefler için etkinleşir.");
        internal static readonly LocalizedText FullPathRequired = new LocalizedText(
            @"Enter a full path for destination {0}, such as C:\Archive.",
            @"{0}. hedef için C:\Arşiv gibi tam bir klasör yolu girin.");
        internal static readonly LocalizedText DuplicateShortcut = new LocalizedText(
            "{0} is assigned to more than one destination.", "{0} birden fazla hedefe atanmış.");
        internal static readonly LocalizedText Saved = new LocalizedText("Settings saved.", "Ayarlar kaydedildi.");
        internal static readonly LocalizedText LanguageSaved = new LocalizedText("Language preference saved.", "Dil tercihi kaydedildi.");
        internal static readonly LocalizedText LanguageSaveFailed = new LocalizedText(
            "Could not save the language preference. Error code 0x{0:X8}.",
            "Dil tercihi kaydedilemedi. Hata kodu 0x{0:X8}.");
        internal static readonly LocalizedText LoadFailed = new LocalizedText(
            "Could not load saved settings. You can save your destinations and shortcuts again.",
            "Kayıtlı ayarlar yüklenemedi. Hedeflerinizi ve kısayollarınızı yeniden kaydedebilirsiniz.");
        internal static readonly LocalizedText StartupReadFailed = new LocalizedText(
            "Could not read the Windows startup setting.", "Windows başlangıç ayarı okunamadı.");
        internal static readonly LocalizedText SaveFailed = new LocalizedText("Could not save settings. {0}", "Ayarlar kaydedilemedi. {0}");
        internal static readonly LocalizedText StartupPathTooLong = new LocalizedText(
            "The app path is too long for automatic startup. Move dosoli.exe to a shorter path.",
            "Uygulama yolu otomatik başlatma için çok uzun. dosoli.exe dosyasını daha kısa bir yola taşıyın.");
        internal static readonly LocalizedText UnavailableShortcuts = new LocalizedText(
            "Unavailable shortcuts ({0}). Change them in settings.", "Kullanılamayan kısayollar ({0}). Bunları ayarlardan değiştirin.");
        internal static readonly LocalizedText TransferInProgress = new LocalizedText(
            "A file operation is already in progress.", "Bir dosya işlemi zaten devam ediyor.");
        internal static readonly LocalizedText WaitForTransfer = new LocalizedText(
            "Wait for the file operation to finish before exiting.", "Çıkmadan önce dosya işleminin tamamlanmasını bekleyin.");
        internal static readonly LocalizedText SelectFiles = new LocalizedText(
            "Select a file or folder in File Explorer first.", "Önce Dosya Gezgini’nde bir dosya veya klasör seçin.");
        internal static readonly LocalizedText InvalidSelection = new LocalizedText(
            "The selection includes an item outside the file system.", "Seçimde dosya sisteminin dışında bir öğe var.");
        internal static readonly LocalizedText InvalidDestination = new LocalizedText(
            "The destination folder path is invalid.", "Hedef klasör yolu geçersiz.");
        internal static readonly LocalizedText DestinationNotFound = new LocalizedText(
            "Could not find or open the destination folder.\n{0}", "Hedef klasör bulunamadı veya açılamadı.\n{0}");
        internal static readonly LocalizedText DestinationNotFolder = new LocalizedText(
            "The destination must be a file system folder.\n{0}", "Hedef, dosya sistemindeki bir klasör olmalıdır.\n{0}");
        internal static readonly LocalizedText TransferInterrupted = new LocalizedText(
            "The file operation was interrupted. Check the destination folder.",
            "Dosya işlemi kesintiye uğradı. Hedef klasörü kontrol edin.");
        internal static readonly LocalizedText TransferFailed = new LocalizedText(
            "Could not complete the file operation. {0}", "Dosya işlemi tamamlanamadı. {0}");
        internal static readonly LocalizedText TransferWindowsError = new LocalizedText(
            "Could not complete the file operation. Windows error code {0:X8}.",
            "Dosya işlemi tamamlanamadı. Windows hata kodu {0:X8}.");
    }
}
