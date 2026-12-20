using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

namespace ImgCon
{
    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("dwmapi.dll")]
        internal static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        internal static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        [STAThread]
        static void Main(string[] args)
        {
            SetProcessDPIAware();
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            System.Windows.Forms.Application.Run(new MainForm(args));
        }
    }

    internal class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    internal class DoubleBufferedTableLayoutPanel : TableLayoutPanel
    {
        public DoubleBufferedTableLayoutPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    internal class ThemedButton : Button
    {
        public bool DarkModeEnabled;

        public ThemedButton()
        {
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            if (DarkModeEnabled && !Enabled)
            {
                pevent.Graphics.Clear(System.Drawing.Color.FromArgb(40, 40, 45));
                using (var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(66, 66, 74)))
                {
                    pevent.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
                TextRenderer.DrawText(
                    pevent.Graphics,
                    Text,
                    Font,
                    ClientRectangle,
                    System.Drawing.Color.FromArgb(132, 132, 144),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                );
                return;
            }
            base.OnPaint(pevent);
        }
    }

    // Native WinForms ComboBox subclass that renders truly dark box, border, arrow, and popup items in Dark Mode.
    internal class ThemedComboBox : ComboBox
    {
        private const int WM_PAINT = 0x000F;
        private bool darkMode;

        public bool DarkModeEnabled
        {
            get { return darkMode; }
            set
            {
                darkMode = value;
                if (darkMode)
                {
                    DrawMode = DrawMode.OwnerDrawFixed;
                    FlatStyle = FlatStyle.Flat;
                    BackColor = System.Drawing.Color.FromArgb(37, 37, 40);
                    ForeColor = System.Drawing.Color.FromArgb(232, 232, 236);
                }
                else
                {
                    DrawMode = DrawMode.Normal;
                    FlatStyle = FlatStyle.Standard;
                    BackColor = System.Drawing.Color.White;
                    ForeColor = System.Drawing.SystemColors.WindowText;
                }
                ApplyPopupTheme();
                Invalidate();
            }
        }

        public ThemedComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            ItemHeight = 20;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyPopupTheme();
        }

        private void ApplyPopupTheme()
        {
            if (!IsHandleCreated) return;
            try
            {
                Program.SetWindowTheme(Handle, darkMode ? "DarkMode_CFD" : "Explorer", null);
            }
            catch { }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (!darkMode)
            {
                base.OnDrawItem(e);
                return;
            }

            if (e.Index < 0)
                return;

            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool editBox = (e.State & DrawItemState.ComboBoxEdit) != 0;

            System.Drawing.Color bg = editBox
                ? System.Drawing.Color.FromArgb(37, 37, 40)
                : (selected
                    ? System.Drawing.Color.FromArgb(56, 86, 122)
                    : System.Drawing.Color.FromArgb(37, 37, 40));
            System.Drawing.Color fg = Enabled
                ? System.Drawing.Color.FromArgb(232, 232, 236)
                : System.Drawing.Color.FromArgb(132, 132, 144);

            using (var brush = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }

            string text = Items[e.Index].ToString();
            var textRect = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 6), e.Bounds.Height);
            TextRenderer.DrawText(
                e.Graphics,
                text,
                Font,
                textRect,
                fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis
            );
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (darkMode && m.Msg == WM_PAINT)
            {
                using (var g = Graphics.FromHwnd(Handle))
                {
                    var borderCol = Focused
                        ? System.Drawing.Color.FromArgb(96, 165, 250)
                        : System.Drawing.Color.FromArgb(80, 80, 90);
                    var bgCol = System.Drawing.Color.FromArgb(37, 37, 40);
                    var btnCol = System.Drawing.Color.FromArgb(48, 48, 54);
                    var arrowCol = Enabled
                        ? System.Drawing.Color.FromArgb(215, 215, 222)
                        : System.Drawing.Color.FromArgb(120, 120, 132);

                    int btnWidth = SystemInformation.VerticalScrollBarWidth;
                    var btnRect = new Rectangle(Width - btnWidth - 1, 1, btnWidth, Height - 2);

                    // Paint dropdown button area dark
                    using (var btnBrush = new SolidBrush(btnCol))
                    {
                        g.FillRectangle(btnBrush, btnRect);
                    }

                    // Cover any light inner border edges
                    using (var innerPen = new System.Drawing.Pen(bgCol))
                    {
                        g.DrawRectangle(innerPen, 1, 1, Width - btnWidth - 3, Height - 3);
                    }

                    // Outer dark border
                    using (var borderPen = new System.Drawing.Pen(borderCol))
                    {
                        g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
                    }

                    // Crisp downward chevron arrow
                    int cx = btnRect.Left + (btnRect.Width / 2);
                    int cy = btnRect.Top + (btnRect.Height / 2);
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (var arrowPen = new System.Drawing.Pen(arrowCol, 1.5f))
                    {
                        g.DrawLine(arrowPen, cx - 4, cy - 2, cx, cy + 2);
                        g.DrawLine(arrowPen, cx, cy + 2, cx + 4, cy - 2);
                    }
                }
            }
        }
    }

    public class Strings
    {
        public string Code;
        public string DisplayName;
        public string TabConvert;
        public string TabSettings;
        public string DropHint;
        public string NoImage;
        public string Prev;
        public string Next;
        public string Clear;
        public string FormatLabel;
        public string SelectImages;
        public string ConvertDelete;
        public string ConvertDeleteCount;
        public string ConvertKeep;
        public string ConvertKeepCount;
        public string OpenFolder;
        public string ReadyHintDelete;
        public string ReadyHintKeep;
        public string QueueCleared;
        public string QueuedStatus;
        public string ModeFit;
        public string ModeCrop;
        public string DestSame;
        public string DestCustomMissing;
        public string FolderPickerDesc;
        public string ConfirmTitle;
        public string ConfirmSingleDelete;
        public string ConfirmMultiDelete;
        public string ConfirmSingleKeep;
        public string ConfirmMultiKeep;
        public string ConfirmOriginalLabel;
        public string ConfirmOutputLabel;
        public string ConfirmMore;
        public string ConfirmRecycleNote;
        public string ConfirmKeepNote;
        public string ConvertedSummaryDelete;
        public string ConvertedSummaryKeep;
        public string ConvertedItemDelete;
        public string ConvertedItemKeep;
        public string ErrorPrefix;
        public string OriginalKept;
        public string SkippedNotFile;
        public string LoadError;
        public string PreviewError;
        public string SelectDialogTitle;
        public string FilterImages;
        public string FilterAll;
        public string ThemeLabel;
        public string ThemeLight;
        public string ThemeDark;
        public string LanguageLabel;
        public string ImageFitLabel;
        public string FitOption;
        public string CropOption;
        public string SaveLocationLabel;
        public string SaveSameFolder;
        public string SaveCustomFolder;
        public string Browse;
        public string NoFolderChosen;
        public string OriginalFileLabel;
        public string DeleteOriginalCheck;
        public string SavedNote;
        public string UninstallHeading;
        public string UninstallDesc;
        public string UninstallButton;
        public string UninstallConfirmTitle;
        public string UninstallConfirmBody;
        public string UninstallErrorTitle;
    }

    public static class Localization
    {
        private static readonly Strings[] All = new Strings[]
        {
            new Strings
            {
                Code = "en",
                DisplayName = "English",
                TabConvert = "Convert",
                TabSettings = "Settings",
                DropHint = "Drop image(s) here\r\nor click to browse\r\n(PNG, JPG, WebP, HEIC, GIF, BMP, TIFF, ICO)",
                NoImage = "No image selected.",
                Prev = "< Prev",
                Next = "Next >",
                Clear = "Clear",
                FormatLabel = "Output format:",
                SelectImages = "Select Images...",
                ConvertDelete = "Convert && Delete",
                ConvertDeleteCount = "Convert && Delete ({0})",
                ConvertKeep = "Convert",
                ConvertKeepCount = "Convert ({0})",
                OpenFolder = "Open Folder",
                ReadyHintDelete = "Select or drop image(s) to preview. Originals move to Recycle Bin after conversion.",
                ReadyHintKeep = "Select or drop image(s) to preview. Originals will be kept after conversion.",
                QueueCleared = "Queue cleared.",
                QueuedStatus = "{0} image(s) ready. Review preview, then click Convert.",
                ModeFit = "fit",
                ModeCrop = "crop",
                DestSame = "same folder",
                DestCustomMissing = "pick folder",
                FolderPickerDesc = "Choose output folder for converted file(s)",
                ConfirmTitle = "Confirm Conversion",
                ConfirmSingleDelete = "Convert this image to {0} and delete the original?",
                ConfirmMultiDelete = "Convert {0} images to {1} and delete the originals?",
                ConfirmSingleKeep = "Convert this image to {0}?",
                ConfirmMultiKeep = "Convert {0} images to {1}?",
                ConfirmOriginalLabel = "Original: ",
                ConfirmOutputLabel = "Output:   ",
                ConfirmMore = "...and {0} more",
                ConfirmRecycleNote = "Originals will be moved to the Recycle Bin only after conversion succeeds.",
                ConfirmKeepNote = "Original files will be kept.",
                ConvertedSummaryDelete = "Converted {0} image(s) to {1} and moved original(s) to Recycle Bin.",
                ConvertedSummaryKeep = "Converted {0} image(s) to {1} (original(s) kept).",
                ConvertedItemDelete = "OK: {0} (original moved to Recycle Bin)",
                ConvertedItemKeep = "OK: {0}",
                ErrorPrefix = "Error ({0}): {1} [{2}]",
                OriginalKept = "original kept",
                SkippedNotFile = "Skipped (not a file): ",
                LoadError = "Could not load {0}: {1}",
                PreviewError = "Preview error: ",
                SelectDialogTitle = "Select Image(s)",
                FilterImages = "Image Files",
                FilterAll = "All Files",
                ThemeLabel = "Theme",
                ThemeLight = "Light",
                ThemeDark = "Dark",
                LanguageLabel = "Language",
                ImageFitLabel = "ICO image fit",
                FitOption = "Fit inside square",
                CropOption = "Crop to square",
                SaveLocationLabel = "Save location",
                SaveSameFolder = "Same folder as original",
                SaveCustomFolder = "Selected folder",
                Browse = "Browse...",
                NoFolderChosen = "(no folder selected)",
                OriginalFileLabel = "Original file",
                DeleteOriginalCheck = "Delete original after converting (Recycle Bin)",
                SavedNote = "Settings save automatically.",
                UninstallHeading = "Uninstall",
                UninstallDesc = "Removes ImgCon and its saved settings from this laptop.",
                UninstallButton = "Uninstall ImgCon",
                UninstallConfirmTitle = "Uninstall ImgCon",
                UninstallConfirmBody = "Uninstall ImgCon?\r\n\r\nThis will close the app, delete saved settings, and remove:\r\n{0}",
                UninstallErrorTitle = "Uninstall Error"
            },
            new Strings
            {
                Code = "es",
                DisplayName = "Espa\u00F1ol",
                TabConvert = "Convertir",
                TabSettings = "Ajustes",
                DropHint = "Arrastra imagen(es) aqu\u00ED\r\no haz clic para buscar\r\n(PNG, JPG, WebP, HEIC, GIF, BMP, TIFF, ICO)",
                NoImage = "Ninguna imagen seleccionada.",
                Prev = "< Ant.",
                Next = "Sig. >",
                Clear = "Limpiar",
                FormatLabel = "Formato:",
                SelectImages = "Elegir im\u00E1genes...",
                ConvertDelete = "Convertir y borrar",
                ConvertDeleteCount = "Convertir y borrar ({0})",
                ConvertKeep = "Convertir",
                ConvertKeepCount = "Convertir ({0})",
                OpenFolder = "Abrir carpeta",
                ReadyHintDelete = "Selecciona o arrastra im\u00E1genes para previsualizar. Los originales van a la Papelera tras convertir.",
                ReadyHintKeep = "Selecciona o arrastra im\u00E1genes para previsualizar. Los originales se conservar\u00E1n.",
                QueueCleared = "Lista borrada.",
                QueuedStatus = "{0} imagen(es) lista(s). Revisa la vista previa y pulsa Convertir.",
                ModeFit = "ajustar",
                ModeCrop = "recortar",
                DestSame = "misma carpeta",
                DestCustomMissing = "elegir carpeta",
                FolderPickerDesc = "Elige la carpeta de salida",
                ConfirmTitle = "Confirmar conversi\u00F3n",
                ConfirmSingleDelete = "\u00BFConvertir esta imagen a {0} y borrar el original?",
                ConfirmMultiDelete = "\u00BFConvertir {0} im\u00E1genes a {1} y borrar los originales?",
                ConfirmSingleKeep = "\u00BFConvertir esta imagen a {0}?",
                ConfirmMultiKeep = "\u00BFConvertir {0} im\u00E1genes a {1}?",
                ConfirmOriginalLabel = "Original: ",
                ConfirmOutputLabel = "Salida:   ",
                ConfirmMore = "...y {0} m\u00E1s",
                ConfirmRecycleNote = "Los originales se mover\u00E1n a la Papelera solo tras convertir correctamente.",
                ConfirmKeepNote = "Se conservar\u00E1n los archivos originales.",
                ConvertedSummaryDelete = "Se convirtieron {0} imagen(es) a {1} y se movieron a la Papelera.",
                ConvertedSummaryKeep = "Se convirtieron {0} imagen(es) a {1} (originales conservados).",
                ConvertedItemDelete = "OK: {0} (original movido a la Papelera)",
                ConvertedItemKeep = "OK: {0}",
                ErrorPrefix = "Error ({0}): {1} [{2}]",
                OriginalKept = "original conservado",
                SkippedNotFile = "Omitido (no es archivo): ",
                LoadError = "No se pudo cargar {0}: {1}",
                PreviewError = "Error de vista previa: ",
                SelectDialogTitle = "Seleccionar imagen(es)",
                FilterImages = "Archivos de imagen",
                FilterAll = "Todos los archivos",
                ThemeLabel = "Tema",
                ThemeLight = "Claro",
                ThemeDark = "Oscuro",
                LanguageLabel = "Idioma",
                ImageFitLabel = "Ajuste ICO",
                FitOption = "Ajustar al cuadrado",
                CropOption = "Recortar a cuadrado",
                SaveLocationLabel = "Ubicaci\u00F3n",
                SaveSameFolder = "Misma carpeta del original",
                SaveCustomFolder = "Carpeta seleccionada",
                Browse = "Buscar...",
                NoFolderChosen = "(ninguna carpeta)",
                OriginalFileLabel = "Original",
                DeleteOriginalCheck = "Borrar original tras convertir (Papelera)",
                SavedNote = "Los ajustes se guardan autom\u00E1ticamente.",
                UninstallHeading = "Desinstalar",
                UninstallDesc = "Elimina ImgCon y sus ajustes guardados de este equipo.",
                UninstallButton = "Desinstalar ImgCon",
                UninstallConfirmTitle = "Desinstalar ImgCon",
                UninstallConfirmBody = "\u00BFDesinstalar ImgCon?\r\n\r\nSe cerrar\u00E1 la app, se borrar\u00E1n los ajustes guardados y se eliminar\u00E1:\r\n{0}",
                UninstallErrorTitle = "Error al desinstalar"
            },
            new Strings
            {
                Code = "fr",
                DisplayName = "Fran\u00E7ais",
                TabConvert = "Convertir",
                TabSettings = "Param\u00E8tres",
                DropHint = "D\u00E9posez des image(s) ici\r\nou cliquez pour parcourir\r\n(PNG, JPG, WebP, HEIC, GIF, BMP, TIFF, ICO)",
                NoImage = "Aucune image s\u00E9lectionn\u00E9e.",
                Prev = "< Pr\u00E9c.",
                Next = "Suiv. >",
                Clear = "Effacer",
                FormatLabel = "Format :",
                SelectImages = "Choisir des images...",
                ConvertDelete = "Convertir && supprimer",
                ConvertDeleteCount = "Convertir && supprimer ({0})",
                ConvertKeep = "Convertir",
                ConvertKeepCount = "Convertir ({0})",
                OpenFolder = "Ouvrir dossier",
                ReadyHintDelete = "S\u00E9lectionnez ou d\u00E9posez des images. Les originaux vont dans la Corbeille apr\u00E8s conversion.",
                ReadyHintKeep = "S\u00E9lectionnez ou d\u00E9posez des images. Les originaux seront conserv\u00E9s.",
                QueueCleared = "Liste effac\u00E9e.",
                QueuedStatus = "{0} image(s) pr\u00EAte(s). V\u00E9rifiez l'aper\u00E7u puis convertissez.",
                ModeFit = "ajuster",
                ModeCrop = "recadrer",
                DestSame = "m\u00EAme dossier",
                DestCustomMissing = "choisir dossier",
                FolderPickerDesc = "Choisir le dossier de sortie",
                ConfirmTitle = "Confirmer la conversion",
                ConfirmSingleDelete = "Convertir cette image en {0} et supprimer l'original ?",
                ConfirmMultiDelete = "Convertir {0} images en {1} et supprimer les originaux ?",
                ConfirmSingleKeep = "Convertir cette image en {0} ?",
                ConfirmMultiKeep = "Convertir {0} images en {1} ?",
                ConfirmOriginalLabel = "Original : ",
                ConfirmOutputLabel = "Sortie :   ",
                ConfirmMore = "...et {0} de plus",
                ConfirmRecycleNote = "Les originaux seront envoy\u00E9s \u00E0 la Corbeille uniquement apr\u00E8s r\u00E9ussite.",
                ConfirmKeepNote = "Les fichiers originaux seront conserv\u00E9s.",
                ConvertedSummaryDelete = "{0} image(s) convertie(s) en {1} (originaux dans la Corbeille).",
                ConvertedSummaryKeep = "{0} image(s) convertie(s) en {1} (originaux conserv\u00E9s).",
                ConvertedItemDelete = "OK : {0} (original dans la Corbeille)",
                ConvertedItemKeep = "OK : {0}",
                ErrorPrefix = "Erreur ({0}) : {1} [{2}]",
                OriginalKept = "original conserv\u00E9",
                SkippedNotFile = "Ignor\u00E9 (pas un fichier) : ",
                LoadError = "Impossible de charger {0} : {1}",
                PreviewError = "Erreur d'aper\u00E7u : ",
                SelectDialogTitle = "S\u00E9lectionner des images",
                FilterImages = "Fichiers image",
                FilterAll = "Tous les fichiers",
                ThemeLabel = "Th\u00E8me",
                ThemeLight = "Clair",
                ThemeDark = "Sombre",
                LanguageLabel = "Langue",
                ImageFitLabel = "Ajustement ICO",
                FitOption = "Ajuster au carr\u00E9",
                CropOption = "Recadrer en carr\u00E9",
                SaveLocationLabel = "Destination",
                SaveSameFolder = "M\u00EAme dossier que l'original",
                SaveCustomFolder = "Dossier s\u00E9lectionn\u00E9",
                Browse = "Parcourir...",
                NoFolderChosen = "(aucun dossier)",
                OriginalFileLabel = "Original",
                DeleteOriginalCheck = "Supprimer l'original apr\u00E8s conversion (Corbeille)",
                SavedNote = "Les param\u00E8tres sont enregistr\u00E9s automatiquement.",
                UninstallHeading = "D\u00E9sinstaller",
                UninstallDesc = "Supprime ImgCon et ses param\u00E8tres enregistr\u00E9s de cet ordinateur.",
                UninstallButton = "D\u00E9sinstaller ImgCon",
                UninstallConfirmTitle = "D\u00E9sinstaller ImgCon",
                UninstallConfirmBody = "D\u00E9sinstaller ImgCon ?\r\n\r\nL'application se fermera, les param\u00E8tres seront supprim\u00E9s ainsi que :\r\n{0}",
                UninstallErrorTitle = "Erreur de d\u00E9sinstallation"
            },
            new Strings
            {
                Code = "de",
                DisplayName = "Deutsch",
                TabConvert = "Konvertieren",
                TabSettings = "Einstellungen",
                DropHint = "Bild(er) hier ablegen\r\noder klicken zum Ausw\u00E4hlen\r\n(PNG, JPG, WebP, HEIC, GIF, BMP, TIFF, ICO)",
                NoImage = "Kein Bild ausgew\u00E4hlt.",
                Prev = "< Zur\u00FCck",
                Next = "Weiter >",
                Clear = "Leeren",
                FormatLabel = "Format:",
                SelectImages = "Bilder w\u00E4hlen...",
                ConvertDelete = "Konvertieren && l\u00F6schen",
                ConvertDeleteCount = "Konvertieren && l\u00F6schen ({0})",
                ConvertKeep = "Konvertieren",
                ConvertKeepCount = "Konvertieren ({0})",
                OpenFolder = "Ordner \u00F6ffnen",
                ReadyHintDelete = "Bilder f\u00FCr Vorschau ausw\u00E4hlen oder ablegen. Originale wandern nach Konvertierung in den Papierkorb.",
                ReadyHintKeep = "Bilder f\u00FCr Vorschau ausw\u00E4hlen oder ablegen. Originale bleiben erhalten.",
                QueueCleared = "Liste geleert.",
                QueuedStatus = "{0} Bild(er) bereit. Vorschau pr\u00FCfen und konvertieren.",
                ModeFit = "einpassen",
                ModeCrop = "zuschneiden",
                DestSame = "gleicher Ordner",
                DestCustomMissing = "Ordner w\u00E4hlen",
                FolderPickerDesc = "Ausgabeordner w\u00E4hlen",
                ConfirmTitle = "Konvertierung best\u00E4tigen",
                ConfirmSingleDelete = "Dieses Bild in {0} konvertieren und das Original l\u00F6schen?",
                ConfirmMultiDelete = "{0} Bilder in {1} konvertieren und die Originale l\u00F6schen?",
                ConfirmSingleKeep = "Dieses Bild in {0} konvertieren?",
                ConfirmMultiKeep = "{0} Bilder in {1} konvertieren?",
                ConfirmOriginalLabel = "Original: ",
                ConfirmOutputLabel = "Ausgabe:  ",
                ConfirmMore = "...und {0} weitere",
                ConfirmRecycleNote = "Originale werden erst nach erfolgreicher Konvertierung in den Papierkorb verschoben.",
                ConfirmKeepNote = "Originaldateien bleiben erhalten.",
                ConvertedSummaryDelete = "{0} Bild(er) in {1} konvertiert (Originale im Papierkorb).",
                ConvertedSummaryKeep = "{0} Bild(er) in {1} konvertiert (Originale behalten).",
                ConvertedItemDelete = "OK: {0} (Original im Papierkorb)",
                ConvertedItemKeep = "OK: {0}",
                ErrorPrefix = "Fehler ({0}): {1} [{2}]",
                OriginalKept = "Original behalten",
                SkippedNotFile = "\u00DCbersprungen (keine Datei): ",
                LoadError = "{0} konnte nicht geladen werden: {1}",
                PreviewError = "Vorschaufehler: ",
                SelectDialogTitle = "Bild(er) ausw\u00E4hlen",
                FilterImages = "Bilddateien",
                FilterAll = "Alle Dateien",
                ThemeLabel = "Design",
                ThemeLight = "Hell",
                ThemeDark = "Dunkel",
                LanguageLabel = "Sprache",
                ImageFitLabel = "ICO-Anpassung",
                FitOption = "In Quadrat einpassen",
                CropOption = "Quadratisch zuschneiden",
                SaveLocationLabel = "Speicherort",
                SaveSameFolder = "Gleicher Ordner wie Original",
                SaveCustomFolder = "Ausgew\u00E4hlter Ordner",
                Browse = "W\u00E4hlen...",
                NoFolderChosen = "(kein Ordner)",
                OriginalFileLabel = "Originaldatei",
                DeleteOriginalCheck = "Original nach Konvertierung l\u00F6schen (Papierkorb)",
                SavedNote = "Einstellungen werden automatisch gespeichert.",
                UninstallHeading = "Deinstallieren",
                UninstallDesc = "Entfernt ImgCon und die gespeicherten Einstellungen von diesem Laptop.",
                UninstallButton = "ImgCon deinstallieren",
                UninstallConfirmTitle = "ImgCon deinstallieren",
                UninstallConfirmBody = "ImgCon deinstallieren?\r\n\r\nDie App wird geschlossen, gespeicherte Einstellungen werden gel\u00F6scht und folgendes entfernt:\r\n{0}",
                UninstallErrorTitle = "Deinstallationsfehler"
            },
            new Strings
            {
                Code = "pt",
                DisplayName = "Portugu\u00EAs",
                TabConvert = "Converter",
                TabSettings = "Configura\u00E7\u00F5es",
                DropHint = "Solte imagem(ns) aqui\r\nou clique para procurar\r\n(PNG, JPG, WebP, HEIC, GIF, BMP, TIFF, ICO)",
                NoImage = "Nenhuma imagem selecionada.",
                Prev = "< Ant.",
                Next = "Pr\u00F3x. >",
                Clear = "Limpar",
                FormatLabel = "Formato:",
                SelectImages = "Selecionar imagens...",
                ConvertDelete = "Converter && excluir",
                ConvertDeleteCount = "Converter && excluir ({0})",
                ConvertKeep = "Converter",
                ConvertKeepCount = "Converter ({0})",
                OpenFolder = "Abrir pasta",
                ReadyHintDelete = "Selecione ou solte imagens. Os originais v\u00E3o para a Lixeira ap\u00F3s converter.",
                ReadyHintKeep = "Selecione ou solte imagens. Os originais ser\u00E3o mantidos.",
                QueueCleared = "Lista limpa.",
                QueuedStatus = "{0} imagem(ns) pronta(s). Confira a pr\u00E9via e converta.",
                ModeFit = "ajustar",
                ModeCrop = "cortar",
                DestSame = "mesma pasta",
                DestCustomMissing = "escolher pasta",
                FolderPickerDesc = "Escolha a pasta de sa\u00EDda",
                ConfirmTitle = "Confirmar convers\u00E3o",
                ConfirmSingleDelete = "Converter esta imagem para {0} e excluir o original?",
                ConfirmMultiDelete = "Converter {0} imagens para {1} e excluir os originais?",
                ConfirmSingleKeep = "Converter esta imagem para {0}?",
                ConfirmMultiKeep = "Converter {0} imagens para {1}?",
                ConfirmOriginalLabel = "Original: ",
                ConfirmOutputLabel = "Sa\u00EDda:    ",
                ConfirmMore = "...e mais {0}",
                ConfirmRecycleNote = "Os originais ser\u00E3o movidos para a Lixeira somente ap\u00F3s o sucesso.",
                ConfirmKeepNote = "Os arquivos originais ser\u00E3o mantidos.",
                ConvertedSummaryDelete = "{0} imagem(ns) convertida(s) para {1} (originais na Lixeira).",
                ConvertedSummaryKeep = "{0} imagem(ns) convertida(s) para {1} (originais mantidos).",
                ConvertedItemDelete = "OK: {0} (original na Lixeira)",
                ConvertedItemKeep = "OK: {0}",
                ErrorPrefix = "Erro ({0}): {1} [{2}]",
                OriginalKept = "original mantido",
                SkippedNotFile = "Ignorado (n\u00E3o \u00E9 arquivo): ",
                LoadError = "N\u00E3o foi poss\u00EDvel carregar {0}: {1}",
                PreviewError = "Erro na pr\u00E9via: ",
                SelectDialogTitle = "Selecionar imagem(ns)",
                FilterImages = "Arquivos de imagem",
                FilterAll = "Todos os arquivos",
                ThemeLabel = "Tema",
                ThemeLight = "Claro",
                ThemeDark = "Escuro",
                LanguageLabel = "Idioma",
                ImageFitLabel = "Ajuste ICO",
                FitOption = "Ajustar ao quadrado",
                CropOption = "Cortar em quadrado",
                SaveLocationLabel = "Local de sa\u00EDda",
                SaveSameFolder = "Mesma pasta do original",
                SaveCustomFolder = "Pasta selecionada",
                Browse = "Procurar...",
                NoFolderChosen = "(nenhuma pasta)",
                OriginalFileLabel = "Original",
                DeleteOriginalCheck = "Excluir original ap\u00F3s converter (Lixeira)",
                SavedNote = "As configura\u00E7\u00F5es s\u00E3o salvas automaticamente.",
                UninstallHeading = "Desinstalar",
                UninstallDesc = "Remove o ImgCon e as configura\u00E7\u00F5es salvas deste notebook.",
                UninstallButton = "Desinstalar ImgCon",
                UninstallConfirmTitle = "Desinstalar ImgCon",
                UninstallConfirmBody = "Desinstalar ImgCon?\r\n\r\nO app ser\u00E1 fechado, as configura\u00E7\u00F5es salvas ser\u00E3o removidas e ser\u00E1 exclu\u00EDdo:\r\n{0}",
                UninstallErrorTitle = "Erro ao desinstalar"
            },
            new Strings
            {
                Code = "it",
                DisplayName = "Italiano",
                TabConvert = "Converti",
                TabSettings = "Impostazioni",
                DropHint = "Trascina immagini qui\r\no clicca per sfogliare\r\n(PNG, JPG, WebP, HEIC, GIF, BMP, TIFF, ICO)",
                NoImage = "Nessuna immagine selezionata.",
                Prev = "< Prec.",
                Next = "Succ. >",
                Clear = "Pulisci",
                FormatLabel = "Formato:",
                SelectImages = "Scegli immagini...",
                ConvertDelete = "Converti && elimina",
                ConvertDeleteCount = "Converti && elimina ({0})",
                ConvertKeep = "Converti",
                ConvertKeepCount = "Converti ({0})",
                OpenFolder = "Apri cartella",
                ReadyHintDelete = "Seleziona o trascina immagini. Gli originali vanno nel Cestino dopo la conversione.",
                ReadyHintKeep = "Seleziona o trascina immagini. Gli originali verranno mantenuti.",
                QueueCleared = "Coda svuotata.",
                QueuedStatus = "{0} immagine/i pronta/e. Controlla l'anteprima e converti.",
                ModeFit = "adatta",
                ModeCrop = "ritaglia",
                DestSame = "stessa cartella",
                DestCustomMissing = "scegli cartella",
                FolderPickerDesc = "Scegli la cartella di uscita",
                ConfirmTitle = "Conferma conversione",
                ConfirmSingleDelete = "Convertire questa immagine in {0} ed eliminare l'originale?",
                ConfirmMultiDelete = "Convertire {0} immagini in {1} ed eliminare gli originali?",
                ConfirmSingleKeep = "Convertire questa immagine in {0}?",
                ConfirmMultiKeep = "Convertire {0} immagini in {1}?",
                ConfirmOriginalLabel = "Originale: ",
                ConfirmOutputLabel = "Output:    ",
                ConfirmMore = "...e altre {0}",
                ConfirmRecycleNote = "Gli originali verranno spostati nel Cestino solo dopo il successo.",
                ConfirmKeepNote = "I file originali verranno mantenuti.",
                ConvertedSummaryDelete = "{0} immagine/i convertita/e in {1} (originali nel Cestino).",
                ConvertedSummaryKeep = "{0} immagine/i convertita/e in {1} (originali mantenuti).",
                ConvertedItemDelete = "OK: {0} (originale nel Cestino)",
                ConvertedItemKeep = "OK: {0}",
                ErrorPrefix = "Errore ({0}): {1} [{2}]",
                OriginalKept = "originale mantenuto",
                SkippedNotFile = "Ignorato (non \u00E8 un file): ",
                LoadError = "Impossibile caricare {0}: {1}",
                PreviewError = "Errore anteprima: ",
                SelectDialogTitle = "Seleziona immagini",
                FilterImages = "File immagine",
                FilterAll = "Tutti i file",
                ThemeLabel = "Tema",
                ThemeLight = "Chiaro",
                ThemeDark = "Scuro",
                LanguageLabel = "Lingua",
                ImageFitLabel = "Adattamento ICO",
                FitOption = "Adatta al quadrato",
                CropOption = "Ritaglia in quadrato",
                SaveLocationLabel = "Cartella uscita",
                SaveSameFolder = "Stessa cartella originale",
                SaveCustomFolder = "Cartella selezionata",
                Browse = "Sfoglia...",
                NoFolderChosen = "(nessuna cartella)",
                OriginalFileLabel = "Originale",
                DeleteOriginalCheck = "Elimina originale dopo conversione (Cestino)",
                SavedNote = "Le impostazioni vengono salvate automaticamente.",
                UninstallHeading = "Disinstalla",
                UninstallDesc = "Rimuove ImgCon e le impostazioni salvate da questo laptop.",
                UninstallButton = "Disinstalla ImgCon",
                UninstallConfirmTitle = "Disinstalla ImgCon",
                UninstallConfirmBody = "Disinstallare ImgCon?\r\n\r\nL'app verr\u00E0 chiusa, le impostazioni salvate rimosse e verr\u00E0 eliminato:\r\n{0}",
                UninstallErrorTitle = "Errore disinstallazione"
            },
            new Strings
            {
                Code = "zh",
                DisplayName = "\u4E2D\u6587 (\u7B80\u4F53)",
                TabConvert = "\u8F6C\u6362",
                TabSettings = "\u8BBE\u7F6E",
                DropHint = "\u5C06\u56FE\u7247\u62D6\u5230\u6B64\u5904\r\n\u6216\u70B9\u51FB\u6D4F\u89C8\r\n(PNG, JPG, WebP, HEIC, GIF, BMP, TIFF, ICO)",
                NoImage = "\u672A\u9009\u62E9\u56FE\u7247\u3002",
                Prev = "< \u4E0A\u4E00\u5F20",
                Next = "\u4E0B\u4E00\u5F20 >",
                Clear = "\u6E05\u7A7A",
                FormatLabel = "\u8F93\u51FA\u683C\u5F0F:",
                SelectImages = "\u9009\u62E9\u56FE\u7247...",
                ConvertDelete = "\u8F6C\u6362\u5E76\u5220\u9664",
                ConvertDeleteCount = "\u8F6C\u6362\u5E76\u5220\u9664 ({0})",
                ConvertKeep = "\u8F6C\u6362",
                ConvertKeepCount = "\u8F6C\u6362 ({0})",
                OpenFolder = "\u6253\u5F00\u6587\u4EF6\u5939",
                ReadyHintDelete = "\u9009\u62E9\u6216\u62D6\u5165\u56FE\u7247\u9884\u89C8\u3002\u8F6C\u6362\u540E\u539F\u56FE\u5C06\u79FB\u5165\u56DE\u6536\u7AD9\u3002",
                ReadyHintKeep = "\u9009\u62E9\u6216\u62D6\u5165\u56FE\u7247\u9884\u89C8\u3002\u8F6C\u6362\u540E\u4FDD\u7559\u539F\u56FE\u3002",
                QueueCleared = "\u961F\u5217\u5DF2\u6E05\u7A7A\u3002",
                QueuedStatus = "{0} \u5F20\u56FE\u7247\u5DF2\u5C31\u7EEA\u3002\u786E\u8BA4\u9884\u89C8\u540E\u5F00\u59CB\u8F6C\u6362\u3002",
                ModeFit = "\u9002\u5E94",
                ModeCrop = "\u88C1\u526A",
                DestSame = "\u539F\u6587\u4EF6\u5939",
                DestCustomMissing = "\u9009\u62E9\u6587\u4EF6\u5939",
                FolderPickerDesc = "\u9009\u62E9\u8F93\u51FA\u6587\u4EF6\u5939",
                ConfirmTitle = "\u786E\u8BA4\u8F6C\u6362",
                ConfirmSingleDelete = "\u5C06\u6B64\u56FE\u7247\u8F6C\u6362\u4E3A {0} \u5E76\u5220\u9664\u539F\u56FE\uFF1F",
                ConfirmMultiDelete = "\u5C06 {0} \u5F20\u56FE\u7247\u8F6C\u6362\u4E3A {1} \u5E76\u5220\u9664\u539F\u56FE\uFF1F",
                ConfirmSingleKeep = "\u5C06\u6B64\u56FE\u7247\u8F6C\u6362\u4E3A {0}\uFF1F",
                ConfirmMultiKeep = "\u5C06 {0} \u5F20\u56FE\u7247\u8F6C\u6362\u4E3A {1}\uFF1F",
                ConfirmOriginalLabel = "\u539F\u56FE: ",
                ConfirmOutputLabel = "\u8F93\u51FA: ",
                ConfirmMore = "...\u53E6\u6709 {0} \u5F20",
                ConfirmRecycleNote = "\u4EC5\u5728\u8F6C\u6362\u6210\u529F\u540E\u624D\u4F1A\u5C06\u539F\u56FE\u79FB\u5165\u56DE\u6536\u7AD9\u3002",
                ConfirmKeepNote = "\u539F\u56FE\u5C06\u88AB\u4FDD\u7559\u3002",
                ConvertedSummaryDelete = "\u5DF2\u5C06 {0} \u5F20\u56FE\u7247\u8F6C\u6362\u4E3A {1}\uFF0C\u539F\u56FE\u5DF2\u79FB\u5165\u56DE\u6536\u7AD9\u3002",
                ConvertedSummaryKeep = "\u5DF2\u5C06 {0} \u5F20\u56FE\u7247\u8F6C\u6362\u4E3A {1} (\u5DF2\u4FDD\u7559\u539F\u56FE)\u3002",
                ConvertedItemDelete = "\u6210\u529F: {0} (\u539F\u56FE\u5DF2\u79FB\u5165\u56DE\u6536\u7AD9)",
                ConvertedItemKeep = "\u6210\u529F: {0}",
                ErrorPrefix = "\u9519\u8BEF ({0}): {1} [{2}]",
                OriginalKept = "\u5DF2\u4FDD\u7559\u539F\u56FE",
                SkippedNotFile = "\u5DF2\u8DF3\u8FC7 (\u975E\u6587\u4EF6): ",
                LoadError = "\u65E0\u6CD5\u52A0\u8F7D {0}: {1}",
                PreviewError = "\u9884\u89C8\u9519\u8BEF: ",
                SelectDialogTitle = "\u9009\u62E9\u56FE\u7247",
                FilterImages = "\u56FE\u7247\u6587\u4EF6",
                FilterAll = "\u6240\u6709\u6587\u4EF6",
                ThemeLabel = "\u4E3B\u9898",
                ThemeLight = "\u6D45\u8272",
                ThemeDark = "\u6DF1\u8272",
                LanguageLabel = "\u8BED\u8A00",
                ImageFitLabel = "ICO \u9002\u914D",
                FitOption = "\u9002\u5E94\u6B63\u65B9\u5F62",
                CropOption = "\u88C1\u526A\u4E3A\u6B63\u65B9\u5F62",
                SaveLocationLabel = "\u4FDD\u5B58\u4F4D\u7F6E",
                SaveSameFolder = "\u4E0E\u539F\u56FE\u540C\u6587\u4EF6\u5939",
                SaveCustomFolder = "\u6307\u5B9A\u6587\u4EF6\u5939",
                Browse = "\u6D4F\u89C8...",
                NoFolderChosen = "(\u672A\u9009\u62E9\u6587\u4EF6\u5939)",
                OriginalFileLabel = "\u539F\u56FE\u5904\u7406",
                DeleteOriginalCheck = "\u8F6C\u6362\u540E\u5220\u9664\u539F\u56FE (\u56DE\u6536\u7AD9)",
                SavedNote = "\u8BBE\u7F6E\u4F1A\u81EA\u52A8\u4FDD\u5B58\u3002",
                UninstallHeading = "\u5378\u8F7D",
                UninstallDesc = "\u4ECE\u6B64\u7535\u8111\u4E2D\u79FB\u9664 ImgCon \u53CA\u5176\u4FDD\u5B58\u7684\u8BBE\u7F6E\u3002",
                UninstallButton = "\u5378\u8F7D ImgCon",
                UninstallConfirmTitle = "\u5378\u8F7D ImgCon",
                UninstallConfirmBody = "\u786E\u5B9A\u5378\u8F7D ImgCon\uFF1F\r\n\r\n\u8FD9\u5C06\u5173\u95ED\u5E94\u7528\u3001\u5220\u9664\u5DF2\u4FDD\u5B58\u7684\u8BBE\u7F6E\u5E76\u79FB\u9664:\r\n{0}",
                UninstallErrorTitle = "\u5378\u8F7D\u9519\u8BEF"
            },
            new Strings
            {
                Code = "ja",
                DisplayName = "\u65E5\u672C\u8A9E",
                TabConvert = "\u5909\u63DB",
                TabSettings = "\u8A2D\u5B9A",
                DropHint = "\u753B\u50CF\u3092\u3053\u3053\u306B\u30C9\u30ED\u30C3\u30D7\r\n\u307E\u305F\u306F\u30AF\u30EA\u30C3\u30AF\u3057\u3066\u9078\u629E\r\n(PNG, JPG, WebP, HEIC, GIF, BMP, TIFF, ICO)",
                NoImage = "\u753B\u50CF\u304C\u9078\u629E\u3055\u308C\u3066\u3044\u307E\u305B\u3093\u3002",
                Prev = "< \u524D\u3078",
                Next = "\u6B21\u3078 >",
                Clear = "\u30AF\u30EA\u30A2",
                FormatLabel = "\u51FA\u529B\u5F62\u5F0F:",
                SelectImages = "\u753B\u50CF\u3092\u9078\u629E...",
                ConvertDelete = "\u5909\u63DB\u3057\u3066\u524A\u9664",
                ConvertDeleteCount = "\u5909\u63DB\u3057\u3066\u524A\u9664 ({0})",
                ConvertKeep = "\u5909\u63DB",
                ConvertKeepCount = "\u5909\u63DB ({0})",
                OpenFolder = "\u30D5\u30A9\u30EB\u30C0\u3092\u958B\u304F",
                ReadyHintDelete = "\u753B\u50CF\u3092\u9078\u629E\u307E\u305F\u306F\u30C9\u30ED\u30C3\u30D7\u3057\u3066\u30D7\u30EC\u30D3\u30E5\u30FC\u3002\u5909\u63DB\u5F8C\u3001\u5143\u30D5\u30A1\u30A4\u30EB\u306F\u3054\u307F\u7BB1\u3078\u79FB\u52D5\u3055\u308C\u307E\u3059\u3002",
                ReadyHintKeep = "\u753B\u50CF\u3092\u9078\u629E\u307E\u305F\u306F\u30C9\u30ED\u30C3\u30D7\u3057\u3066\u30D7\u30EC\u30D3\u30E5\u30FC\u3002\u5143\u30D5\u30A1\u30A4\u30EB\u306F\u4FDD\u6301\u3055\u308C\u307E\u3059\u3002",
                QueueCleared = "\u30AD\u30E5\u30FC\u3092\u30AF\u30EA\u30A2\u3057\u307E\u3057\u305F\u3002",
                QueuedStatus = "{0} \u4EF6\u306E\u753B\u50CF\u304C\u6E96\u5099\u5B8C\u4E86\u3002\u30D7\u30EC\u30D3\u30E5\u30FC\u3092\u78BA\u8A8D\u3057\u3066\u5909\u63DB\u3057\u3066\u304F\u3060\u3055\u3044\u3002",
                ModeFit = "\u30D5\u30A3\u30C3\u30C8",
                ModeCrop = "\u5207\u308A\u629C\u304D",
                DestSame = "\u540C\u3058\u30D5\u30A9\u30EB\u30C0",
                DestCustomMissing = "\u30D5\u30A9\u30EB\u30C0\u9078\u629E",
                FolderPickerDesc = "\u51FA\u529B\u30D5\u30A9\u30EB\u30C0\u3092\u9078\u629E",
                ConfirmTitle = "\u5909\u63DB\u306E\u78BA\u8A8D",
                ConfirmSingleDelete = "\u3053\u306E\u753B\u50CF\u3092 {0} \u306B\u5909\u63DB\u3057\u3001\u5143\u30D5\u30A1\u30A4\u30EB\u3092\u524A\u9664\u3057\u307E\u3059\u304B\uFF1F",
                ConfirmMultiDelete = "{0} \u4EF6\u306E\u753B\u50CF\u3092 {1} \u306B\u5909\u63DB\u3057\u3001\u5143\u30D5\u30A1\u30A4\u30EB\u3092\u524A\u9664\u3057\u307E\u3059\u304B\uFF1F",
                ConfirmSingleKeep = "\u3053\u306E\u753B\u50CF\u3092 {0} \u306B\u5909\u63DB\u3057\u307E\u3059\u304B\uFF1F",
                ConfirmMultiKeep = "{0} \u4EF6\u306E\u753B\u50CF\u3092 {1} \u306B\u5909\u63DB\u3057\u307E\u3059\u304B\uFF1F",
                ConfirmOriginalLabel = "\u5143\u30D5\u30A1\u30A4\u30EB: ",
                ConfirmOutputLabel = "\u51FA\u529B\u5148:     ",
                ConfirmMore = "...\u4ED6 {0} \u4EF6",
                ConfirmRecycleNote = "\u5909\u63DB\u306B\u6210\u529F\u3057\u305F\u5834\u5408\u306E\u307F\u3001\u5143\u30D5\u30A1\u30A4\u30EB\u304C\u3054\u307F\u7BB1\u306B\u79FB\u52D5\u3055\u308C\u307E\u3059\u3002",
                ConfirmKeepNote = "\u5143\u30D5\u30A1\u30A4\u30EB\u306F\u4FDD\u6301\u3055\u308C\u307E\u3059\u3002",
                ConvertedSummaryDelete = "{0} \u4EF6\u3092 {1} \u306B\u5909\u63DB\u3057\u3001\u5143\u30D5\u30A1\u30A4\u30EB\u3092\u3054\u307F\u7BB1\u306B\u79FB\u52D5\u3057\u307E\u3057\u305F\u3002",
                ConvertedSummaryKeep = "{0} \u4EF6\u3092 {1} \u306B\u5909\u63DB\u3057\u307E\u3057\u305F (\u5143\u30D5\u30A1\u30A4\u30EB\u4FDD\u6301)\u3002",
                ConvertedItemDelete = "OK: {0} (\u5143\u30D5\u30A1\u30A4\u30EB\u306F\u3054\u307F\u7BB1\u3078)",
                ConvertedItemKeep = "OK: {0}",
                ErrorPrefix = "\u30A8\u30E9\u30FC ({0}): {1} [{2}]",
                OriginalKept = "\u5143\u30D5\u30A1\u30A4\u30EB\u4FDD\u6301",
                SkippedNotFile = "\u30B9\u30AD\u30C3\u30D7 (\u30D5\u30A1\u30A4\u30EB\u3067\u306F\u3042\u308A\u307E\u305B\u3093): ",
                LoadError = "{0} \u3092\u8AAD\u307F\u8FBC\u3081\u307E\u305B\u3093\u3067\u3057\u305F: {1}",
                PreviewError = "\u30D7\u30EC\u30D3\u30E5\u30FC\u30A8\u30E9\u30FC: ",
                SelectDialogTitle = "\u753B\u50CF\u3092\u9078\u629E",
                FilterImages = "\u753B\u50CF\u30D5\u30A1\u30A4\u30EB",
                FilterAll = "\u3059\u3079\u3066\u306E\u30D5\u30A1\u30A4\u30EB",
                ThemeLabel = "\u30C6\u30FC\u30DE",
                ThemeLight = "\u30E9\u30A4\u30C8",
                ThemeDark = "\u30C0\u30FC\u30AF",
                LanguageLabel = "\u8A00\u8A9E",
                ImageFitLabel = "ICO \u30D5\u30A3\u30C3\u30C8",
                FitOption = "\u6B63\u65B9\u5F62\u306B\u53CE\u3081\u308B",
                CropOption = "\u6B63\u65B9\u5F62\u306B\u5207\u308A\u629C\u304F",
                SaveLocationLabel = "\u4FDD\u5B58\u5148",
                SaveSameFolder = "\u5143\u3068\u540C\u3058\u30D5\u30A9\u30EB\u30C0",
                SaveCustomFolder = "\u6307\u5B9A\u3057\u305F\u30D5\u30A9\u30EB\u30C0",
                Browse = "\u53C2\u7167...",
                NoFolderChosen = "(\u30D5\u30A9\u30EB\u30C0\u672A\u9078\u629E)",
                OriginalFileLabel = "\u5143\u30D5\u30A1\u30A4\u30EB",
                DeleteOriginalCheck = "\u5909\u63DB\u5F8C\u306B\u5143\u30D5\u30A1\u30A4\u30EB\u3092\u524A\u9664 (\u3054\u307F\u7BB1)",
                SavedNote = "\u8A2D\u5B9A\u306F\u81EA\u52D5\u7684\u306B\u4FDD\u5B58\u3055\u308C\u307E\u3059\u3002",
                UninstallHeading = "\u30A2\u30F3\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB",
                UninstallDesc = "ImgCon \u3068\u4FDD\u5B58\u6E08\u307F\u8A2D\u5B9A\u3092\u3053\u306E PC \u304B\u3089\u524A\u9664\u3057\u307E\u3059\u3002",
                UninstallButton = "ImgCon \u3092\u30A2\u30F3\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB",
                UninstallConfirmTitle = "ImgCon \u306E\u30A2\u30F3\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB",
                UninstallConfirmBody = "ImgCon \u3092\u30A2\u30F3\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB\u3057\u307E\u3059\u304B\uFF1F\r\n\r\n\u30A2\u30D7\u30EA\u3092\u7D42\u4E86\u3057\u3001\u4FDD\u5B58\u6E08\u307F\u8A2D\u5B9A\u3068\u4EE5\u4E0B\u3092\u524A\u9664\u3057\u307E\u3059:\r\n{0}",
                UninstallErrorTitle = "\u30A2\u30F3\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB\u30A8\u30E9\u30FC"
            }
        };

        public static Strings[] GetAll()
        {
            return All;
        }

        public static Strings GetByCode(string code)
        {
            if (!string.IsNullOrEmpty(code))
            {
                for (int i = 0; i < All.Length; i++)
                {
                    if (string.Equals(All[i].Code, code, StringComparison.OrdinalIgnoreCase))
                        return All[i];
                }
            }
            return All[0];
        }
    }

    public class OutputFormatItem
    {
        public string Extension;
        public string Label;

        public OutputFormatItem(string ext, string label)
        {
            Extension = ext;
            Label = label;
        }

        public override string ToString()
        {
            return Label;
        }
    }

    public class AppSettings
    {
        public bool DarkMode = false;
        public string Language = "en";
        public bool CropToSquare = false;
        public bool UseCustomOutputDir = false;
        public string CustomOutputDir = "";
        public bool DeleteOriginal = true;
        public string OutputFormat = ".ico";

        private const string RegPath = @"Software\ImgCon";
        private static readonly string[] OldRegPaths = new string[]
        {
            @"Software\Image2Icon",
            @"Software\ImageToIco"
        };

        public static AppSettings Load()
        {
            var s = new AppSettings();
            try
            {
                RegistryKey key = Registry.CurrentUser.OpenSubKey(RegPath);
                if (key == null)
                {
                    for (int i = 0; i < OldRegPaths.Length; i++)
                    {
                        key = Registry.CurrentUser.OpenSubKey(OldRegPaths[i]);
                        if (key != null) break;
                    }
                }

                if (key != null)
                {
                    using (key)
                    {
                        object dm = key.GetValue("DarkMode");
                        if (dm is int) s.DarkMode = ((int)dm) == 1;

                        object lg = key.GetValue("Language");
                        if (lg is string) s.Language = (string)lg;

                        object crop = key.GetValue("CropToSquare");
                        if (crop is int) s.CropToSquare = ((int)crop) == 1;

                        object useCustom = key.GetValue("UseCustomOutputDir");
                        if (useCustom is int) s.UseCustomOutputDir = ((int)useCustom) == 1;

                        object customDir = key.GetValue("CustomOutputDir");
                        if (customDir is string) s.CustomOutputDir = (string)customDir;

                        object del = key.GetValue("DeleteOriginal");
                        if (del is int) s.DeleteOriginal = ((int)del) == 1;

                        object fmt = key.GetValue("OutputFormat");
                        if (fmt is string && !string.IsNullOrEmpty((string)fmt)) s.OutputFormat = (string)fmt;
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RegPath))
                {
                    if (key != null)
                    {
                        key.SetValue("DarkMode", DarkMode ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("Language", Language ?? "en", RegistryValueKind.String);
                        key.SetValue("CropToSquare", CropToSquare ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("UseCustomOutputDir", UseCustomOutputDir ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("CustomOutputDir", CustomOutputDir ?? "", RegistryValueKind.String);
                        key.SetValue("DeleteOriginal", DeleteOriginal ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("OutputFormat", OutputFormat ?? ".ico", RegistryValueKind.String);
                    }
                }
            }
            catch { }
        }

        public static void DeleteRegistryKeys()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(RegPath, false); } catch { }
            for (int i = 0; i < OldRegPaths.Length; i++)
            {
                try { Registry.CurrentUser.DeleteSubKeyTree(OldRegPaths[i], false); } catch { }
            }
        }
    }

    public class MainForm : Form
    {
        private const string AppName = "ImgCon";
        private const string GitHubUrl = "https://github.com/t00fryd";
        private const string WebsiteUrl = "https://www.toofryd.com";
        private const int PreviewSize = 196;

        private static readonly int[] IconSizes = new int[] { 16, 24, 32, 48, 64, 128, 256 };
        private static readonly OutputFormatItem[] Formats = new OutputFormatItem[]
        {
            new OutputFormatItem(".ico", "ICO (multi-size icon)"),
            new OutputFormatItem(".png", "PNG (lossless, alpha)"),
            new OutputFormatItem(".jpg", "JPG (photo, small size)"),
            new OutputFormatItem(".bmp", "BMP (uncompressed)"),
            new OutputFormatItem(".tiff", "TIFF (lossless)"),
            new OutputFormatItem(".gif", "GIF")
        };

        // Top tab bar
        private readonly DoubleBufferedPanel tabBar;
        private readonly Button tabConvertBtn;
        private readonly Button tabSettingsBtn;
        private readonly Panel tabUnderline;
        private readonly Panel tabDivider;

        // Views
        private readonly DoubleBufferedPanel convertPanel;
        private readonly DoubleBufferedPanel settingsPanel;

        // Convert controls
        private readonly DoubleBufferedPanel previewFrame;
        private readonly PictureBox previewBox;
        private readonly DoubleBufferedPanel dropPanel;
        private readonly Label dropLabel;
        private readonly Label fileInfoLabel;
        private readonly ThemedButton prevButton;
        private readonly ThemedButton nextButton;
        private readonly ThemedButton clearButton;
        private readonly Label formatLabel;
        private readonly ThemedComboBox formatCombo;
        private readonly ThemedButton selectButton;
        private readonly ThemedButton convertButton;
        private readonly ThemedButton openFolderButton;
        private readonly DoubleBufferedPanel statusFrame;
        private readonly TextBox statusBox;

        // Settings controls
        private readonly Label themeLabel;
        private readonly ThemedComboBox themeCombo;
        private readonly Label languageLabel;
        private readonly ThemedComboBox languageCombo;
        private readonly Label imageFitLabel;
        private readonly ThemedComboBox imageFitCombo;
        private readonly Label saveLocationLabel;
        private readonly ThemedComboBox saveLocationCombo;
        private readonly DoubleBufferedPanel customPathFrame;
        private readonly TextBox customPathBox;
        private readonly ThemedButton browseFolderBtn;
        private readonly Label originalFileLabel;
        private readonly CheckBox deleteOriginalCheck;
        private readonly Label savedNoteLabel;
        private readonly Panel settingsDivider;
        private readonly Label uninstallHeadingLabel;
        private readonly Label uninstallDescLabel;
        private readonly Button uninstallButton;

        // Footer bar
        private readonly DoubleBufferedPanel footerBar;
        private readonly Panel footerDivider;
        private readonly Label footerBrandLabel;
        private readonly Label footerDotLabel;
        private readonly LinkLabel githubLink;
        private readonly LinkLabel websiteLink;
        private readonly ToolTip linkToolTip;

        // State
        private readonly AppSettings settings;
        private readonly List<string> pendingFiles = new List<string>();
        private readonly Dictionary<string, BitmapSource> previewCache = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);
        private int currentIndex = -1;
        private string lastOutputFolder = null;
        private bool isSettingsTab = false;
        private bool statusHasCustomLog = false;
        private bool initializing = true;
        private System.Drawing.Color dropBorderColor = System.Drawing.Color.Gray;
        private Strings lang;

        public MainForm(string[] initialFiles)
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            settings = AppSettings.Load();
            lang = Localization.GetByCode(settings.Language);

            Text = AppName;
            try
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath);
            }
            catch { }
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new System.Drawing.Size(620, 526);
            MinimumSize = new System.Drawing.Size(560, 488);
            Font = new Font("Segoe UI", 9.5f);
            AllowDrop = true;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;

            // --- Tab Bar ---
            tabBar = new DoubleBufferedPanel { Dock = DockStyle.Top, Height = 40 };

            tabConvertBtn = new Button
            {
                Location = new System.Drawing.Point(0, 0),
                Size = new System.Drawing.Size(134, 37),
                FlatStyle = FlatStyle.Flat,
                Cursor = System.Windows.Forms.Cursors.Hand,
                TabStop = false
            };
            tabConvertBtn.FlatAppearance.BorderSize = 0;
            tabConvertBtn.Click += (s, e) => SwitchTab(false);

            tabSettingsBtn = new Button
            {
                Location = new System.Drawing.Point(134, 0),
                Size = new System.Drawing.Size(134, 37),
                FlatStyle = FlatStyle.Flat,
                Cursor = System.Windows.Forms.Cursors.Hand,
                TabStop = false
            };
            tabSettingsBtn.FlatAppearance.BorderSize = 0;
            tabSettingsBtn.Click += (s, e) => SwitchTab(true);

            tabUnderline = new Panel
            {
                Location = new System.Drawing.Point(0, 37),
                Size = new System.Drawing.Size(134, 2)
            };

            tabDivider = new Panel { Dock = DockStyle.Bottom, Height = 1 };

            tabBar.Controls.Add(tabConvertBtn);
            tabBar.Controls.Add(tabSettingsBtn);
            tabBar.Controls.Add(tabUnderline);
            tabBar.Controls.Add(tabDivider);

            // --- Convert Panel ---
            convertPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                AllowDrop = true
            };
            convertPanel.DragEnter += OnDragEnter;
            convertPanel.DragDrop += OnDragDrop;

            var convertGrid = new DoubleBufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = new Padding(0)
            };
            convertGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            convertGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 212f));
            convertGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            convertGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
            convertGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Row 0: Preview | Drop + Info + Nav
            var topRow = new DoubleBufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0)
            };
            topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, PreviewSize + 18f));
            topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            previewFrame = new DoubleBufferedPanel
            {
                Width = PreviewSize + 2,
                Height = PreviewSize + 2,
                Padding = new Padding(1),
                Margin = new Padding(0, 0, 16, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                AllowDrop = true
            };
            previewFrame.DragEnter += OnDragEnter;
            previewFrame.DragDrop += OnDragDrop;

            previewBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                SizeMode = PictureBoxSizeMode.CenterImage,
                BackgroundImageLayout = ImageLayout.Tile,
                AllowDrop = true
            };
            previewBox.DragEnter += OnDragEnter;
            previewBox.DragDrop += OnDragDrop;
            previewFrame.Controls.Add(previewBox);

            var rightCol = new DoubleBufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = new Padding(0)
            };
            rightCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rightCol.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            rightCol.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            rightCol.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            dropPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(2),
                Margin = new Padding(0, 0, 0, 8),
                Cursor = System.Windows.Forms.Cursors.Hand,
                AllowDrop = true
            };
            dropPanel.DragEnter += OnDragEnter;
            dropPanel.DragDrop += OnDragDrop;
            dropPanel.Click += OnSelectClick;
            dropPanel.Paint += OnDropPanelPaint;

            dropLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                AllowDrop = true,
                Padding = new Padding(8)
            };
            dropLabel.DragEnter += OnDragEnter;
            dropLabel.DragDrop += OnDragDrop;
            dropLabel.Click += OnSelectClick;
            dropPanel.Controls.Add(dropLabel);

            fileInfoLabel = new Label
            {
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                Margin = new Padding(2, 0, 2, 4),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var navRow = new DoubleBufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0)
            };
            navRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            navRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            navRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            navRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            prevButton = new ThemedButton { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), Enabled = false };
            prevButton.Click += (s, e) => ShowIndex(currentIndex - 1);

            nextButton = new ThemedButton { Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0), Enabled = false };
            nextButton.Click += (s, e) => ShowIndex(currentIndex + 1);

            clearButton = new ThemedButton { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0), Enabled = false };
            clearButton.Click += (s, e) => ClearQueue();

            navRow.Controls.Add(prevButton, 0, 0);
            navRow.Controls.Add(nextButton, 1, 0);
            navRow.Controls.Add(clearButton, 2, 0);

            rightCol.Controls.Add(dropPanel, 0, 0);
            rightCol.Controls.Add(fileInfoLabel, 0, 1);
            rightCol.Controls.Add(navRow, 0, 2);

            topRow.Controls.Add(previewFrame, 0, 0);
            topRow.Controls.Add(rightCol, 1, 0);

            // Row 1: Output format selector on Convert tab
            var formatRow = new DoubleBufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 8, 0, 0)
            };
            formatRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118f));
            formatRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            formatRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            formatLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(2, 0, 6, 0)
            };

            formatCombo = new ThemedComboBox
            {
                Width = 240,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 2, 0, 0)
            };
            int selectedFmtIdx = 0;
            for (int i = 0; i < Formats.Length; i++)
            {
                formatCombo.Items.Add(Formats[i]);
                if (string.Equals(Formats[i].Extension, settings.OutputFormat, StringComparison.OrdinalIgnoreCase))
                    selectedFmtIdx = i;
            }
            formatCombo.SelectedIndex = selectedFmtIdx;
            formatCombo.SelectedIndexChanged += OnFormatChanged;

            formatRow.Controls.Add(formatLabel, 0, 0);
            formatRow.Controls.Add(formatCombo, 1, 0);

            // Row 2: Action buttons
            var actionRow = new DoubleBufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 8, 0, 6)
            };
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            actionRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            selectButton = new ThemedButton { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
            selectButton.Click += OnSelectClick;

            convertButton = new ThemedButton { Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0), Enabled = false };
            convertButton.Click += OnConvertClick;

            openFolderButton = new ThemedButton { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0), Enabled = false };
            openFolderButton.Click += OnOpenFolderClick;

            actionRow.Controls.Add(selectButton, 0, 0);
            actionRow.Controls.Add(convertButton, 1, 0);
            actionRow.Controls.Add(openFolderButton, 2, 0);

            // Row 3: Status box
            statusFrame = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(1),
                Margin = new Padding(0, 6, 0, 0)
            };
            statusBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical
            };
            statusFrame.Controls.Add(statusBox);

            convertGrid.Controls.Add(topRow, 0, 0);
            convertGrid.Controls.Add(formatRow, 0, 1);
            convertGrid.Controls.Add(actionRow, 0, 2);
            convertGrid.Controls.Add(statusFrame, 0, 3);
            convertPanel.Controls.Add(convertGrid);

            // --- Settings Panel ---
            settingsPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(22, 16, 22, 16),
                Visible = false
            };

            var settingsGrid = new DoubleBufferedTableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 11,
                Margin = new Padding(0)
            };
            settingsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145f));
            settingsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            themeLabel = MakeSettingLabel();
            themeCombo = new ThemedComboBox { Width = 240, Margin = new Padding(0, 5, 0, 5) };
            themeCombo.SelectedIndexChanged += OnThemeComboChanged;

            languageLabel = MakeSettingLabel();
            languageCombo = new ThemedComboBox { Width = 240, Margin = new Padding(0, 5, 0, 5) };
            Strings[] allLangs = Localization.GetAll();
            int selectedLangIdx = 0;
            for (int i = 0; i < allLangs.Length; i++)
            {
                languageCombo.Items.Add(allLangs[i].DisplayName);
                if (string.Equals(allLangs[i].Code, lang.Code, StringComparison.OrdinalIgnoreCase))
                    selectedLangIdx = i;
            }
            languageCombo.SelectedIndex = selectedLangIdx;
            languageCombo.SelectedIndexChanged += OnLanguageComboChanged;

            imageFitLabel = MakeSettingLabel();
            imageFitCombo = new ThemedComboBox { Width = 240, Margin = new Padding(0, 5, 0, 5) };
            imageFitCombo.SelectedIndexChanged += OnImageFitChanged;

            saveLocationLabel = MakeSettingLabel();
            saveLocationCombo = new ThemedComboBox { Width = 240, Margin = new Padding(0, 5, 0, 5) };
            saveLocationCombo.SelectedIndexChanged += OnSaveLocationChanged;

            var customPathRow = new DoubleBufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Height = 32,
                Margin = new Padding(0, 0, 0, 8)
            };
            customPathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            customPathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104f));
            customPathRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            customPathFrame = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(4, 5, 4, 4),
                Margin = new Padding(0, 1, 8, 1)
            };
            customPathBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                ReadOnly = true
            };
            customPathFrame.Controls.Add(customPathBox);

            browseFolderBtn = new ThemedButton { Dock = DockStyle.Fill, Margin = new Padding(0) };
            browseFolderBtn.Click += OnBrowseFolderClick;

            customPathRow.Controls.Add(customPathFrame, 0, 0);
            customPathRow.Controls.Add(browseFolderBtn, 1, 0);

            originalFileLabel = MakeSettingLabel();
            deleteOriginalCheck = new CheckBox
            {
                AutoSize = true,
                Checked = settings.DeleteOriginal,
                Margin = new Padding(0, 6, 0, 6)
            };
            deleteOriginalCheck.CheckedChanged += OnDeleteOriginalChanged;

            savedNoteLabel = new Label { AutoSize = true, Margin = new Padding(0, 4, 0, 10) };
            settingsDivider = new Panel { Dock = DockStyle.Fill, Height = 1, Margin = new Padding(0, 6, 0, 14) };

            uninstallHeadingLabel = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 4)
            };
            uninstallDescLabel = new Label
            {
                AutoSize = true,
                MaximumSize = new System.Drawing.Size(540, 0),
                Margin = new Padding(0, 0, 0, 10)
            };
            uninstallButton = new Button
            {
                Width = 220,
                Height = 34,
                Margin = new Padding(0, 0, 0, 8)
            };
            uninstallButton.Click += OnUninstallClick;

            settingsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 21f));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            settingsGrid.Controls.Add(themeLabel, 0, 0);
            settingsGrid.Controls.Add(themeCombo, 1, 0);
            settingsGrid.Controls.Add(languageLabel, 0, 1);
            settingsGrid.Controls.Add(languageCombo, 1, 1);
            settingsGrid.Controls.Add(imageFitLabel, 0, 2);
            settingsGrid.Controls.Add(imageFitCombo, 1, 2);
            settingsGrid.Controls.Add(saveLocationLabel, 0, 3);
            settingsGrid.Controls.Add(saveLocationCombo, 1, 3);
            settingsGrid.Controls.Add(customPathRow, 1, 4);
            settingsGrid.Controls.Add(originalFileLabel, 0, 5);
            settingsGrid.Controls.Add(deleteOriginalCheck, 1, 5);
            settingsGrid.Controls.Add(savedNoteLabel, 1, 6);
            settingsGrid.Controls.Add(settingsDivider, 0, 7);
            settingsGrid.SetColumnSpan(settingsDivider, 2);
            settingsGrid.Controls.Add(uninstallHeadingLabel, 0, 8);
            settingsGrid.SetColumnSpan(uninstallHeadingLabel, 2);
            settingsGrid.Controls.Add(uninstallDescLabel, 0, 9);
            settingsGrid.SetColumnSpan(uninstallDescLabel, 2);
            settingsGrid.Controls.Add(uninstallButton, 0, 10);
            settingsGrid.SetColumnSpan(uninstallButton, 2);

            settingsPanel.Controls.Add(settingsGrid);

            // --- Footer Bar ---
            linkToolTip = new ToolTip();

            footerBar = new DoubleBufferedPanel { Dock = DockStyle.Bottom, Height = 28 };
            footerDivider = new Panel { Dock = DockStyle.Top, Height = 1 };

            footerBrandLabel = new Label
            {
                Text = AppName,
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = 120,
                Padding = new Padding(14, 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 8.25f)
            };

            var linksFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 6, 12, 0)
            };

            githubLink = new LinkLabel
            {
                Text = "GitHub",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.25f),
                LinkBehavior = LinkBehavior.HoverUnderline,
                Margin = new Padding(0, 0, 4, 0)
            };
            githubLink.LinkClicked += (s, e) => OpenExternalUrl(GitHubUrl);
            linkToolTip.SetToolTip(githubLink, GitHubUrl);

            footerDotLabel = new Label
            {
                Text = "\u00B7",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.25f),
                Margin = new Padding(0, 0, 4, 0)
            };

            websiteLink = new LinkLabel
            {
                Text = "toofryd.com",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.25f),
                LinkBehavior = LinkBehavior.HoverUnderline,
                Margin = new Padding(0)
            };
            websiteLink.LinkClicked += (s, e) => OpenExternalUrl(WebsiteUrl);
            linkToolTip.SetToolTip(websiteLink, WebsiteUrl);

            linksFlow.Controls.Add(githubLink);
            linksFlow.Controls.Add(footerDotLabel);
            linksFlow.Controls.Add(websiteLink);

            footerBar.Controls.Add(linksFlow);
            footerBar.Controls.Add(footerBrandLabel);
            footerBar.Controls.Add(footerDivider);

            Controls.Add(convertPanel);
            Controls.Add(settingsPanel);
            Controls.Add(footerBar);
            Controls.Add(tabBar);

            ApplyLanguage();
            ApplyTheme();
            UpdateOutputPathControls();
            SwitchTab(false);
            initializing = false;

            HandleCreated += (s, e) =>
            {
                ApplyTitleBarTheme(settings.DarkMode);
                ApplyScrollbarTheme(settings.DarkMode);
            };
            statusBox.HandleCreated += (s, e) => ApplyScrollbarTheme(settings.DarkMode);
            settingsPanel.HandleCreated += (s, e) => ApplyScrollbarTheme(settings.DarkMode);

            if (initialFiles != null && initialFiles.Length > 0)
            {
                Shown += (s, e) => QueueFiles(initialFiles);
            }
        }

        private static Label MakeSettingLabel()
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 0, 8, 2)
            };
        }

        private static void OpenExternalUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(
                    "Could not open link:\r\n" + url + "\r\n\r\n" + ex.Message,
                    AppName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposePreviewImage();
                if (previewBox != null && previewBox.BackgroundImage != null)
                {
                    previewBox.BackgroundImage.Dispose();
                    previewBox.BackgroundImage = null;
                }
            }
            base.Dispose(disposing);
        }

        private void OnDropPanelPaint(object sender, PaintEventArgs e)
        {
            using (var pen = new System.Drawing.Pen(dropBorderColor, 1f))
            {
                pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                e.Graphics.DrawRectangle(pen, 0, 0, dropPanel.Width - 1, dropPanel.Height - 1);
            }
        }

        private void SwitchTab(bool showSettings)
        {
            SuspendLayout();
            isSettingsTab = showSettings;
            convertPanel.Visible = !showSettings;
            settingsPanel.Visible = showSettings;
            tabUnderline.Left = showSettings ? tabSettingsBtn.Left : tabConvertBtn.Left;
            tabUnderline.Width = showSettings ? tabSettingsBtn.Width : tabConvertBtn.Width;
            UpdateTabHeaderColors();
            ResumeLayout(true);
        }

        private void OnFormatChanged(object sender, EventArgs e)
        {
            if (initializing || formatCombo.SelectedIndex < 0)
                return;
            settings.OutputFormat = Formats[formatCombo.SelectedIndex].Extension;
            settings.Save();
            RefreshPreview();
        }

        private void OnThemeComboChanged(object sender, EventArgs e)
        {
            if (initializing || themeCombo.SelectedIndex < 0)
                return;
            settings.DarkMode = (themeCombo.SelectedIndex == 1);
            settings.Save();
            ApplyTheme();
        }

        private void OnLanguageComboChanged(object sender, EventArgs e)
        {
            if (initializing || languageCombo.SelectedIndex < 0)
                return;
            Strings[] all = Localization.GetAll();
            if (languageCombo.SelectedIndex >= all.Length)
                return;
            lang = all[languageCombo.SelectedIndex];
            settings.Language = lang.Code;
            settings.Save();
            ApplyLanguage();
        }

        private void OnImageFitChanged(object sender, EventArgs e)
        {
            if (initializing || imageFitCombo.SelectedIndex < 0)
                return;
            settings.CropToSquare = (imageFitCombo.SelectedIndex == 1);
            settings.Save();
            RefreshPreview();
        }

        private void OnSaveLocationChanged(object sender, EventArgs e)
        {
            if (initializing || saveLocationCombo.SelectedIndex < 0)
                return;
            settings.UseCustomOutputDir = (saveLocationCombo.SelectedIndex == 1);
            settings.Save();
            UpdateOutputPathControls();
            RefreshPreview();
        }

        private void OnBrowseFolderClick(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = lang.FolderPickerDesc;
                if (!string.IsNullOrEmpty(settings.CustomOutputDir) && Directory.Exists(settings.CustomOutputDir))
                    fbd.SelectedPath = settings.CustomOutputDir;
                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    settings.CustomOutputDir = fbd.SelectedPath;
                    settings.UseCustomOutputDir = true;
                    settings.Save();

                    bool prev = initializing;
                    initializing = true;
                    saveLocationCombo.SelectedIndex = 1;
                    initializing = prev;

                    UpdateOutputPathControls();
                    RefreshPreview();
                }
            }
        }

        private void OnDeleteOriginalChanged(object sender, EventArgs e)
        {
            if (initializing)
                return;
            settings.DeleteOriginal = deleteOriginalCheck.Checked;
            settings.Save();
            if (!statusHasCustomLog)
                statusBox.Text = settings.DeleteOriginal ? lang.ReadyHintDelete : lang.ReadyHintKeep;
            UpdateControls();
        }

        private void UpdateOutputPathControls()
        {
            bool custom = settings.UseCustomOutputDir;
            customPathBox.Text = string.IsNullOrEmpty(settings.CustomOutputDir)
                ? lang.NoFolderChosen
                : settings.CustomOutputDir;
            browseFolderBtn.Enabled = custom;
            customPathBox.Enabled = custom;
        }

        private void ApplyLanguage()
        {
            SuspendLayout();
            bool prevInit = initializing;
            initializing = true;

            Text = AppName;
            tabConvertBtn.Text = lang.TabConvert;
            tabSettingsBtn.Text = lang.TabSettings;
            dropLabel.Text = lang.DropHint;
            prevButton.Text = lang.Prev;
            nextButton.Text = lang.Next;
            clearButton.Text = lang.Clear;
            formatLabel.Text = lang.FormatLabel;
            selectButton.Text = lang.SelectImages;
            openFolderButton.Text = lang.OpenFolder;

            themeLabel.Text = lang.ThemeLabel;
            themeCombo.Items.Clear();
            themeCombo.Items.Add(lang.ThemeLight);
            themeCombo.Items.Add(lang.ThemeDark);
            themeCombo.SelectedIndex = settings.DarkMode ? 1 : 0;

            languageLabel.Text = lang.LanguageLabel;

            imageFitLabel.Text = lang.ImageFitLabel;
            imageFitCombo.Items.Clear();
            imageFitCombo.Items.Add(lang.FitOption);
            imageFitCombo.Items.Add(lang.CropOption);
            imageFitCombo.SelectedIndex = settings.CropToSquare ? 1 : 0;

            saveLocationLabel.Text = lang.SaveLocationLabel;
            saveLocationCombo.Items.Clear();
            saveLocationCombo.Items.Add(lang.SaveSameFolder);
            saveLocationCombo.Items.Add(lang.SaveCustomFolder);
            saveLocationCombo.SelectedIndex = settings.UseCustomOutputDir ? 1 : 0;
            browseFolderBtn.Text = lang.Browse;

            originalFileLabel.Text = lang.OriginalFileLabel;
            deleteOriginalCheck.Text = lang.DeleteOriginalCheck;
            deleteOriginalCheck.Checked = settings.DeleteOriginal;

            savedNoteLabel.Text = lang.SavedNote;
            uninstallHeadingLabel.Text = lang.UninstallHeading;
            uninstallDescLabel.Text = lang.UninstallDesc;
            uninstallButton.Text = lang.UninstallButton;

            if (!statusHasCustomLog)
                statusBox.Text = settings.DeleteOriginal ? lang.ReadyHintDelete : lang.ReadyHintKeep;

            UpdateOutputPathControls();
            UpdateControls();
            RefreshPreview();

            initializing = prevInit;
            ResumeLayout(true);
        }

        private void UpdateTabHeaderColors()
        {
            bool dark = settings.DarkMode;
            System.Drawing.Color tabBarBg = dark ? System.Drawing.Color.FromArgb(24, 24, 26) : System.Drawing.Color.FromArgb(236, 238, 242);
            System.Drawing.Color activeBg = dark ? System.Drawing.Color.FromArgb(30, 30, 32) : System.Drawing.SystemColors.Control;
            System.Drawing.Color activeFg = dark ? System.Drawing.Color.FromArgb(242, 242, 246) : System.Drawing.Color.FromArgb(20, 20, 20);
            System.Drawing.Color inactiveFg = dark ? System.Drawing.Color.FromArgb(165, 165, 175) : System.Drawing.Color.FromArgb(90, 94, 100);
            System.Drawing.Color accent = dark ? System.Drawing.Color.FromArgb(96, 165, 250) : System.Drawing.Color.FromArgb(37, 99, 235);
            System.Drawing.Color divider = dark ? System.Drawing.Color.FromArgb(55, 55, 60) : System.Drawing.Color.FromArgb(210, 214, 220);

            tabBar.BackColor = tabBarBg;
            tabUnderline.BackColor = accent;
            tabDivider.BackColor = divider;

            tabConvertBtn.BackColor = !isSettingsTab ? activeBg : tabBarBg;
            tabConvertBtn.ForeColor = !isSettingsTab ? activeFg : inactiveFg;
            tabConvertBtn.Font = new Font("Segoe UI", 9.5f, !isSettingsTab ? System.Drawing.FontStyle.Bold : System.Drawing.FontStyle.Regular);
            tabConvertBtn.FlatAppearance.MouseOverBackColor = activeBg;

            tabSettingsBtn.BackColor = isSettingsTab ? activeBg : tabBarBg;
            tabSettingsBtn.ForeColor = isSettingsTab ? activeFg : inactiveFg;
            tabSettingsBtn.Font = new Font("Segoe UI", 9.5f, isSettingsTab ? System.Drawing.FontStyle.Bold : System.Drawing.FontStyle.Regular);
            tabSettingsBtn.FlatAppearance.MouseOverBackColor = activeBg;
            tabBar.Invalidate();
        }

        private void ApplyTheme()
        {
            SuspendLayout();
            bool dark = settings.DarkMode;

            System.Drawing.Color formBg = dark ? System.Drawing.Color.FromArgb(30, 30, 32) : System.Drawing.SystemColors.Control;
            System.Drawing.Color panelBg = dark ? System.Drawing.Color.FromArgb(40, 40, 45) : System.Drawing.Color.FromArgb(245, 246, 248);
            System.Drawing.Color inputBg = dark ? System.Drawing.Color.FromArgb(37, 37, 40) : System.Drawing.Color.White;
            System.Drawing.Color borderCol = dark ? System.Drawing.Color.FromArgb(68, 68, 76) : System.Drawing.Color.FromArgb(196, 200, 208);
            System.Drawing.Color btnBg = dark ? System.Drawing.Color.FromArgb(52, 52, 58) : System.Drawing.SystemColors.Control;
            System.Drawing.Color btnBorder = dark ? System.Drawing.Color.FromArgb(85, 85, 92) : System.Drawing.SystemColors.ActiveBorder;
            System.Drawing.Color textFg = dark ? System.Drawing.Color.FromArgb(232, 232, 236) : System.Drawing.Color.FromArgb(36, 36, 38);
            System.Drawing.Color mutedFg = dark ? System.Drawing.Color.FromArgb(178, 178, 190) : System.Drawing.Color.FromArgb(84, 88, 96);
            System.Drawing.Color divider = dark ? System.Drawing.Color.FromArgb(62, 62, 68) : System.Drawing.Color.FromArgb(210, 214, 220);
            System.Drawing.Color checkLight = dark ? System.Drawing.Color.FromArgb(54, 54, 58) : System.Drawing.Color.FromArgb(245, 245, 245);
            System.Drawing.Color checkDark = dark ? System.Drawing.Color.FromArgb(38, 38, 42) : System.Drawing.Color.FromArgb(215, 215, 215);
            System.Drawing.Color dangerBg = dark ? System.Drawing.Color.FromArgb(120, 40, 40) : System.Drawing.Color.FromArgb(238, 215, 215);
            System.Drawing.Color dangerBorder = dark ? System.Drawing.Color.FromArgb(175, 70, 70) : System.Drawing.Color.FromArgb(190, 100, 100);
            System.Drawing.Color dangerFg = dark ? System.Drawing.Color.FromArgb(255, 230, 230) : System.Drawing.Color.FromArgb(120, 20, 20);
            System.Drawing.Color linkCol = dark ? System.Drawing.Color.FromArgb(122, 180, 255) : System.Drawing.Color.FromArgb(0, 102, 204);
            System.Drawing.Color linkActiveCol = dark ? System.Drawing.Color.FromArgb(165, 206, 255) : System.Drawing.Color.FromArgb(0, 132, 255);
            System.Drawing.Color footerBg = dark ? System.Drawing.Color.FromArgb(24, 24, 26) : System.Drawing.Color.FromArgb(236, 238, 242);
            System.Drawing.Color footerDivCol = dark ? System.Drawing.Color.FromArgb(55, 55, 60) : System.Drawing.Color.FromArgb(210, 214, 220);

            dropBorderColor = dark ? System.Drawing.Color.FromArgb(95, 95, 108) : System.Drawing.Color.FromArgb(170, 176, 186);

            BackColor = formBg;
            ForeColor = textFg;
            convertPanel.BackColor = formBg;
            settingsPanel.BackColor = formBg;

            previewFrame.BackColor = borderCol;
            dropPanel.BackColor = panelBg;
            dropPanel.Invalidate();
            dropLabel.ForeColor = mutedFg;
            fileInfoLabel.ForeColor = textFg;
            formatLabel.ForeColor = textFg;

            statusFrame.BackColor = borderCol;
            statusBox.BackColor = inputBg;
            statusBox.ForeColor = textFg;

            customPathFrame.BackColor = borderCol;
            customPathBox.BackColor = inputBg;
            customPathBox.ForeColor = textFg;

            themeLabel.ForeColor = textFg;
            languageLabel.ForeColor = textFg;
            imageFitLabel.ForeColor = textFg;
            saveLocationLabel.ForeColor = textFg;
            originalFileLabel.ForeColor = textFg;
            deleteOriginalCheck.ForeColor = textFg;
            savedNoteLabel.ForeColor = mutedFg;
            settingsDivider.BackColor = divider;
            uninstallHeadingLabel.ForeColor = textFg;
            uninstallDescLabel.ForeColor = mutedFg;

            footerBar.BackColor = footerBg;
            footerDivider.BackColor = footerDivCol;
            footerBrandLabel.ForeColor = mutedFg;
            footerDotLabel.ForeColor = mutedFg;
            githubLink.LinkColor = linkCol;
            githubLink.ActiveLinkColor = linkActiveCol;
            githubLink.VisitedLinkColor = linkCol;
            websiteLink.LinkColor = linkCol;
            websiteLink.ActiveLinkColor = linkActiveCol;
            websiteLink.VisitedLinkColor = linkCol;

            ThemedComboBox[] combos = { formatCombo, themeCombo, languageCombo, imageFitCombo, saveLocationCombo };
            for (int i = 0; i < combos.Length; i++)
            {
                combos[i].DarkModeEnabled = dark;
            }

            ThemedButton[] buttons = { prevButton, nextButton, clearButton, selectButton, convertButton, openFolderButton, browseFolderBtn };
            for (int i = 0; i < buttons.Length; i++)
            {
                ThemedButton btn = buttons[i];
                btn.DarkModeEnabled = dark;
                if (dark)
                {
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.BackColor = btnBg;
                    btn.ForeColor = textFg;
                    btn.FlatAppearance.BorderColor = btnBorder;
                    btn.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(68, 68, 76);
                    btn.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(80, 80, 90);
                    btn.UseVisualStyleBackColor = false;
                }
                else
                {
                    btn.FlatStyle = FlatStyle.Standard;
                    btn.ForeColor = System.Drawing.SystemColors.ControlText;
                    btn.UseVisualStyleBackColor = true;
                }
                btn.Invalidate();
            }

            uninstallButton.FlatStyle = FlatStyle.Flat;
            uninstallButton.BackColor = dangerBg;
            uninstallButton.ForeColor = dangerFg;
            uninstallButton.FlatAppearance.BorderColor = dangerBorder;
            uninstallButton.FlatAppearance.MouseOverBackColor = dark
                ? System.Drawing.Color.FromArgb(148, 50, 50)
                : System.Drawing.Color.FromArgb(228, 195, 195);
            uninstallButton.UseVisualStyleBackColor = false;

            var oldBg = previewBox.BackgroundImage;
            previewBox.BackgroundImage = CreateCheckerboard(PreviewSize, PreviewSize, 10, checkLight, checkDark);
            if (oldBg != null)
                oldBg.Dispose();

            UpdateTabHeaderColors();
            ApplyTitleBarTheme(dark);
            ApplyScrollbarTheme(dark);
            ResumeLayout(true);
        }

        private void ApplyTitleBarTheme(bool dark)
        {
            if (!IsHandleCreated) return;
            try
            {
                int useDark = dark ? 1 : 0;
                if (Program.DwmSetWindowAttribute(Handle, 20, ref useDark, sizeof(int)) != 0)
                    Program.DwmSetWindowAttribute(Handle, 19, ref useDark, sizeof(int));
            }
            catch { }
        }

        private void ApplyScrollbarTheme(bool dark)
        {
            string theme = dark ? "DarkMode_Explorer" : "Explorer";
            try
            {
                if (statusBox.IsHandleCreated)
                    Program.SetWindowTheme(statusBox.Handle, theme, null);
                if (settingsPanel.IsHandleCreated)
                    Program.SetWindowTheme(settingsPanel.Handle, theme, null);
            }
            catch { }
        }

        private static Bitmap CreateCheckerboard(int width, int height, int cellSize, System.Drawing.Color lightColor, System.Drawing.Color darkColor)
        {
            var bmp = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bmp))
            using (var light = new SolidBrush(lightColor))
            using (var dark = new SolidBrush(darkColor))
            {
                for (int y = 0; y < height; y += cellSize)
                {
                    for (int x = 0; x < width; x += cellSize)
                    {
                        bool isLight = (((x / cellSize) + (y / cellSize)) % 2) == 0;
                        g.FillRectangle(isLight ? light : dark, x, y, cellSize, cellSize);
                    }
                }
            }
            return bmp;
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            string exePath = System.Windows.Forms.Application.ExecutablePath;
            string appDir = Path.GetDirectoryName(exePath);

            var filesToRemove = new List<string>();
            filesToRemove.Add(exePath);
            string progCs = Path.Combine(appDir, "Program.cs");
            string buildPs1 = Path.Combine(appDir, "build.ps1");
            string appIco = Path.Combine(appDir, "app.ico");
            if (File.Exists(progCs)) filesToRemove.Add(progCs);
            if (File.Exists(buildPs1)) filesToRemove.Add(buildPs1);
            if (File.Exists(appIco)) filesToRemove.Add(appIco);

            string targetDisplay = filesToRemove.Count > 1 ? appDir : exePath;
            string msg = string.Format(lang.UninstallConfirmBody, targetDisplay);

            DialogResult answer = System.Windows.Forms.MessageBox.Show(
                this,
                msg,
                lang.UninstallConfirmTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2
            );

            if (answer != DialogResult.Yes)
                return;

            try
            {
                AppSettings.DeleteRegistryKeys();

                var cmd = new StringBuilder();
                cmd.Append("/c ping -n 2 127.0.0.1 >nul");
                for (int i = 0; i < filesToRemove.Count; i++)
                {
                    cmd.Append(" & del /f /q \"");
                    cmd.Append(filesToRemove[i]);
                    cmd.Append("\"");
                }
                cmd.Append(" & rmdir \"");
                cmd.Append(appDir);
                cmd.Append("\" 2>nul");

                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = cmd.ToString(),
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
                System.Windows.Forms.Application.Exit();
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(
                    this,
                    ex.Message,
                    lang.UninstallErrorTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void OnDragEnter(object sender, System.Windows.Forms.DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(System.Windows.Forms.DataFormats.FileDrop)
                ? System.Windows.Forms.DragDropEffects.Copy
                : System.Windows.Forms.DragDropEffects.None;
        }

        private void OnDragDrop(object sender, System.Windows.Forms.DragEventArgs e)
        {
            string[] files = e.Data.GetData(System.Windows.Forms.DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0)
            {
                SwitchTab(false);
                QueueFiles(files);
            }
        }

        private void OnSelectClick(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = lang.SelectDialogTitle;
                dlg.Multiselect = true;
                dlg.Filter = string.Format(
                    "{0}|*.png;*.jpg;*.jpeg;*.webp;*.heic;*.heif;*.bmp;*.gif;*.tif;*.tiff;*.ico;*.avif|{1}|*.*",
                    lang.FilterImages,
                    lang.FilterAll
                );
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.FileNames.Length > 0)
                    QueueFiles(dlg.FileNames);
            }
        }

        private void OnOpenFolderClick(object sender, EventArgs e)
        {
            string target = lastOutputFolder;
            if (string.IsNullOrEmpty(target) && settings.UseCustomOutputDir)
                target = settings.CustomOutputDir;

            if (!string.IsNullOrEmpty(target) && Directory.Exists(target))
                Process.Start("explorer.exe", "\"" + target + "\"");
        }

        private void QueueFiles(string[] paths)
        {
            var errors = new List<string>();
            int added = 0;

            foreach (string rawPath in paths)
            {
                if (!File.Exists(rawPath))
                {
                    errors.Add(lang.SkippedNotFile + rawPath);
                    continue;
                }

                string fullPath = Path.GetFullPath(rawPath);
                if (pendingFiles.Contains(fullPath))
                    continue;

                try
                {
                    BitmapSource bmp = ImageConverterCore.LoadBitmap(fullPath);
                    previewCache[fullPath] = bmp;
                    pendingFiles.Add(fullPath);
                    added++;
                }
                catch (Exception ex)
                {
                    errors.Add(string.Format(lang.LoadError, Path.GetFileName(fullPath), ex.Message));
                }
            }

            if (pendingFiles.Count > 0 && currentIndex < 0)
                currentIndex = 0;
            else if (added > 0)
                currentIndex = pendingFiles.Count - added;

            UpdateControls();
            RefreshPreview();

            var log = new List<string>();
            if (pendingFiles.Count > 0)
                log.Add(string.Format(lang.QueuedStatus, pendingFiles.Count));
            log.AddRange(errors);
            if (log.Count > 0)
            {
                statusHasCustomLog = true;
                statusBox.Text = string.Join("\r\n", log.ToArray());
            }
        }

        private void ShowIndex(int index)
        {
            currentIndex = pendingFiles.Count == 0
                ? -1
                : Math.Max(0, Math.Min(pendingFiles.Count - 1, index));
            UpdateControls();
            RefreshPreview();
        }

        private void ClearQueue()
        {
            pendingFiles.Clear();
            previewCache.Clear();
            currentIndex = -1;
            UpdateControls();
            RefreshPreview();
            statusHasCustomLog = true;
            statusBox.Text = lang.QueueCleared;
        }

        private void UpdateControls()
        {
            int count = pendingFiles.Count;
            convertButton.Enabled = count > 0;
            clearButton.Enabled = count > 0;
            prevButton.Enabled = count > 1 && currentIndex > 0;
            nextButton.Enabled = count > 1 && currentIndex < count - 1;
            if (settings.DeleteOriginal)
            {
                convertButton.Text = count > 1
                    ? string.Format(lang.ConvertDeleteCount, count)
                    : lang.ConvertDelete;
            }
            else
            {
                convertButton.Text = count > 1
                    ? string.Format(lang.ConvertKeepCount, count)
                    : lang.ConvertKeep;
            }
            if (!string.IsNullOrEmpty(lastOutputFolder) || (settings.UseCustomOutputDir && Directory.Exists(settings.CustomOutputDir)))
                openFolderButton.Enabled = true;
        }

        private void DisposePreviewImage()
        {
            if (previewBox.Image != null)
            {
                var old = previewBox.Image;
                previewBox.Image = null;
                old.Dispose();
            }
        }

        private void RefreshPreview()
        {
            DisposePreviewImage();

            if (currentIndex < 0 || currentIndex >= pendingFiles.Count)
            {
                fileInfoLabel.Text = lang.NoImage;
                return;
            }

            string path = pendingFiles[currentIndex];
            BitmapSource source;
            if (!previewCache.TryGetValue(path, out source))
            {
                fileInfoLabel.Text = Path.GetFileName(path);
                return;
            }

            try
            {
                string ext = (settings.OutputFormat ?? ".ico").ToLowerInvariant();
                bool isIco = (ext == ".ico");
                bool flattenWhite = (ext == ".jpg" || ext == ".bmp");

                byte[] pngBytes = ImageConverterCore.RenderPreviewPng(
                    source,
                    PreviewSize - 4,
                    isIco && settings.CropToSquare,
                    flattenWhite
                );
                using (var ms = new MemoryStream(pngBytes))
                using (var temp = new Bitmap(ms))
                {
                    previewBox.Image = new Bitmap(temp);
                }

                string destText = settings.UseCustomOutputDir
                    ? (string.IsNullOrEmpty(settings.CustomOutputDir) ? lang.DestCustomMissing : Path.GetFileName(settings.CustomOutputDir.TrimEnd(Path.DirectorySeparatorChar)))
                    : lang.DestSame;
                if (string.IsNullOrEmpty(destText))
                    destText = settings.CustomOutputDir;

                string indexText = pendingFiles.Count > 1
                    ? string.Format(" [{0}/{1}]", currentIndex + 1, pendingFiles.Count)
                    : "";
                string detailText = isIco
                    ? string.Format("16-256, {0}", settings.CropToSquare ? lang.ModeCrop : lang.ModeFit)
                    : string.Format("{0}x{1}", source.PixelWidth, source.PixelHeight);

                fileInfoLabel.Text = string.Format(
                    "{0}{1}\r\n{2}x{3} -> {4} ({5})  |  {6}",
                    Path.GetFileName(path),
                    indexText,
                    source.PixelWidth,
                    source.PixelHeight,
                    ext.ToUpperInvariant(),
                    detailText,
                    destText
                );
            }
            catch (Exception ex)
            {
                fileInfoLabel.Text = lang.PreviewError + ex.Message;
            }
        }

        private void OnConvertClick(object sender, EventArgs e)
        {
            if (pendingFiles.Count == 0)
                return;

            string targetFolder = null;
            if (settings.UseCustomOutputDir)
            {
                if (string.IsNullOrEmpty(settings.CustomOutputDir) || !Directory.Exists(settings.CustomOutputDir))
                {
                    using (var fbd = new FolderBrowserDialog())
                    {
                        fbd.Description = lang.FolderPickerDesc;
                        if (fbd.ShowDialog(this) != DialogResult.OK)
                            return;
                        settings.CustomOutputDir = fbd.SelectedPath;
                        settings.Save();
                        UpdateOutputPathControls();
                    }
                }
                targetFolder = settings.CustomOutputDir;
            }

            string ext = (settings.OutputFormat ?? ".ico").ToLowerInvariant();
            string confirmMsg = BuildConfirmationMessage(pendingFiles, targetFolder, ext);
            DialogResult answer = System.Windows.Forms.MessageBox.Show(
                this,
                confirmMsg,
                lang.ConfirmTitle,
                MessageBoxButtons.YesNo,
                settings.DeleteOriginal ? MessageBoxIcon.Warning : MessageBoxIcon.Question,
                settings.DeleteOriginal ? MessageBoxDefaultButton.Button2 : MessageBoxDefaultButton.Button1
            );

            if (answer != DialogResult.Yes)
                return;

            bool cropToSquare = settings.CropToSquare;
            bool deleteOrig = settings.DeleteOriginal;
            var lines = new List<string>();
            var failed = new List<string>();
            int okCount = 0;

            Cursor = System.Windows.Forms.Cursors.WaitCursor;
            try
            {
                foreach (string inputPath in pendingFiles)
                {
                    try
                    {
                        if (!File.Exists(inputPath))
                            throw new FileNotFoundException("Original file no longer exists.", inputPath);

                        string outDir = targetFolder ?? Path.GetDirectoryName(inputPath);
                        string baseName = Path.GetFileNameWithoutExtension(inputPath);
                        string outPath = Path.Combine(outDir, baseName + ext);

                        if (string.Equals(Path.GetFullPath(outPath), Path.GetFullPath(inputPath), StringComparison.OrdinalIgnoreCase))
                            outPath = Path.Combine(outDir, baseName + "_converted" + ext);

                        BitmapSource cached;
                        if (!previewCache.TryGetValue(inputPath, out cached))
                            cached = ImageConverterCore.LoadBitmap(inputPath);

                        ImageConverterCore.SaveBitmapAs(cached, outPath, ext, IconSizes, cropToSquare);

                        var fi = new FileInfo(outPath);
                        if (!fi.Exists || fi.Length <= 0)
                            throw new IOException("Generated output file is missing or empty.");

                        previewCache.Remove(inputPath);

                        if (deleteOrig)
                        {
                            FileSystem.DeleteFile(
                                inputPath,
                                UIOption.OnlyErrorDialogs,
                                RecycleOption.SendToRecycleBin
                            );
                            lines.Add(string.Format(lang.ConvertedItemDelete, Path.GetFileName(outPath)));
                        }
                        else
                        {
                            lines.Add(string.Format(lang.ConvertedItemKeep, Path.GetFileName(outPath)));
                        }

                        lastOutputFolder = outDir;
                        okCount++;
                    }
                    catch (Exception ex)
                    {
                        failed.Add(inputPath);
                        lines.Add(string.Format(lang.ErrorPrefix, Path.GetFileName(inputPath), ex.Message, lang.OriginalKept));
                    }
                }
            }
            finally
            {
                Cursor = System.Windows.Forms.Cursors.Default;
            }

            pendingFiles.Clear();
            pendingFiles.AddRange(failed);
            currentIndex = pendingFiles.Count > 0 ? 0 : -1;

            if (okCount > 0)
            {
                openFolderButton.Enabled = true;
                lines.Insert(0, string.Format(
                    deleteOrig ? lang.ConvertedSummaryDelete : lang.ConvertedSummaryKeep,
                    okCount,
                    ext.ToUpperInvariant()
                ));
            }

            statusHasCustomLog = true;
            UpdateControls();
            RefreshPreview();
            statusBox.Text = string.Join("\r\n", lines.ToArray());
        }

        private string BuildConfirmationMessage(List<string> files, string targetFolder, string ext)
        {
            var sb = new StringBuilder();
            bool del = settings.DeleteOriginal;
            if (files.Count == 1)
            {
                string inputPath = files[0];
                string outDir = targetFolder ?? Path.GetDirectoryName(inputPath);
                string baseName = Path.GetFileNameWithoutExtension(inputPath);
                string outPath = Path.Combine(outDir, baseName + ext);
                if (string.Equals(Path.GetFullPath(outPath), Path.GetFullPath(inputPath), StringComparison.OrdinalIgnoreCase))
                    outPath = Path.Combine(outDir, baseName + "_converted" + ext);

                sb.AppendLine(string.Format(del ? lang.ConfirmSingleDelete : lang.ConfirmSingleKeep, ext.ToUpperInvariant()));
                sb.AppendLine();
                sb.AppendLine(lang.ConfirmOriginalLabel + Path.GetFileName(inputPath));
                sb.AppendLine(lang.ConfirmOutputLabel + outPath);
            }
            else
            {
                sb.AppendLine(string.Format(del ? lang.ConfirmMultiDelete : lang.ConfirmMultiKeep, files.Count, ext.ToUpperInvariant()));
                sb.AppendLine();
                int show = Math.Min(5, files.Count);
                for (int i = 0; i < show; i++)
                    sb.AppendLine("- " + Path.GetFileName(files[i]));
                if (files.Count > show)
                    sb.AppendLine(string.Format(lang.ConfirmMore, files.Count - show));
            }
            sb.AppendLine();
            sb.Append(del ? lang.ConfirmRecycleNote : lang.ConfirmKeepNote);
            return sb.ToString();
        }
    }

    public static class ImageConverterCore
    {
        public static void ConvertFile(string inputPath, string outputPath, string ext, int[] iconSizes, bool cropIcoToSquare)
        {
            BitmapSource source = LoadBitmap(inputPath);
            SaveBitmapAs(source, outputPath, ext, iconSizes, cropIcoToSquare);
        }

        public static void SaveBitmapAs(BitmapSource source, string outputPath, string ext, int[] iconSizes, bool cropIcoToSquare)
        {
            string fmt = (ext ?? ".ico").ToLowerInvariant();
            if (fmt == ".ico")
            {
                SaveBitmapToIco(source, outputPath, iconSizes, cropIcoToSquare);
                return;
            }

            BitmapEncoder encoder;
            BitmapSource toEncode = source;

            switch (fmt)
            {
                case ".png":
                    encoder = new PngBitmapEncoder();
                    break;
                case ".jpg":
                case ".jpeg":
                    toEncode = FlattenOnWhite(source);
                    var jpg = new JpegBitmapEncoder();
                    jpg.QualityLevel = 92;
                    encoder = jpg;
                    break;
                case ".bmp":
                    toEncode = FlattenOnWhite(source);
                    encoder = new BmpBitmapEncoder();
                    break;
                case ".tif":
                case ".tiff":
                    encoder = new TiffBitmapEncoder();
                    break;
                case ".gif":
                    encoder = new GifBitmapEncoder();
                    break;
                default:
                    throw new NotSupportedException("Unsupported output format: " + fmt);
            }

            encoder.Frames.Add(BitmapFrame.Create(toEncode));
            using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                encoder.Save(fs);
            }
        }

        private static BitmapSource FlattenOnWhite(BitmapSource source)
        {
            int w = source.PixelWidth;
            int h = source.PixelHeight;
            var visual = new DrawingVisual();
            using (var ctx = visual.RenderOpen())
            {
                ctx.DrawRectangle(System.Windows.Media.Brushes.White, null, new Rect(0, 0, w, h));
                ctx.DrawImage(source, new Rect(0, 0, w, h));
            }
            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(visual);
            rtb.Freeze();
            var bgr = new FormatConvertedBitmap(rtb, PixelFormats.Bgr32, null, 0);
            bgr.Freeze();
            return bgr;
        }

        public static void SaveBitmapToIco(BitmapSource source, string outputPath, int[] sizes, bool cropToSquare)
        {
            var pngFrames = new List<byte[]>(sizes.Length);
            foreach (int size in sizes)
                pngFrames.Add(RenderPreviewPng(source, size, cropToSquare, false));

            using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write((ushort)0);
                bw.Write((ushort)1);
                bw.Write((ushort)sizes.Length);

                int offset = 6 + (16 * sizes.Length);
                for (int i = 0; i < sizes.Length; i++)
                {
                    int s = sizes[i];
                    byte dim = s >= 256 ? (byte)0 : (byte)s;
                    byte[] data = pngFrames[i];
                    bw.Write(dim);
                    bw.Write(dim);
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((ushort)1);
                    bw.Write((ushort)32);
                    bw.Write((uint)data.Length);
                    bw.Write((uint)offset);
                    offset += data.Length;
                }
                for (int i = 0; i < pngFrames.Count; i++)
                    bw.Write(pngFrames[i]);
            }
        }

        public static BitmapSource LoadBitmap(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var decoder = BitmapDecoder.Create(
                    stream,
                    BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad
                );

                BitmapFrame bestFrame = decoder.Frames[0];
                if (decoder.Frames.Count > 1 && string.Equals(Path.GetExtension(path), ".ico", StringComparison.OrdinalIgnoreCase))
                {
                    int bestArea = bestFrame.PixelWidth * bestFrame.PixelHeight;
                    for (int i = 1; i < decoder.Frames.Count; i++)
                    {
                        var f = decoder.Frames[i];
                        int area = f.PixelWidth * f.PixelHeight;
                        if (area > bestArea)
                        {
                            bestFrame = f;
                            bestArea = area;
                        }
                    }
                }

                BitmapSource result = ApplyExifOrientation(bestFrame);
                if (result.Format != PixelFormats.Pbgra32)
                {
                    var converted = new FormatConvertedBitmap(result, PixelFormats.Pbgra32, null, 0);
                    converted.Freeze();
                    result = converted;
                }
                else
                {
                    result.Freeze();
                }

                return result;
            }
        }

        private static BitmapSource ApplyExifOrientation(BitmapFrame frame)
        {
            try
            {
                var meta = frame.Metadata as BitmapMetadata;
                if (meta != null && meta.ContainsQuery("/app1/ifd/{ushort=274}"))
                {
                    object val = meta.GetQuery("/app1/ifd/{ushort=274}");
                    if (val is ushort)
                    {
                        ushort orientation = (ushort)val;
                        Transform transform = null;
                        switch (orientation)
                        {
                            case 2: transform = new ScaleTransform(-1, 1); break;
                            case 3: transform = new RotateTransform(180); break;
                            case 4: transform = new ScaleTransform(1, -1); break;
                            case 5:
                                var g5 = new TransformGroup();
                                g5.Children.Add(new RotateTransform(90));
                                g5.Children.Add(new ScaleTransform(-1, 1));
                                transform = g5;
                                break;
                            case 6: transform = new RotateTransform(90); break;
                            case 7:
                                var g7 = new TransformGroup();
                                g7.Children.Add(new RotateTransform(90));
                                g7.Children.Add(new ScaleTransform(1, -1));
                                transform = g7;
                                break;
                            case 8: transform = new RotateTransform(270); break;
                        }

                        if (transform != null)
                        {
                            var tb = new TransformedBitmap(frame, transform);
                            tb.Freeze();
                            return tb;
                        }
                    }
                }
            }
            catch { }
            return frame;
        }

        public static byte[] RenderPreviewPng(BitmapSource source, int targetSize, bool cropToSquare, bool flattenWhite)
        {
            int srcW = source.PixelWidth;
            int srcH = source.PixelHeight;
            if (srcW <= 0 || srcH <= 0)
                throw new InvalidOperationException("Invalid image dimensions.");

            var visual = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);

            using (var ctx = visual.RenderOpen())
            {
                if (cropToSquare)
                {
                    double scale = Math.Max((double)targetSize / srcW, (double)targetSize / srcH);
                    double drawW = srcW * scale;
                    double drawH = srcH * scale;
                    double x = (targetSize - drawW) / 2.0;
                    double y = (targetSize - drawH) / 2.0;
                    ctx.PushClip(new RectangleGeometry(new Rect(0, 0, targetSize, targetSize)));
                    if (flattenWhite)
                        ctx.DrawRectangle(System.Windows.Media.Brushes.White, null, new Rect(0, 0, targetSize, targetSize));
                    ctx.DrawImage(source, new Rect(x, y, drawW, drawH));
                    ctx.Pop();
                }
                else
                {
                    double scale = Math.Min((double)targetSize / srcW, (double)targetSize / srcH);
                    double drawW = srcW * scale;
                    double drawH = srcH * scale;
                    double x = (targetSize - drawW) / 2.0;
                    double y = (targetSize - drawH) / 2.0;
                    if (flattenWhite)
                        ctx.DrawRectangle(System.Windows.Media.Brushes.White, null, new Rect(x, y, drawW, drawH));
                    ctx.DrawImage(source, new Rect(x, y, drawW, drawH));
                }
            }

            var rtb = new RenderTargetBitmap(targetSize, targetSize, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(visual);
            rtb.Freeze();

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));

            using (var ms = new MemoryStream())
            {
                encoder.Save(ms);
                return ms.ToArray();
            }
        }
    }
}
