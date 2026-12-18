using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Dosoli
{
    internal sealed class SettingsForm : Form
    {
        private const int CopyOperation = 0;
        private const int MoveOperation = 1;
        private static readonly Color Ink = Color.FromArgb(0x11, 0x18, 0x27);
        private static readonly Color Muted = Color.FromArgb(79, 95, 113);
        private static readonly Color Accent = Color.FromArgb(0x4F, 0x46, 0xE5);
        private static readonly Color Line = Color.FromArgb(196, 207, 220);
        private readonly Image logo;
        private readonly PictureBox wordmark;
        private readonly Label intro;
        private readonly Label destinationHeading = Heading();
        private readonly Label shortcutHeading = Heading();
        private readonly Label operationHeading = Heading();
        private readonly Label bulkOperationLabel = Heading();
        private readonly Label languageLabel = Heading();
        private readonly TextBox[] paths = new TextBox[Settings.SlotCount];
        private readonly Button[] browseButtons = new Button[Settings.SlotCount];
        private readonly Button[] shortcutButtons = new Button[Settings.SlotCount];
        private readonly Shortcut[] shortcuts = new Shortcut[Settings.SlotCount];
        private readonly ComboBox[] operations = new ComboBox[Settings.SlotCount];
        private readonly Button copy = MakeButton(false);
        private readonly Button move = MakeButton(false);
        private readonly Button saveButton = MakeButton(true);
        private readonly CheckBox startWithWindows = new CheckBox { AutoSize = true, Anchor = AnchorStyles.Left };
        private readonly ComboBox languageSelector = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Width = 104, Margin = new Padding(4, 0, 0, 0)
        };
        private readonly Label status = new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true
        };
        private readonly Func<Settings, bool, string> save;
        private readonly Func<Language, string> saveLanguage;
        private Language language;
        internal event Action<int, int> HotkeyPressed;
        internal event Action OpenRequested;
        internal bool ExitRequested;

        internal SettingsForm(Icon icon, Settings settings, bool autoStart, Func<Settings, bool, string> save,
            Func<Language, string> saveLanguage)
        {
            this.save = save;
            this.saveLanguage = saveLanguage;
            language = settings.Language;
            Text = "dosoli";
            Icon = icon;
            Font = new Font("Segoe UI", 9F);
            AutoScaleMode = AutoScaleMode.Font;
            AutoScaleDimensions = new SizeF(7F, 15F);
            BackColor = Color.FromArgb(245, 248, 252);
            ForeColor = Ink;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(752, 642);
            MinimumSize = new Size(665, 646);
            MaximizeBox = false;

            var layout = new TableLayoutPanel { ColumnCount = 1, RowCount = 3, Dock = DockStyle.Fill, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 59));
            Controls.Add(layout);

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            using (Stream logoStream = typeof(SettingsForm).Assembly.GetManifestResourceStream("Dosoli.Logo"))
            using (var image = new Bitmap(logoStream))
                logo = image.Clone(new Rectangle(255, 147, 1661, 450), image.PixelFormat);
            wordmark = new PictureBox
            {
                Image = logo, SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(23, 12), Size = new Size(154, 44)
            };
            intro = new Label
            {
                ForeColor = Muted, Location = new Point(23, 62), AutoSize = true
            };
            var divider = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(224, 231, 241) };
            header.Controls.AddRange(new Control[] { wordmark, intro, divider });
            layout.Controls.Add(header, 0, 0);

            var body = new TableLayoutPanel { RowCount = 2, ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(23, 13, 23, 0), Margin = Padding.Empty };
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 83));
            layout.Controls.Add(body, 0, 1);
            body.Controls.Add(BuildDestinations(settings), 0, 0);

            var options = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = new Padding(0, 7, 0, 0),
                Padding = new Padding(11, 4, 11, 4), BackColor = Color.White
            };
            options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            options.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            options.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            options.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            var operation = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, WrapContents = false };
            bulkOperationLabel.Margin = new Padding(3, 7, 16, 0);
            copy.Dock = DockStyle.None;
            copy.Size = new Size(70, 25);
            copy.Margin = new Padding(0, 3, 7, 0);
            copy.Click += delegate { SetAllOperations(CopyOperation); };
            move.Dock = DockStyle.None;
            move.Size = copy.Size;
            move.Margin = new Padding(0, 3, 0, 0);
            move.Click += delegate { SetAllOperations(MoveOperation); };
            operation.Controls.AddRange(new Control[] { bulkOperationLabel, copy, move });
            startWithWindows.Checked = autoStart;
            var languageOption = new FlowLayoutPanel
            {
                AutoSize = true, Anchor = AnchorStyles.Right, WrapContents = false, Margin = Padding.Empty
            };
            languageLabel.Margin = new Padding(0, 4, 6, 0);
            languageSelector.Items.AddRange(new[] { "English", "Türkçe" });
            languageSelector.SelectedIndex = (int)language;
            languageSelector.SelectedIndexChanged += delegate { ChangeLanguage(); };
            languageOption.Controls.AddRange(new Control[] { languageLabel, languageSelector });
            options.Controls.Add(operation, 0, 0);
            options.SetColumnSpan(operation, 2);
            options.Controls.Add(startWithWindows, 0, 1);
            options.Controls.Add(languageOption, 1, 1);
            body.Controls.Add(options, 0, 1);

            var footer = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Dock = DockStyle.Fill, Padding = new Padding(23, 8, 23, 9), Margin = Padding.Empty };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 101));
            status.Margin = new Padding(0, 0, 12, 0);
            saveButton.Margin = Padding.Empty;
            saveButton.Click += delegate { SaveChanges(); };
            AcceptButton = saveButton;
            footer.Controls.Add(status, 0, 0);
            footer.Controls.Add(saveButton, 1, 0);
            layout.Controls.Add(footer, 0, 2);

            ApplyLanguage();
            SetStatus(Strings.ShortcutHint.In(language), false);
        }

        private Control BuildDestinations(Settings settings)
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 4, RowCount = Settings.SlotCount + 1,
                Margin = Padding.Empty, Padding = new Padding(0, 0, 0, 2)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 83));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 91));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            grid.Controls.Add(destinationHeading, 0, 0);
            shortcutHeading.Margin = new Padding(9, 3, 0, 0);
            grid.Controls.Add(shortcutHeading, 2, 0);
            operationHeading.Margin = new Padding(9, 3, 0, 0);
            grid.Controls.Add(operationHeading, 3, 0);
            for (int i = 0; i < Settings.SlotCount; i++)
            {
                int index = i;
                int row = i + 1;
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / Settings.SlotCount));
                var path = new TextBox
                {
                    Text = settings.Destinations[i].Path,
                    Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 0, 7, 0)
                };
                paths[i] = path;
                var browse = MakeButton(false);
                browse.Margin = new Padding(0, 3, 0, 3);
                browse.Click += delegate { Browse(index); };
                browseButtons[i] = browse;
                shortcuts[i] = settings.Destinations[i].Shortcut;
                Button shortcut = MakeButton(false);
                shortcut.Margin = new Padding(9, 3, 0, 3);
                shortcut.Click += delegate { ChangeShortcut(index); };
                shortcutButtons[i] = shortcut;
                var operation = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(9, 0, 0, 0)
                };
                SetOperationLabels(operation, settings.Destinations[i].MoveFiles ? MoveOperation : CopyOperation);
                operations[i] = operation;
                grid.Controls.Add(path, 0, row);
                grid.Controls.Add(browse, 1, row);
                grid.Controls.Add(shortcut, 2, row);
                grid.Controls.Add(operation, 3, row);
            }
            return grid;
        }

        private void ChangeLanguage()
        {
            if (languageSelector.SelectedIndex < 0 || languageSelector.SelectedIndex == (int)language) return;
            var selected = (Language)languageSelector.SelectedIndex;
            string error = saveLanguage(selected);
            if (error != null)
            {
                languageSelector.SelectedIndex = (int)language;
                SetStatus(error, true);
                return;
            }

            language = selected;
            ApplyLanguage();
            SetStatus(Strings.LanguageSaved.In(language), false);
        }

        private void ApplyLanguage()
        {
            wordmark.AccessibleName = Strings.Logo.In(language);
            intro.Text = Strings.Intro.In(language);
            destinationHeading.Text = Strings.DestinationFolder.In(language);
            shortcutHeading.Text = Strings.Shortcut.In(language);
            operationHeading.Text = Strings.Operation.In(language);
            bulkOperationLabel.Text = Strings.BulkOperation.In(language);
            copy.Text = Strings.Copy.In(language);
            copy.AccessibleName = Strings.CopyAll.In(language);
            move.Text = Strings.Move.In(language);
            move.AccessibleName = Strings.MoveAll.In(language);
            startWithWindows.Text = Strings.StartWithWindows.In(language);
            languageLabel.Text = Strings.LanguageLabel.In(language);
            languageSelector.AccessibleName = languageLabel.Text;
            saveButton.Text = Strings.Save.In(language);

            for (int i = 0; i < Settings.SlotCount; i++)
            {
                paths[i].AccessibleName = Strings.DestinationField.In(language, i + 1);
                browseButtons[i].Text = Strings.Browse.In(language);
                browseButtons[i].AccessibleName = Strings.BrowseDestination.In(language, i + 1);
                UpdateShortcutButton(i);
                operations[i].AccessibleName = Strings.DestinationOperation.In(language, i + 1);
                SetOperationLabels(operations[i], operations[i].SelectedIndex);
            }
        }

        private void UpdateShortcutButton(int index)
        {
            Button button = shortcutButtons[index];
            button.Text = shortcuts[index].DisplayName(language);
            button.AccessibleName = Strings.ShortcutButton.In(language, index + 1, button.Text);
        }

        private void SetOperationLabels(ComboBox selector, int selectedIndex)
        {
            selector.Items.Clear();
            selector.Items.AddRange(new[] { Strings.Copy.In(language), Strings.Move.In(language) });
            selector.SelectedIndex = selectedIndex;
        }

        private void SetAllOperations(int selectedIndex)
        {
            foreach (ComboBox selector in operations)
                selector.SelectedIndex = selectedIndex;
        }

        private static Label Heading()
        {
            return new Label
            {
                AutoSize = true, Margin = new Padding(0, 3, 0, 0), ForeColor = Ink,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
        }

        private static Button MakeButton(bool primary)
        {
            var button = new Button
            {
                Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false,
                BackColor = primary ? Accent : Color.White, ForeColor = primary ? Color.White : Ink,
                UseMnemonic = false, AutoEllipsis = true
            };
            button.FlatAppearance.BorderColor = primary ? Accent : Line;
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(0x43, 0x38, 0xCA) : Color.FromArgb(230, 239, 253);
            return button;
        }

        private void Browse(int index)
        {
            using (var dialog = new FolderBrowserDialog { Description = Strings.ChooseFolder.In(language), ShowNewFolderButton = true })
            {
                string path = Settings.ExpandPath(paths[index].Text);
                if (Directory.Exists(path)) dialog.SelectedPath = path;
                if (dialog.ShowDialog(this) == DialogResult.OK) paths[index].Text = dialog.SelectedPath;
            }
        }

        private void ChangeShortcut(int index)
        {
            using (var dialog = new ShortcutDialog(shortcuts[index], language))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                shortcuts[index] = dialog.Shortcut;
                UpdateShortcutButton(index);
            }
        }

        private void SaveChanges()
        {
            var updated = new Settings { Language = language };
            var used = new HashSet<int>();
            for (int i = 0; i < Settings.SlotCount; i++)
            {
                string path = paths[i].Text.Trim();
                if (path.Length > 0 && !Settings.IsAbsoluteFolderPath(Settings.ExpandPath(path)))
                {
                    SetStatus(Strings.FullPathRequired.In(language, i + 1), true);
                    paths[i].Focus();
                    return;
                }
                if (!used.Add(shortcuts[i].Code))
                {
                    SetStatus(Strings.DuplicateShortcut.In(language, shortcuts[i].DisplayName(language)), true);
                    shortcutButtons[i].Focus();
                    return;
                }
                updated.Destinations[i] = new Destination
                {
                    Path = path, Shortcut = shortcuts[i], MoveFiles = operations[i].SelectedIndex == MoveOperation
                };
            }
            string error = save(updated, startWithWindows.Checked);
            SetStatus(error ?? Strings.Saved.In(language), error != null);
        }

        internal void SetStatus(string message, bool error)
        {
            status.Text = message;
            status.ForeColor = error ? Color.FromArgb(160, 36, 39) : Muted;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !ExitRequested)
            {
                e.Cancel = true;
                Hide();
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && logo != null) logo.Dispose();
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == Native.WmHotkey && HotkeyPressed != null)
                HotkeyPressed(message.WParam.ToInt32(), message.LParam.ToInt32());
            if (message.Msg == Program.OpenMessage && OpenRequested != null) OpenRequested();
            base.WndProc(ref message);
        }
    }

    internal sealed class ShortcutDialog : Form
    {
        private readonly Label prompt = new Label { Dock = DockStyle.Top, Height = 68, UseMnemonic = false };
        private readonly Language language;
        internal Shortcut Shortcut { get; private set; }

        internal ShortcutDialog(Shortcut current, Language language)
        {
            this.language = language;
            Text = Strings.ChangeShortcut.In(language);
            Font = SystemFonts.MessageBoxFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(405, 118);
            Padding = new Padding(15, 13, 15, 10);
            prompt.Text = Strings.ShortcutPrompt.In(language, current.DisplayName(language));
            var cancel = new Button { Text = Strings.Cancel.In(language), DialogResult = DialogResult.Cancel, Dock = DockStyle.Right, Width = 84 };
            var buttons = new Panel { Dock = DockStyle.Bottom, Height = 30 };
            buttons.Controls.Add(cancel);
            Controls.Add(prompt);
            Controls.Add(buttons);
            CancelButton = cancel;
        }

        protected override bool ProcessCmdKey(ref Message message, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            uint modifiers = 0;
            if ((keyData & Keys.Control) != 0) modifiers |= Shortcut.Control;
            if ((keyData & Keys.Alt) != 0) modifiers |= Shortcut.Alt;
            if ((keyData & Keys.Shift) != 0) modifiers |= Shortcut.Shift;
            if (Native.GetKeyState((int)Keys.LWin) < 0 || Native.GetKeyState((int)Keys.RWin) < 0) modifiers |= Shortcut.Windows;
            if ((key == Keys.Escape || key == Keys.Tab || key == Keys.Enter) && modifiers == 0)
                return base.ProcessCmdKey(ref message, keyData);
            if (key == Keys.ShiftKey || key == Keys.ControlKey || key == Keys.Menu || key == Keys.LWin || key == Keys.RWin)
                return true;

            var candidate = new Shortcut(key, modifiers);
            if (!candidate.IsValid)
            {
                prompt.Text = Strings.InvalidShortcut.In(language);
                return true;
            }
            Shortcut = candidate;
            DialogResult = DialogResult.OK;
            Close();
            return true;
        }
    }
}
