using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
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

        internal static void ApplyTitleBar(IntPtr handle, bool dark)
        {
            if (handle == IntPtr.Zero) return;
            try
            {
                int v = dark ? 1 : 0;
                if (DwmSetWindowAttribute(handle, 20, ref v, sizeof(int)) != 0)
                    DwmSetWindowAttribute(handle, 19, ref v, sizeof(int));
            }
            catch { }
        }

        internal static void ApplyScrollbar(IntPtr handle, bool dark)
        {
            if (handle == IntPtr.Zero) return;
            try { SetWindowTheme(handle, dark ? "DarkMode_Explorer" : "Explorer", null); } catch { }
        }
    }

    internal class ThemedButton : Button
    {
        public bool DarkModeEnabled;
        public bool IsAccent;
        private bool hovered;

        public ThemedButton()
        {
            DoubleBuffered = true;
            FlatStyle = FlatStyle.Flat;
            UseVisualStyleBackColor = false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            if (IsAccent) Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            if (IsAccent) Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            if (IsAccent && Enabled)
            {
                var bg = DarkModeEnabled
                    ? (hovered ? System.Drawing.Color.FromArgb(48, 118, 210) : System.Drawing.Color.FromArgb(37, 99, 185))
                    : (hovered ? System.Drawing.Color.FromArgb(0, 92, 174) : System.Drawing.Color.FromArgb(0, 103, 192));
                var border = DarkModeEnabled
                    ? System.Drawing.Color.FromArgb(72, 140, 230)
                    : System.Drawing.Color.FromArgb(0, 84, 160);

                pevent.Graphics.Clear(bg);
                using (var pen = new System.Drawing.Pen(border))
                    pevent.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                TextRenderer.DrawText(
                    pevent.Graphics, Text, Font, ClientRectangle, System.Drawing.Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                return;
            }

            if (!Enabled)
            {
                var bg = DarkModeEnabled ? System.Drawing.Color.FromArgb(38, 38, 42) : System.Drawing.Color.FromArgb(240, 240, 240);
                var border = DarkModeEnabled ? System.Drawing.Color.FromArgb(62, 62, 70) : System.Drawing.Color.FromArgb(204, 204, 204);
                var fg = DarkModeEnabled ? System.Drawing.Color.FromArgb(124, 124, 134) : System.Drawing.Color.FromArgb(148, 148, 148);
                pevent.Graphics.Clear(bg);
                using (var pen = new System.Drawing.Pen(border))
                    pevent.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                TextRenderer.DrawText(
                    pevent.Graphics, Text, Font, ClientRectangle, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                return;
            }

            base.OnPaint(pevent);
        }
    }

    // Crisp vector Windows-style settings gear button (zero font/image dependency)
    internal class GearButton : Button
    {
        public bool DarkModeEnabled;
        public bool MenuOpen;
        private bool hovered;

        public GearButton()
        {
            DoubleBuffered = true;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            TabStop = false;
            Cursor = System.Windows.Forms.Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            System.Drawing.Color bg = DarkModeEnabled
                ? ((hovered || MenuOpen) ? System.Drawing.Color.FromArgb(52, 52, 60) : System.Drawing.Color.FromArgb(22, 22, 25))
                : ((hovered || MenuOpen) ? System.Drawing.Color.FromArgb(224, 228, 234) : System.Drawing.Color.FromArgb(242, 244, 247));
            System.Drawing.Color iconCol = DarkModeEnabled
                ? System.Drawing.Color.FromArgb(220, 220, 228)
                : System.Drawing.Color.FromArgb(52, 56, 64);

            g.Clear(bg);
            if (hovered || MenuOpen)
            {
                var borderCol = DarkModeEnabled ? System.Drawing.Color.FromArgb(74, 74, 86) : System.Drawing.Color.FromArgb(190, 196, 206);
                using (var bp = new System.Drawing.Pen(borderCol))
                    g.DrawRectangle(bp, 0, 0, Width - 1, Height - 1);
            }

            float cx = Width / 2f;
            float cy = Height / 2f;
            using (var pen = new System.Drawing.Pen(iconCol, 1.8f))
            {
                // 8 gear teeth
                for (int i = 0; i < 8; i++)
                {
                    double ang = i * Math.PI / 4.0;
                    float x1 = cx + (float)(Math.Cos(ang) * 5.6);
                    float y1 = cy + (float)(Math.Sin(ang) * 5.6);
                    float x2 = cx + (float)(Math.Cos(ang) * 8.1);
                    float y2 = cy + (float)(Math.Sin(ang) * 8.1);
                    g.DrawLine(pen, x1, y1, x2, y2);
                }
            }
            using (var ringPen = new System.Drawing.Pen(iconCol, 1.9f))
            {
                g.DrawEllipse(ringPen, cx - 5.2f, cy - 5.2f, 10.4f, 10.4f);
            }
            using (var holeBrush = new SolidBrush(bg))
            {
                g.FillEllipse(holeBrush, cx - 2.6f, cy - 2.6f, 5.2f, 5.2f);
            }
        }
    }

    internal class DarkMenuColorTable : ProfessionalColorTable
    {
        private readonly System.Drawing.Color bg = System.Drawing.Color.FromArgb(36, 36, 40);
        private readonly System.Drawing.Color hover = System.Drawing.Color.FromArgb(56, 86, 122);
        private readonly System.Drawing.Color border = System.Drawing.Color.FromArgb(72, 72, 82);
        private readonly System.Drawing.Color sep = System.Drawing.Color.FromArgb(62, 62, 70);

        public override System.Drawing.Color ToolStripDropDownBackground { get { return bg; } }
        public override System.Drawing.Color ImageMarginGradientBegin { get { return bg; } }
        public override System.Drawing.Color ImageMarginGradientMiddle { get { return bg; } }
        public override System.Drawing.Color ImageMarginGradientEnd { get { return bg; } }
        public override System.Drawing.Color MenuBorder { get { return border; } }
        public override System.Drawing.Color MenuItemBorder { get { return hover; } }
        public override System.Drawing.Color MenuItemSelected { get { return hover; } }
        public override System.Drawing.Color MenuItemSelectedGradientBegin { get { return hover; } }
        public override System.Drawing.Color MenuItemSelectedGradientEnd { get { return hover; } }
        public override System.Drawing.Color SeparatorDark { get { return sep; } }
        public override System.Drawing.Color SeparatorLight { get { return sep; } }
        public override System.Drawing.Color CheckBackground { get { return System.Drawing.Color.FromArgb(48, 48, 56); } }
        public override System.Drawing.Color CheckSelectedBackground { get { return System.Drawing.Color.FromArgb(66, 98, 138); } }
    }

    internal class ThemedMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly bool dark;
        public ThemedMenuRenderer(bool dark)
            : base(dark ? (ProfessionalColorTable)new DarkMenuColorTable() : new ProfessionalColorTable())
        {
            this.dark = dark;
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (dark)
                e.TextColor = e.Item.Enabled ? System.Drawing.Color.FromArgb(234, 234, 238) : System.Drawing.Color.FromArgb(124, 124, 134);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            if (dark)
                e.ArrowColor = System.Drawing.Color.FromArgb(200, 200, 210);
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            if (!dark) { base.OnRenderItemCheck(e); return; }
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = e.ImageRectangle;
            using (var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(122, 180, 255), 1.8f))
            {
                g.DrawLine(pen, r.Left + 3, r.Top + r.Height / 2f, r.Left + r.Width / 2f - 1, r.Bottom - 4);
                g.DrawLine(pen, r.Left + r.Width / 2f - 1, r.Bottom - 4, r.Right - 3, r.Top + 4);
            }
        }
    }

    internal class ThemedComboBox : ComboBox
    {
        private const int WM_PAINT = 0x000F;
        private bool darkMode;

        // Keep DrawMode and FlatStyle constant so switching Light <-> Dark never recreates the native HWND.
        public bool DarkModeEnabled
        {
            get { return darkMode; }
            set
            {
                if (darkMode == value) return;
                darkMode = value;
                BackColor = darkMode ? System.Drawing.Color.FromArgb(36, 36, 40) : System.Drawing.Color.White;
                ForeColor = darkMode ? System.Drawing.Color.FromArgb(232, 232, 236) : System.Drawing.Color.FromArgb(28, 28, 32);
                ApplyPopupTheme();
            }
        }

        public ThemedComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
            ItemHeight = 18;
            BackColor = System.Drawing.Color.White;
            ForeColor = System.Drawing.Color.FromArgb(28, 28, 32);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyPopupTheme();
        }

        private void ApplyPopupTheme()
        {
            if (!IsHandleCreated) return;
            try { Program.SetWindowTheme(Handle, darkMode ? "DarkMode_CFD" : "Explorer", null); } catch { }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool editBox = (e.State & DrawItemState.ComboBoxEdit) != 0;

            System.Drawing.Color bg, fg;
            if (darkMode)
            {
                bg = editBox
                    ? (Enabled ? System.Drawing.Color.FromArgb(36, 36, 40) : System.Drawing.Color.FromArgb(32, 32, 36))
                    : (selected ? System.Drawing.Color.FromArgb(52, 84, 122) : System.Drawing.Color.FromArgb(36, 36, 40));
                fg = Enabled ? System.Drawing.Color.FromArgb(232, 232, 236) : System.Drawing.Color.FromArgb(124, 124, 134);
            }
            else
            {
                bg = editBox
                    ? (Enabled ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(245, 245, 245))
                    : (selected ? System.Drawing.Color.FromArgb(0, 120, 215) : System.Drawing.Color.White);
                fg = editBox
                    ? (Enabled ? System.Drawing.Color.FromArgb(28, 28, 32) : System.Drawing.Color.FromArgb(148, 148, 148))
                    : (selected ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(28, 28, 32));
            }

            using (var brush = new SolidBrush(bg))
                e.Graphics.FillRectangle(brush, e.Bounds);

            var textRect = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 6), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, textRect, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT)
            {
                using (var g = Graphics.FromHwnd(Handle))
                {
                    System.Drawing.Color borderCol, bgCol, btnCol, arrowCol, disFg;
                    if (darkMode)
                    {
                        borderCol = Focused ? System.Drawing.Color.FromArgb(88, 156, 240)
                            : (Enabled ? System.Drawing.Color.FromArgb(74, 74, 84) : System.Drawing.Color.FromArgb(58, 58, 66));
                        bgCol = Enabled ? System.Drawing.Color.FromArgb(36, 36, 40) : System.Drawing.Color.FromArgb(32, 32, 36);
                        btnCol = Enabled ? System.Drawing.Color.FromArgb(46, 46, 52) : System.Drawing.Color.FromArgb(38, 38, 42);
                        arrowCol = Enabled ? System.Drawing.Color.FromArgb(210, 210, 218) : System.Drawing.Color.FromArgb(100, 100, 110);
                        disFg = System.Drawing.Color.FromArgb(124, 124, 134);
                    }
                    else
                    {
                        borderCol = Focused ? System.Drawing.Color.FromArgb(0, 120, 215)
                            : (Enabled ? System.Drawing.Color.FromArgb(173, 173, 173) : System.Drawing.Color.FromArgb(204, 204, 204));
                        bgCol = Enabled ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(245, 245, 245);
                        btnCol = Enabled ? System.Drawing.Color.FromArgb(240, 240, 240) : System.Drawing.Color.FromArgb(242, 242, 242);
                        arrowCol = Enabled ? System.Drawing.Color.FromArgb(56, 56, 62) : System.Drawing.Color.FromArgb(160, 160, 160);
                        disFg = System.Drawing.Color.FromArgb(148, 148, 148);
                    }

                    int btnWidth = SystemInformation.VerticalScrollBarWidth;
                    var btnRect = new Rectangle(Width - btnWidth - 1, 1, btnWidth, Height - 2);

                    if (!Enabled)
                    {
                        using (var bgBrush = new SolidBrush(bgCol))
                            g.FillRectangle(bgBrush, 1, 1, Width - btnWidth - 2, Height - 2);
                        string txt = SelectedIndex >= 0 ? Items[SelectedIndex].ToString() : "";
                        var txtRect = new Rectangle(6, 1, Math.Max(0, Width - btnWidth - 10), Height - 2);
                        TextRenderer.DrawText(g, txt, Font, txtRect, disFg,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                    }

                    using (var btnBrush = new SolidBrush(btnCol))
                        g.FillRectangle(btnBrush, btnRect);
                    using (var innerPen = new System.Drawing.Pen(bgCol))
                        g.DrawRectangle(innerPen, 1, 1, Width - btnWidth - 3, Height - 3);
                    using (var borderPen = new System.Drawing.Pen(borderCol))
                        g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

                    int cx = btnRect.Left + (btnRect.Width / 2);
                    int cy = btnRect.Top + (btnRect.Height / 2);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var arrowPen = new System.Drawing.Pen(arrowCol, 1.5f))
                    {
                        g.DrawLine(arrowPen, cx - 4, cy - 2, cx, cy + 2);
                        g.DrawLine(arrowPen, cx, cy + 2, cx + 4, cy - 2);
                    }
                }
            }
        }
    }

    internal class QueueItem
    {
        public string Key;
        public string FilePath;
        public string DisplayName;
        public long SourceBytes;
        public int PixelWidth;
        public int PixelHeight;
        public BitmapSource Bitmap;
    }

    public class Strings
    {
        public string Code, DisplayName, EmptyHint, NoImage, Add, Remove, Clear;
        public string FormatLabel, QualityLabel, MaxSizeLabel, Original;
        public string OpenFolder, ConvertDelete, ConvertDeleteCount, ConvertKeep, ConvertKeepCount;
        public string Ready, QueueCount, QueueCleared, OpenLocationMenu, RemoveMenu, FolderPickerDesc;
        public string ConfirmTitle, ConfirmSingleDelete, ConfirmMultiDelete, ConfirmSingleKeep, ConfirmMultiKeep;
        public string ConfirmSource, ConfirmOutput, ConfirmMore, ConfirmRecycleNote, ConfirmKeepNote;
        public string DoneSummary, DoneWithErrors, SelectTitle, FilterImages, FilterAll;
        public string SettingsTip, ThemeLabel, Light, Dark, LanguageLabel, IcoModeLabel, IcoFit, IcoCrop, IcoFavicon;
        public string SaveToLabel, SameFolder, CustomFolder, DeleteCheck, Uninstall, UninstallBody;
    }

    public static class Localization
    {
        private static readonly Strings[] All = new Strings[]
        {
            new Strings
            {
                Code = "en", DisplayName = "English",
                EmptyHint = "Drop images here, click Add, or Ctrl+V", NoImage = "No image",
                Add = "Add...", Remove = "Remove", Clear = "Clear",
                FormatLabel = "Format", QualityLabel = "Quality", MaxSizeLabel = "Max", Original = "Original",
                OpenFolder = "Open Folder",
                ConvertDelete = "Convert && Delete", ConvertDeleteCount = "Convert && Delete ({0})",
                ConvertKeep = "Convert", ConvertKeepCount = "Convert ({0})",
                Ready = "Ready", QueueCount = "{0} queued", QueueCleared = "Cleared",
                OpenLocationMenu = "Open file location", RemoveMenu = "Remove",
                FolderPickerDesc = "Choose output folder", ConfirmTitle = "Confirm",
                ConfirmSingleDelete = "Convert to {0} and move original to Recycle Bin?",
                ConfirmMultiDelete = "Convert {0} images to {1} and move originals to Recycle Bin?",
                ConfirmSingleKeep = "Convert this image to {0}?", ConfirmMultiKeep = "Convert {0} images to {1}?",
                ConfirmSource = "Source: ", ConfirmOutput = "Output: ", ConfirmMore = "...and {0} more",
                ConfirmRecycleNote = "Originals are moved to Recycle Bin only after success.",
                ConfirmKeepNote = "Original files will be kept.",
                DoneSummary = "Done: {0} -> {1} ({2} -> {3})", DoneWithErrors = "{0} done, {1} failed",
                SelectTitle = "Select Image(s)", FilterImages = "Image Files", FilterAll = "All Files",
                SettingsTip = "Settings", ThemeLabel = "Theme", Light = "Light", Dark = "Dark", LanguageLabel = "Language",
                IcoModeLabel = "ICO mode", IcoFit = "Fit (16-256 px)", IcoCrop = "Crop (16-256 px)", IcoFavicon = "Favicon (16-48 px)",
                SaveToLabel = "Output folder", SameFolder = "Same folder", CustomFolder = "Selected folder...",
                DeleteCheck = "Delete original (Recycle Bin)", Uninstall = "Uninstall ImgCon",
                UninstallBody = "Uninstall ImgCon?\r\n\r\nRemoves saved settings and deletes:\r\n{0}"
            },
            new Strings
            {
                Code = "es", DisplayName = "Espa\u00F1ol",
                EmptyHint = "Arrastra aqu\u00ED, A\u00F1adir o Ctrl+V", NoImage = "Sin imagen",
                Add = "A\u00F1adir...", Remove = "Quitar", Clear = "Limpiar",
                FormatLabel = "Formato", QualityLabel = "Calidad", MaxSizeLabel = "M\u00E1x", Original = "Original",
                OpenFolder = "Carpeta",
                ConvertDelete = "Convertir y borrar", ConvertDeleteCount = "Convertir y borrar ({0})",
                ConvertKeep = "Convertir", ConvertKeepCount = "Convertir ({0})",
                Ready = "Listo", QueueCount = "{0} en cola", QueueCleared = "Borrado",
                OpenLocationMenu = "Abrir ubicaci\u00F3n", RemoveMenu = "Quitar",
                FolderPickerDesc = "Elegir carpeta", ConfirmTitle = "Confirmar",
                ConfirmSingleDelete = "\u00BFConvertir a {0} y mover el original a la Papelera?",
                ConfirmMultiDelete = "\u00BFConvertir {0} im\u00E1genes a {1} y mover originales a la Papelera?",
                ConfirmSingleKeep = "\u00BFConvertir a {0}?", ConfirmMultiKeep = "\u00BFConvertir {0} im\u00E1genes a {1}?",
                ConfirmSource = "Origen: ", ConfirmOutput = "Salida: ", ConfirmMore = "...y {0} m\u00E1s",
                ConfirmRecycleNote = "Los originales van a la Papelera solo tras el \u00E9xito.",
                ConfirmKeepNote = "Se conservar\u00E1n los originales.",
                DoneSummary = "Listo: {0} -> {1} ({2} -> {3})", DoneWithErrors = "{0} ok, {1} fallidas",
                SelectTitle = "Seleccionar im\u00E1genes", FilterImages = "Im\u00E1genes", FilterAll = "Todos",
                SettingsTip = "Ajustes", ThemeLabel = "Tema", Light = "Claro", Dark = "Oscuro", LanguageLabel = "Idioma",
                IcoModeLabel = "Modo ICO", IcoFit = "Ajustar (16-256)", IcoCrop = "Recortar (16-256)", IcoFavicon = "Favicon (16-48)",
                SaveToLabel = "Carpeta salida", SameFolder = "Misma carpeta", CustomFolder = "Carpeta elegida...",
                DeleteCheck = "Borrar original (Papelera)", Uninstall = "Desinstalar ImgCon",
                UninstallBody = "\u00BFDesinstalar ImgCon?\r\n\r\nBorra ajustes y elimina:\r\n{0}"
            },
            new Strings
            {
                Code = "fr", DisplayName = "Fran\u00E7ais",
                EmptyHint = "D\u00E9posez ici, Ajouter ou Ctrl+V", NoImage = "Aucune image",
                Add = "Ajouter...", Remove = "Retirer", Clear = "Effacer",
                FormatLabel = "Format", QualityLabel = "Qualit\u00E9", MaxSizeLabel = "Max", Original = "Originale",
                OpenFolder = "Dossier",
                ConvertDelete = "Convertir && suppr.", ConvertDeleteCount = "Convertir && suppr. ({0})",
                ConvertKeep = "Convertir", ConvertKeepCount = "Convertir ({0})",
                Ready = "Pr\u00EAt", QueueCount = "{0} en file", QueueCleared = "Effac\u00E9",
                OpenLocationMenu = "Ouvrir l'emplacement", RemoveMenu = "Retirer",
                FolderPickerDesc = "Choisir le dossier", ConfirmTitle = "Confirmer",
                ConfirmSingleDelete = "Convertir en {0} et envoyer l'original \u00E0 la Corbeille ?",
                ConfirmMultiDelete = "Convertir {0} images en {1} et envoyer les originaux \u00E0 la Corbeille ?",
                ConfirmSingleKeep = "Convertir en {0} ?", ConfirmMultiKeep = "Convertir {0} images en {1} ?",
                ConfirmSource = "Source : ", ConfirmOutput = "Sortie : ", ConfirmMore = "...et {0} autres",
                ConfirmRecycleNote = "Les originaux vont \u00E0 la Corbeille apr\u00E8s r\u00E9ussite uniquement.",
                ConfirmKeepNote = "Les originaux seront conserv\u00E9s.",
                DoneSummary = "Termin\u00E9 : {0} -> {1} ({2} -> {3})", DoneWithErrors = "{0} ok, {1} \u00E9checs",
                SelectTitle = "Choisir des images", FilterImages = "Images", FilterAll = "Tous",
                SettingsTip = "Param\u00E8tres", ThemeLabel = "Th\u00E8me", Light = "Clair", Dark = "Sombre", LanguageLabel = "Langue",
                IcoModeLabel = "Mode ICO", IcoFit = "Ajuster (16-256)", IcoCrop = "Recadrer (16-256)", IcoFavicon = "Favicon (16-48)",
                SaveToLabel = "Dossier sortie", SameFolder = "M\u00EAme dossier", CustomFolder = "Dossier choisi...",
                DeleteCheck = "Supprimer l'original (Corbeille)", Uninstall = "D\u00E9sinstaller ImgCon",
                UninstallBody = "D\u00E9sinstaller ImgCon ?\r\n\r\nSupprime les param\u00E8tres et efface :\r\n{0}"
            },
            new Strings
            {
                Code = "de", DisplayName = "Deutsch",
                EmptyHint = "Bilder ablegen, Hinzuf\u00FCgen oder Strg+V", NoImage = "Kein Bild",
                Add = "Hinzuf\u00FCgen...", Remove = "Entfernen", Clear = "Leeren",
                FormatLabel = "Format", QualityLabel = "Qual.", MaxSizeLabel = "Max", Original = "Original",
                OpenFolder = "Ordner",
                ConvertDelete = "Konvert. && l\u00F6schen", ConvertDeleteCount = "Konvert. && l\u00F6schen ({0})",
                ConvertKeep = "Konvertieren", ConvertKeepCount = "Konvertieren ({0})",
                Ready = "Bereit", QueueCount = "{0} in Liste", QueueCleared = "Geleert",
                OpenLocationMenu = "Speicherort \u00F6ffnen", RemoveMenu = "Entfernen",
                FolderPickerDesc = "Ordner w\u00E4hlen", ConfirmTitle = "Best\u00E4tigen",
                ConfirmSingleDelete = "In {0} konvertieren und Original in Papierkorb?",
                ConfirmMultiDelete = "{0} Bilder in {1} konvertieren und Originale in Papierkorb?",
                ConfirmSingleKeep = "In {0} konvertieren?", ConfirmMultiKeep = "{0} Bilder in {1} konvertieren?",
                ConfirmSource = "Quelle:  ", ConfirmOutput = "Ausgabe: ", ConfirmMore = "...und {0} weitere",
                ConfirmRecycleNote = "Originale wandern erst nach Erfolg in den Papierkorb.",
                ConfirmKeepNote = "Originale bleiben erhalten.",
                DoneSummary = "Fertig: {0} -> {1} ({2} -> {3})", DoneWithErrors = "{0} ok, {1} Fehler",
                SelectTitle = "Bilder w\u00E4hlen", FilterImages = "Bilder", FilterAll = "Alle",
                SettingsTip = "Einstellungen", ThemeLabel = "Design", Light = "Hell", Dark = "Dunkel", LanguageLabel = "Sprache",
                IcoModeLabel = "ICO-Modus", IcoFit = "Einpassen (16-256)", IcoCrop = "Zuschneiden (16-256)", IcoFavicon = "Favicon (16-48)",
                SaveToLabel = "Ausgabeordner", SameFolder = "Gleicher Ordner", CustomFolder = "Ordner w\u00E4hlen...",
                DeleteCheck = "Original l\u00F6schen (Papierkorb)", Uninstall = "ImgCon deinstallieren",
                UninstallBody = "ImgCon deinstallieren?\r\n\r\nL\u00F6scht Einstellungen und entfernt:\r\n{0}"
            },
            new Strings
            {
                Code = "pt", DisplayName = "Portugu\u00EAs",
                EmptyHint = "Solte aqui, Adicionar ou Ctrl+V", NoImage = "Sem imagem",
                Add = "Adicionar...", Remove = "Remover", Clear = "Limpar",
                FormatLabel = "Formato", QualityLabel = "Qualid.", MaxSizeLabel = "M\u00E1x", Original = "Original",
                OpenFolder = "Pasta",
                ConvertDelete = "Converter && excluir", ConvertDeleteCount = "Converter && excluir ({0})",
                ConvertKeep = "Converter", ConvertKeepCount = "Converter ({0})",
                Ready = "Pronto", QueueCount = "{0} na fila", QueueCleared = "Limpo",
                OpenLocationMenu = "Abrir local", RemoveMenu = "Remover",
                FolderPickerDesc = "Escolha a pasta", ConfirmTitle = "Confirmar",
                ConfirmSingleDelete = "Converter para {0} e mover original para a Lixeira?",
                ConfirmMultiDelete = "Converter {0} imagens para {1} e mover originais para a Lixeira?",
                ConfirmSingleKeep = "Converter para {0}?", ConfirmMultiKeep = "Converter {0} imagens para {1}?",
                ConfirmSource = "Origem: ", ConfirmOutput = "Sa\u00EDda:  ", ConfirmMore = "...e mais {0}",
                ConfirmRecycleNote = "Originais v\u00E3o para a Lixeira ap\u00F3s sucesso.",
                ConfirmKeepNote = "Os originais ser\u00E3o mantidos.",
                DoneSummary = "Pronto: {0} -> {1} ({2} -> {3})", DoneWithErrors = "{0} ok, {1} falhas",
                SelectTitle = "Selecionar imagens", FilterImages = "Imagens", FilterAll = "Todos",
                SettingsTip = "Configura\u00E7\u00F5es", ThemeLabel = "Tema", Light = "Claro", Dark = "Escuro", LanguageLabel = "Idioma",
                IcoModeLabel = "Modo ICO", IcoFit = "Ajustar (16-256)", IcoCrop = "Cortar (16-256)", IcoFavicon = "Favicon (16-48)",
                SaveToLabel = "Pasta sa\u00EDda", SameFolder = "Mesma pasta", CustomFolder = "Escolher pasta...",
                DeleteCheck = "Excluir original (Lixeira)", Uninstall = "Desinstalar ImgCon",
                UninstallBody = "Desinstalar ImgCon?\r\n\r\nRemove configura\u00E7\u00F5es e exclui:\r\n{0}"
            },
            new Strings
            {
                Code = "it", DisplayName = "Italiano",
                EmptyHint = "Trascina qui, Aggiungi o Ctrl+V", NoImage = "Nessuna immagine",
                Add = "Aggiungi...", Remove = "Rimuovi", Clear = "Pulisci",
                FormatLabel = "Formato", QualityLabel = "Qualit\u00E0", MaxSizeLabel = "Max", Original = "Originale",
                OpenFolder = "Cartella",
                ConvertDelete = "Converti && elimina", ConvertDeleteCount = "Converti && elimina ({0})",
                ConvertKeep = "Converti", ConvertKeepCount = "Converti ({0})",
                Ready = "Pronto", QueueCount = "{0} in coda", QueueCleared = "Svuotato",
                OpenLocationMenu = "Apri percorso", RemoveMenu = "Rimuovi",
                FolderPickerDesc = "Scegli cartella", ConfirmTitle = "Conferma",
                ConfirmSingleDelete = "Convertire in {0} e spostare l'originale nel Cestino?",
                ConfirmMultiDelete = "Convertire {0} immagini in {1} e spostare gli originali nel Cestino?",
                ConfirmSingleKeep = "Convertire in {0}?", ConfirmMultiKeep = "Convertire {0} immagini in {1}?",
                ConfirmSource = "Origine: ", ConfirmOutput = "Output:  ", ConfirmMore = "...e altre {0}",
                ConfirmRecycleNote = "Gli originali vanno nel Cestino solo dopo il successo.",
                ConfirmKeepNote = "Gli originali saranno mantenuti.",
                DoneSummary = "Fatto: {0} -> {1} ({2} -> {3})", DoneWithErrors = "{0} ok, {1} errori",
                SelectTitle = "Seleziona immagini", FilterImages = "Immagini", FilterAll = "Tutti",
                SettingsTip = "Impostazioni", ThemeLabel = "Tema", Light = "Chiaro", Dark = "Scuro", LanguageLabel = "Lingua",
                IcoModeLabel = "Modo ICO", IcoFit = "Adatta (16-256)", IcoCrop = "Ritaglia (16-256)", IcoFavicon = "Favicon (16-48)",
                SaveToLabel = "Cartella uscita", SameFolder = "Stessa cartella", CustomFolder = "Scegli cartella...",
                DeleteCheck = "Elimina originale (Cestino)", Uninstall = "Disinstalla ImgCon",
                UninstallBody = "Disinstallare ImgCon?\r\n\r\nRimuove le impostazioni ed elimina:\r\n{0}"
            },
            new Strings
            {
                Code = "zh", DisplayName = "\u4E2D\u6587 (\u7B80\u4F53)",
                EmptyHint = "\u62D6\u5165\u56FE\u7247\u3001\u6DFB\u52A0\u6216 Ctrl+V", NoImage = "\u65E0\u56FE\u7247",
                Add = "\u6DFB\u52A0...", Remove = "\u79FB\u9664", Clear = "\u6E05\u7A7A",
                FormatLabel = "\u683C\u5F0F", QualityLabel = "\u8D28\u91CF", MaxSizeLabel = "\u6700\u5927", Original = "\u539F\u5C3A\u5BF8",
                OpenFolder = "\u6587\u4EF6\u5939",
                ConvertDelete = "\u8F6C\u6362\u5E76\u5220\u9664", ConvertDeleteCount = "\u8F6C\u6362\u5E76\u5220\u9664 ({0})",
                ConvertKeep = "\u8F6C\u6362", ConvertKeepCount = "\u8F6C\u6362 ({0})",
                Ready = "\u5C31\u7EEA", QueueCount = "\u5DF2\u6DFB\u52A0 {0} \u5F20", QueueCleared = "\u5DF2\u6E05\u7A7A",
                OpenLocationMenu = "\u6253\u5F00\u4F4D\u7F6E", RemoveMenu = "\u79FB\u9664",
                FolderPickerDesc = "\u9009\u62E9\u6587\u4EF6\u5939", ConfirmTitle = "\u786E\u8BA4",
                ConfirmSingleDelete = "\u8F6C\u6362\u4E3A {0} \u5E76\u79FB\u5165\u56DE\u6536\u7AD9\uFF1F",
                ConfirmMultiDelete = "\u5C06 {0} \u5F20\u8F6C\u6362\u4E3A {1} \u5E76\u79FB\u5165\u56DE\u6536\u7AD9\uFF1F",
                ConfirmSingleKeep = "\u8F6C\u6362\u4E3A {0}\uFF1F", ConfirmMultiKeep = "\u5C06 {0} \u5F20\u8F6C\u6362\u4E3A {1}\uFF1F",
                ConfirmSource = "\u6E90: ", ConfirmOutput = "\u8F93\u51FA: ", ConfirmMore = "...\u53E6\u6709 {0} \u5F20",
                ConfirmRecycleNote = "\u4EC5\u5728\u6210\u529F\u540E\u79FB\u5165\u56DE\u6536\u7AD9\u3002",
                ConfirmKeepNote = "\u4FDD\u7559\u539F\u56FE\u3002",
                DoneSummary = "\u5B8C\u6210: {0} -> {1} ({2} -> {3})", DoneWithErrors = "{0} \u6210\u529F, {1} \u5931\u8D25",
                SelectTitle = "\u9009\u62E9\u56FE\u7247", FilterImages = "\u56FE\u7247", FilterAll = "\u6240\u6709",
                SettingsTip = "\u8BBE\u7F6E", ThemeLabel = "\u4E3B\u9898", Light = "\u6D45\u8272", Dark = "\u6DF1\u8272", LanguageLabel = "\u8BED\u8A00",
                IcoModeLabel = "ICO \u6A21\u5F0F", IcoFit = "\u9002\u5E94 (16-256)", IcoCrop = "\u88C1\u526A (16-256)", IcoFavicon = "Favicon (16-48)",
                SaveToLabel = "\u8F93\u51FA\u6587\u4EF6\u5939", SameFolder = "\u540C\u76EE\u5F55", CustomFolder = "\u9009\u62E9\u6587\u4EF6\u5939...",
                DeleteCheck = "\u5220\u9664\u539F\u56FE (\u56DE\u6536\u7AD9)", Uninstall = "\u5378\u8F7D ImgCon",
                UninstallBody = "\u5378\u8F7D ImgCon\uFF1F\r\n\r\n\u5220\u9664\u8BBE\u7F6E\u5E76\u79FB\u9664:\r\n{0}"
            },
            new Strings
            {
                Code = "ja", DisplayName = "\u65E5\u672C\u8A9E",
                EmptyHint = "\u30C9\u30ED\u30C3\u30D7\u3001\u8FFD\u52A0\u3001\u307E\u305F\u306F Ctrl+V", NoImage = "\u753B\u50CF\u306A\u3057",
                Add = "\u8FFD\u52A0...", Remove = "\u524A\u9664", Clear = "\u30AF\u30EA\u30A2",
                FormatLabel = "\u5F62\u5F0F", QualityLabel = "\u54C1\u8CEA", MaxSizeLabel = "\u6700\u5927", Original = "\u5143\u30B5\u30A4\u30BA",
                OpenFolder = "\u30D5\u30A9\u30EB\u30C0",
                ConvertDelete = "\u5909\u63DB\u3057\u3066\u524A\u9664", ConvertDeleteCount = "\u5909\u63DB\u3057\u3066\u524A\u9664 ({0})",
                ConvertKeep = "\u5909\u63DB", ConvertKeepCount = "\u5909\u63DB ({0})",
                Ready = "\u6E96\u5099\u5B8C\u4E86", QueueCount = "{0} \u4EF6", QueueCleared = "\u30AF\u30EA\u30A2",
                OpenLocationMenu = "\u5834\u6240\u3092\u958B\u304F", RemoveMenu = "\u524A\u9664",
                FolderPickerDesc = "\u30D5\u30A9\u30EB\u30C0\u3092\u9078\u629E", ConfirmTitle = "\u78BA\u8A8D",
                ConfirmSingleDelete = "{0} \u306B\u5909\u63DB\u3057\u3066\u3054\u307F\u7BB1\u3078\u79FB\u52D5\u3057\u307E\u3059\u304B\uFF1F",
                ConfirmMultiDelete = "{0} \u4EF6\u3092 {1} \u306B\u5909\u63DB\u3057\u3066\u3054\u307F\u7BB1\u3078\u79FB\u52D5\u3057\u307E\u3059\u304B\uFF1F",
                ConfirmSingleKeep = "{0} \u306B\u5909\u63DB\u3057\u307E\u3059\u304B\uFF1F", ConfirmMultiKeep = "{0} \u4EF6\u3092 {1} \u306B\u5909\u63DB\u3057\u307E\u3059\u304B\uFF1F",
                ConfirmSource = "\u5143: ", ConfirmOutput = "\u51FA\u529B: ", ConfirmMore = "...\u4ED6 {0} \u4EF6",
                ConfirmRecycleNote = "\u6210\u529F\u5F8C\u306E\u307F\u3054\u307F\u7BB1\u3078\u79FB\u52D5\u3055\u308C\u307E\u3059\u3002",
                ConfirmKeepNote = "\u5143\u30D5\u30A1\u30A4\u30EB\u306F\u4FDD\u6301\u3055\u308C\u307E\u3059\u3002",
                DoneSummary = "\u5B8C\u4E86: {0} -> {1} ({2} -> {3})", DoneWithErrors = "{0} \u6210\u529F, {1} \u5931\u6557",
                SelectTitle = "\u753B\u50CF\u3092\u9078\u629E", FilterImages = "\u753B\u50CF", FilterAll = "\u3059\u3079\u3066",
                SettingsTip = "\u8A2D\u5B9A", ThemeLabel = "\u30C6\u30FC\u30DE", Light = "\u30E9\u30A4\u30C8", Dark = "\u30C0\u30FC\u30AF", LanguageLabel = "\u8A00\u8A9E",
                IcoModeLabel = "ICO \u30E2\u30FC\u30C9", IcoFit = "\u30D5\u30A3\u30C3\u30C8 (16-256)", IcoCrop = "\u5207\u308A\u629C\u304D (16-256)", IcoFavicon = "Favicon (16-48)",
                SaveToLabel = "\u51FA\u529B\u5148", SameFolder = "\u540C\u3058\u30D5\u30A9\u30EB\u30C0", CustomFolder = "\u30D5\u30A9\u30EB\u30C0\u9078\u629E...",
                DeleteCheck = "\u5143\u3092\u524A\u9664 (\u3054\u307F\u7BB1)", Uninstall = "ImgCon \u3092\u30A2\u30F3\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB",
                UninstallBody = "ImgCon \u3092\u30A2\u30F3\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB\u3057\u307E\u3059\u304B\uFF1F\r\n\r\n\u8A2D\u5B9A\u3068\u4EE5\u4E0B\u3092\u524A\u9664:\r\n{0}"
            }
        };

        public static Strings[] GetAll() { return All; }

        public static Strings GetByCode(string code)
        {
            if (!string.IsNullOrEmpty(code))
            {
                for (int i = 0; i < All.Length; i++)
                    if (string.Equals(All[i].Code, code, StringComparison.OrdinalIgnoreCase))
                        return All[i];
            }
            return All[0];
        }
    }

    public class AppSettings
    {
        public bool DarkMode = false;
        public string Language = "en";
        public int IcoMode = 0;
        public bool UseCustomOutputDir = false;
        public string CustomOutputDir = "";
        public bool DeleteOriginal = true;
        public string OutputFormat = ".ico";
        public int JpegQuality = 92;
        public int ResizeMax = 0;

        private const string RegPath = @"Software\ImgCon";
        private static readonly string[] OldRegPaths = new string[] { @"Software\Image2Icon", @"Software\ImageToIco" };

        public bool CropIco { get { return IcoMode == 1; } }

        public int[] GetIcoSizes()
        {
            if (IcoMode == 2) return new int[] { 16, 32, 48 };
            return new int[] { 16, 24, 32, 48, 64, 128, 256 };
        }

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
                        object im = key.GetValue("IcoMode");
                        if (im is int && (int)im >= 0 && (int)im <= 2) s.IcoMode = (int)im;
                        else
                        {
                            object crop = key.GetValue("CropToSquare");
                            if (crop is int && ((int)crop) == 1) s.IcoMode = 1;
                        }
                        object uc = key.GetValue("UseCustomOutputDir");
                        if (uc is int) s.UseCustomOutputDir = ((int)uc) == 1;
                        object cd = key.GetValue("CustomOutputDir");
                        if (cd is string) s.CustomOutputDir = (string)cd;
                        object del = key.GetValue("DeleteOriginal");
                        if (del is int) s.DeleteOriginal = ((int)del) == 1;
                        object fmt = key.GetValue("OutputFormat");
                        if (fmt is string && !string.IsNullOrEmpty((string)fmt)) s.OutputFormat = (string)fmt;
                        object jq = key.GetValue("JpegQuality");
                        if (jq is int && (int)jq >= 10 && (int)jq <= 100) s.JpegQuality = (int)jq;
                        object rm = key.GetValue("ResizeMax");
                        if (rm is int && (int)rm >= 0) s.ResizeMax = (int)rm;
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
                        key.SetValue("IcoMode", IcoMode, RegistryValueKind.DWord);
                        key.SetValue("UseCustomOutputDir", UseCustomOutputDir ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("CustomOutputDir", CustomOutputDir ?? "", RegistryValueKind.String);
                        key.SetValue("DeleteOriginal", DeleteOriginal ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("OutputFormat", OutputFormat ?? ".ico", RegistryValueKind.String);
                        key.SetValue("JpegQuality", JpegQuality, RegistryValueKind.DWord);
                        key.SetValue("ResizeMax", ResizeMax, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        public static void DeleteRegistryKeys()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(RegPath, false); } catch { }
            for (int i = 0; i < OldRegPaths.Length; i++)
                try { Registry.CurrentUser.DeleteSubKeyTree(OldRegPaths[i], false); } catch { }
        }
    }

    public class MainForm : Form
    {
        public const string AppName = "ImgCon";
        public const string AppVersion = "v1.2";
        private const string GitHubUrl = "https://github.com/t00fryd";
        private const string WebsiteUrl = "https://www.toofryd.com";
        private const int PreviewSize = 180;

        private static readonly string[] FormatExts = new string[] { ".ico", ".png", ".jpg", ".bmp", ".tiff", ".gif" };
        private static readonly string[] FormatLabels = new string[] { "ICO", "PNG", "JPG", "BMP", "TIFF", "GIF" };
        private static readonly int[] QualityValues = new int[] { 100, 92, 85, 75, 60 };
        private static readonly int[] ResizeValues = new int[] { 0, 1024, 512, 256, 128, 64 };

        private readonly AppSettings settings;
        private readonly List<QueueItem> queue = new List<QueueItem>();
        private readonly ToolTip tip;
        private readonly Bitmap smallLogoBmp;

        // Top toolbar + anchored corner gear
        private readonly Panel topBar, topDivider;
        private readonly GearButton gearBtn;
        private readonly ThemedButton addButton, removeButton, clearButton;
        private readonly Label formatLabel, qualityLabel, maxSizeLabel;
        private readonly ThemedComboBox formatCombo, qualityCombo, maxSizeCombo;

        // Anchored settings dropdown menu (cannot move, strictly tied to gearBtn)
        private readonly ContextMenuStrip settingsMenu;
        private readonly ToolStripMenuItem menuTheme, menuThemeLight, menuThemeDark;
        private readonly ToolStripMenuItem menuLang;
        private readonly ToolStripMenuItem menuIco, menuIcoFit, menuIcoCrop, menuIcoFav;
        private readonly ToolStripMenuItem menuSave, menuSaveSame, menuSaveCustom;
        private readonly ToolStripMenuItem menuDeleteOrig, menuUninstall;

        // Main workspace
        private readonly Panel previewFrame, queueFrame;
        private readonly PictureBox previewBox;
        private readonly Label previewMetaLabel, queueEmptyLabel, statusLabel;
        private readonly ListBox queueList;
        private readonly ContextMenuStrip queueMenu;
        private readonly ToolStripMenuItem menuOpenLoc, menuRemove;
        private readonly ProgressBar progressBar;
        private readonly ThemedButton openFolderButton, convertButton;

        // Footer
        private readonly Panel footerBar, footerDivider;
        private readonly PictureBox footerLogo;
        private readonly Label footerVerLabel, footerDot;
        private readonly LinkLabel githubLink, websiteLink;

        private string lastOutputFolder = null;
        private bool hasCustomStatus = false;
        private bool initializing = true;
        private Strings lang;

        public MainForm(string[] initialFiles)
        {
            DoubleBuffered = true;
            KeyPreview = true;

            settings = AppSettings.Load();
            lang = Localization.GetByCode(settings.Language);

            Text = AppName;
            Icon appIcon = null;
            try
            {
                appIcon = System.Drawing.Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath);
                Icon = appIcon;
            }
            catch { }

            smallLogoBmp = RenderLogo(appIcon, 18);

            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new System.Drawing.Size(618, 358);
            MinimumSize = new System.Drawing.Size(596, 338);
            Font = new Font("Segoe UI", 9f);
            AllowDrop = true;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
            KeyDown += OnFormKeyDown;

            tip = new ToolTip();

            // --- Anchored Settings Dropdown Menu ---
            settingsMenu = new ContextMenuStrip { ShowImageMargin = true, ShowCheckMargin = true };
            settingsMenu.Opened += (s, e) => { gearBtn.MenuOpen = true; gearBtn.Invalidate(); UpdateSettingsMenuChecks(); };
            settingsMenu.Closed += (s, e) => { gearBtn.MenuOpen = false; gearBtn.Invalidate(); };

            menuTheme = new ToolStripMenuItem();
            menuThemeLight = new ToolStripMenuItem();
            menuThemeLight.Click += (s, e) => { settings.DarkMode = false; settings.Save(); ApplyTheme(); UpdateSettingsMenuChecks(); };
            menuThemeDark = new ToolStripMenuItem();
            menuThemeDark.Click += (s, e) => { settings.DarkMode = true; settings.Save(); ApplyTheme(); UpdateSettingsMenuChecks(); };
            menuTheme.DropDownItems.AddRange(new ToolStripItem[] { menuThemeLight, menuThemeDark });

            menuLang = new ToolStripMenuItem();
            Strings[] allLangs = Localization.GetAll();
            for (int i = 0; i < allLangs.Length; i++)
            {
                string code = allLangs[i].Code;
                var li = new ToolStripMenuItem(allLangs[i].DisplayName) { Tag = code };
                li.Click += (s, e) =>
                {
                    settings.Language = (string)((ToolStripMenuItem)s).Tag;
                    lang = Localization.GetByCode(settings.Language);
                    settings.Save();
                    ApplyLanguage();
                    UpdateSettingsMenuChecks();
                };
                menuLang.DropDownItems.Add(li);
            }

            menuIco = new ToolStripMenuItem();
            menuIcoFit = new ToolStripMenuItem();
            menuIcoFit.Click += (s, e) => { settings.IcoMode = 0; settings.Save(); RefreshPreview(); UpdateSettingsMenuChecks(); };
            menuIcoCrop = new ToolStripMenuItem();
            menuIcoCrop.Click += (s, e) => { settings.IcoMode = 1; settings.Save(); RefreshPreview(); UpdateSettingsMenuChecks(); };
            menuIcoFav = new ToolStripMenuItem();
            menuIcoFav.Click += (s, e) => { settings.IcoMode = 2; settings.Save(); RefreshPreview(); UpdateSettingsMenuChecks(); };
            menuIco.DropDownItems.AddRange(new ToolStripItem[] { menuIcoFit, menuIcoCrop, menuIcoFav });

            menuSave = new ToolStripMenuItem();
            menuSaveSame = new ToolStripMenuItem();
            menuSaveSame.Click += (s, e) => { settings.UseCustomOutputDir = false; settings.Save(); UpdateSettingsMenuChecks(); };
            menuSaveCustom = new ToolStripMenuItem();
            menuSaveCustom.Click += (s, e) => PickOutputFolder();
            menuSave.DropDownItems.AddRange(new ToolStripItem[] { menuSaveSame, menuSaveCustom });

            menuDeleteOrig = new ToolStripMenuItem();
            menuDeleteOrig.Click += (s, e) => { settings.DeleteOriginal = !settings.DeleteOriginal; settings.Save(); UpdateControls(); UpdateSettingsMenuChecks(); };

            menuUninstall = new ToolStripMenuItem();
            menuUninstall.Click += (s, e) => DoUninstall();

            settingsMenu.Items.AddRange(new ToolStripItem[]
            {
                menuTheme,
                menuLang,
                menuIco,
                menuSave,
                new ToolStripSeparator(),
                menuDeleteOrig,
                new ToolStripSeparator(),
                menuUninstall
            });

            // --- Top Toolbar with corner Settings Gear ---
            topBar = new Panel { Dock = DockStyle.Top, Height = 38 };
            topDivider = new Panel { Dock = DockStyle.Bottom, Height = 1 };

            var barGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            barGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            barGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 38f));
            barGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var toolsFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(10, 6, 4, 0),
                Margin = new Padding(0)
            };

            addButton = new ThemedButton { Size = new System.Drawing.Size(66, 25), Margin = new Padding(0, 0, 4, 0) };
            addButton.Click += OnAddClick;
            removeButton = new ThemedButton { Size = new System.Drawing.Size(64, 25), Margin = new Padding(0, 0, 4, 0), Enabled = false };
            removeButton.Click += (s, e) => RemoveSelected();
            clearButton = new ThemedButton { Size = new System.Drawing.Size(54, 25), Margin = new Padding(0, 0, 12, 0), Enabled = false };
            clearButton.Click += (s, e) => ClearQueue();

            formatLabel = new Label { AutoSize = true, Margin = new Padding(0, 4, 4, 0) };
            formatCombo = new ThemedComboBox { Width = 66, Margin = new Padding(0, 1, 10, 0) };
            int fmtIdx = 0;
            for (int i = 0; i < FormatExts.Length; i++)
            {
                formatCombo.Items.Add(FormatLabels[i]);
                if (string.Equals(FormatExts[i], settings.OutputFormat, StringComparison.OrdinalIgnoreCase)) fmtIdx = i;
            }
            formatCombo.SelectedIndex = fmtIdx;
            formatCombo.SelectedIndexChanged += (s, e) =>
            {
                if (initializing || formatCombo.SelectedIndex < 0) return;
                settings.OutputFormat = FormatExts[formatCombo.SelectedIndex];
                settings.Save();
                UpdateFormatOptionStates();
                RefreshPreview();
            };

            qualityLabel = new Label { AutoSize = true, Margin = new Padding(0, 4, 4, 0) };
            qualityCombo = new ThemedComboBox { Width = 50, Margin = new Padding(0, 1, 10, 0) };
            int qIdx = 1;
            for (int i = 0; i < QualityValues.Length; i++)
            {
                qualityCombo.Items.Add(QualityValues[i].ToString());
                if (QualityValues[i] == settings.JpegQuality) qIdx = i;
            }
            qualityCombo.SelectedIndex = qIdx;
            qualityCombo.SelectedIndexChanged += (s, e) =>
            {
                if (initializing || qualityCombo.SelectedIndex < 0) return;
                settings.JpegQuality = QualityValues[qualityCombo.SelectedIndex];
                settings.Save();
            };

            maxSizeLabel = new Label { AutoSize = true, Margin = new Padding(0, 4, 4, 0) };
            maxSizeCombo = new ThemedComboBox { Width = 90, Margin = new Padding(0, 1, 0, 0) };
            maxSizeCombo.SelectedIndexChanged += (s, e) =>
            {
                if (initializing || maxSizeCombo.SelectedIndex < 0) return;
                settings.ResizeMax = ResizeValues[maxSizeCombo.SelectedIndex];
                settings.Save();
            };

            toolsFlow.Controls.AddRange(new Control[]
            {
                addButton, removeButton, clearButton,
                formatLabel, formatCombo,
                qualityLabel, qualityCombo,
                maxSizeLabel, maxSizeCombo
            });

            gearBtn = new GearButton { Size = new System.Drawing.Size(28, 28), Anchor = AnchorStyles.None, Margin = new Padding(0, 0, 6, 0) };
            gearBtn.Click += (s, e) => ShowSettingsMenu();

            barGrid.Controls.Add(toolsFlow, 0, 0);
            barGrid.Controls.Add(gearBtn, 1, 0);
            topBar.Controls.Add(barGrid);
            topBar.Controls.Add(topDivider);

            // --- Main Workspace ---
            var mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 12, 12, 8), AllowDrop = true };
            mainPanel.DragEnter += OnDragEnter;
            mainPanel.DragDrop += OnDragDrop;

            var rootGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0) };
            rootGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            rootGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 6f));
            rootGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, PreviewSize + 14f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var leftCol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 12, 0) };
            leftCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            leftCol.RowStyles.Add(new RowStyle(SizeType.Absolute, PreviewSize + 4f));
            leftCol.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            previewFrame = new Panel { Width = PreviewSize + 2, Height = PreviewSize + 2, Padding = new Padding(1), Margin = new Padding(0), AllowDrop = true };
            previewFrame.DragEnter += OnDragEnter;
            previewFrame.DragDrop += OnDragDrop;

            previewBox = new PictureBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, SizeMode = PictureBoxSizeMode.CenterImage, BackgroundImageLayout = ImageLayout.Tile, AllowDrop = true };
            previewBox.DragEnter += OnDragEnter;
            previewBox.DragDrop += OnDragDrop;
            previewFrame.Controls.Add(previewBox);

            previewMetaLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.TopCenter, AutoEllipsis = true, Padding = new Padding(0, 6, 0, 0), Font = new Font("Segoe UI", 8.25f) };
            leftCol.Controls.Add(previewFrame, 0, 0);
            leftCol.Controls.Add(previewMetaLabel, 0, 1);

            queueFrame = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), Margin = new Padding(0, 0, 0, 6), AllowDrop = true };
            queueFrame.DragEnter += OnDragEnter;
            queueFrame.DragDrop += OnDragDrop;

            queueMenu = new ContextMenuStrip();
            menuOpenLoc = new ToolStripMenuItem();
            menuOpenLoc.Click += OnQueueOpenLocation;
            menuRemove = new ToolStripMenuItem();
            menuRemove.Click += (s, e) => RemoveSelected();
            queueMenu.Items.AddRange(new ToolStripItem[] { menuOpenLoc, menuRemove });

            queueList = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 23,
                IntegralHeight = false,
                AllowDrop = true,
                ContextMenuStrip = queueMenu
            };
            queueList.DragEnter += OnDragEnter;
            queueList.DragDrop += OnDragDrop;
            queueList.SelectedIndexChanged += (s, e) => RefreshPreview();
            queueList.DrawItem += OnQueueDrawItem;
            queueList.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    int idx = queueList.IndexFromPoint(e.Location);
                    if (idx >= 0) queueList.SelectedIndex = idx;
                }
            };

            queueEmptyLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(14),
                AllowDrop = true,
                Cursor = System.Windows.Forms.Cursors.Hand
            };
            queueEmptyLabel.DragEnter += OnDragEnter;
            queueEmptyLabel.DragDrop += OnDragDrop;
            queueEmptyLabel.Click += OnAddClick;

            queueFrame.Controls.Add(queueEmptyLabel);
            queueFrame.Controls.Add(queueList);

            split.Controls.Add(leftCol, 0, 0);
            split.Controls.Add(queueFrame, 1, 0);

            progressBar = new ProgressBar { Dock = DockStyle.Fill, Margin = new Padding(0, 1, 0, 1), Visible = false };

            var actionRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 4, 0, 0) };
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102f));
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146f));
            actionRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            statusLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(0, 0, 8, 0) };
            openFolderButton = new ThemedButton { Dock = DockStyle.Fill, Margin = new Padding(0, 1, 6, 1), Enabled = false };
            openFolderButton.Click += OnOpenFolderClick;
            convertButton = new ThemedButton { Dock = DockStyle.Fill, Margin = new Padding(0, 1, 0, 1), IsAccent = true, Font = new Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold), Enabled = false };
            convertButton.Click += OnConvertClick;

            actionRow.Controls.Add(statusLabel, 0, 0);
            actionRow.Controls.Add(openFolderButton, 1, 0);
            actionRow.Controls.Add(convertButton, 2, 0);

            rootGrid.Controls.Add(split, 0, 0);
            rootGrid.Controls.Add(progressBar, 0, 1);
            rootGrid.Controls.Add(actionRow, 0, 2);
            mainPanel.Controls.Add(rootGrid);

            // --- Footer ---
            footerBar = new Panel { Dock = DockStyle.Bottom, Height = 26 };
            footerDivider = new Panel { Dock = DockStyle.Top, Height = 1 };

            var leftFooter = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Padding = new Padding(12, 4, 0, 0)
            };
            footerLogo = new PictureBox { Size = new System.Drawing.Size(18, 18), SizeMode = PictureBoxSizeMode.Zoom, Image = smallLogoBmp, Margin = new Padding(0, 0, 6, 0) };
            footerVerLabel = new Label { Text = AppVersion, AutoSize = true, Font = new Font("Segoe UI", 8f), Margin = new Padding(0, 2, 0, 0) };
            leftFooter.Controls.AddRange(new Control[] { footerLogo, footerVerLabel });

            var rightFooter = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Padding = new Padding(0, 6, 12, 0)
            };
            githubLink = new LinkLabel { Text = "GitHub", AutoSize = true, Font = new Font("Segoe UI", 8f), LinkBehavior = LinkBehavior.HoverUnderline, Margin = new Padding(0, 0, 4, 0) };
            githubLink.LinkClicked += (s, e) => OpenExternalUrl(GitHubUrl);
            tip.SetToolTip(githubLink, GitHubUrl);
            footerDot = new Label { Text = "\u00B7", AutoSize = true, Font = new Font("Segoe UI", 8f), Margin = new Padding(0, 0, 4, 0) };
            websiteLink = new LinkLabel { Text = "toofryd.com", AutoSize = true, Font = new Font("Segoe UI", 8f), LinkBehavior = LinkBehavior.HoverUnderline, Margin = new Padding(0) };
            websiteLink.LinkClicked += (s, e) => OpenExternalUrl(WebsiteUrl);
            tip.SetToolTip(websiteLink, WebsiteUrl);
            rightFooter.Controls.AddRange(new Control[] { githubLink, footerDot, websiteLink });

            footerBar.Controls.Add(rightFooter);
            footerBar.Controls.Add(leftFooter);
            footerBar.Controls.Add(footerDivider);

            Controls.Add(mainPanel);
            Controls.Add(footerBar);
            Controls.Add(topBar);

            ApplyLanguage();
            ApplyTheme();
            UpdateFormatOptionStates();
            UpdateSettingsMenuChecks();
            initializing = false;

            HandleCreated += (s, e) =>
            {
                Program.ApplyTitleBar(Handle, settings.DarkMode);
                Program.ApplyScrollbar(queueList.Handle, settings.DarkMode);
            };
            queueList.HandleCreated += (s, e) => Program.ApplyScrollbar(queueList.Handle, settings.DarkMode);

            if (initialFiles != null && initialFiles.Length > 0)
                Shown += (s, e) => AddFiles(initialFiles);
        }

        private void ShowSettingsMenu()
        {
            UpdateSettingsMenuChecks();
            var prefSize = settingsMenu.PreferredSize;
            // Anchored directly beneath the right edge of gearBtn (cannot be dragged/moved)
            settingsMenu.Show(gearBtn, new System.Drawing.Point(gearBtn.Width - prefSize.Width, gearBtn.Height + 1));
        }

        private void UpdateSettingsMenuChecks()
        {
            menuThemeLight.Checked = !settings.DarkMode;
            menuThemeDark.Checked = settings.DarkMode;

            for (int i = 0; i < menuLang.DropDownItems.Count; i++)
            {
                var mi = menuLang.DropDownItems[i] as ToolStripMenuItem;
                if (mi != null)
                    mi.Checked = string.Equals((string)mi.Tag, settings.Language, StringComparison.OrdinalIgnoreCase);
            }

            menuIcoFit.Checked = (settings.IcoMode == 0);
            menuIcoCrop.Checked = (settings.IcoMode == 1);
            menuIcoFav.Checked = (settings.IcoMode == 2);

            menuSaveSame.Checked = !settings.UseCustomOutputDir;
            menuSaveCustom.Checked = settings.UseCustomOutputDir;
            menuSaveCustom.Text = (settings.UseCustomOutputDir && !string.IsNullOrEmpty(settings.CustomOutputDir))
                ? lang.CustomFolder + " (" + Path.GetFileName(settings.CustomOutputDir.TrimEnd(Path.DirectorySeparatorChar)) + ")"
                : lang.CustomFolder;

            menuDeleteOrig.Checked = settings.DeleteOriginal;
            if (settings.UseCustomOutputDir && Directory.Exists(settings.CustomOutputDir))
                openFolderButton.Enabled = true;
        }

        private void PickOutputFolder()
        {
            using (var fbd = new FolderBrowserDialog { Description = lang.FolderPickerDesc })
            {
                if (!string.IsNullOrEmpty(settings.CustomOutputDir) && Directory.Exists(settings.CustomOutputDir))
                    fbd.SelectedPath = settings.CustomOutputDir;
                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    settings.CustomOutputDir = fbd.SelectedPath;
                    settings.UseCustomOutputDir = true;
                    settings.Save();
                    UpdateSettingsMenuChecks();
                }
            }
        }

        private static Bitmap RenderLogo(Icon ico, int size)
        {
            if (ico == null) return null;
            try
            {
                var bmp = new Bitmap(size, size);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var full = ico.ToBitmap())
                        g.DrawImage(full, new Rectangle(0, 0, size, size));
                }
                return bmp;
            }
            catch { return null; }
        }

        private static void OpenExternalUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) { System.Windows.Forms.MessageBox.Show(ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposePreviewImage();
                if (previewBox != null && previewBox.BackgroundImage != null) previewBox.BackgroundImage.Dispose();
                if (smallLogoBmp != null) smallLogoBmp.Dispose();
            }
            base.Dispose(disposing);
        }

        private void DoUninstall()
        {
            string exePath = System.Windows.Forms.Application.ExecutablePath;
            string appDir = Path.GetDirectoryName(exePath);
            var files = new List<string> { exePath };
            string[] extras = { "Program.cs", "build.ps1", "app.ico" };
            for (int i = 0; i < extras.Length; i++)
            {
                string p = Path.Combine(appDir, extras[i]);
                if (File.Exists(p)) files.Add(p);
            }

            string target = files.Count > 1 ? appDir : exePath;
            if (System.Windows.Forms.MessageBox.Show(this, string.Format(lang.UninstallBody, target), AppName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                AppSettings.DeleteRegistryKeys();
                var cmd = new StringBuilder("/c ping -n 2 127.0.0.1 >nul");
                for (int i = 0; i < files.Count; i++)
                    cmd.Append(" & del /f /q \"").Append(files[i]).Append("\"");
                cmd.Append(" & rmdir \"").Append(appDir).Append("\" 2>nul");

                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe", Arguments = cmd.ToString(),
                    CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden
                });
                System.Windows.Forms.Application.Exit();
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(this, ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.V) { PasteFromClipboard(); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.O) { OnAddClick(sender, EventArgs.Empty); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.Enter && queue.Count > 0) { OnConvertClick(sender, EventArgs.Empty); e.Handled = true; }
            else if (e.KeyCode == Keys.Delete && queueList.SelectedIndex >= 0) { RemoveSelected(); e.Handled = true; }
        }

        private void PasteFromClipboard()
        {
            try
            {
                if (System.Windows.Forms.Clipboard.ContainsFileDropList())
                {
                    var list = System.Windows.Forms.Clipboard.GetFileDropList();
                    var paths = new string[list.Count];
                    list.CopyTo(paths, 0);
                    AddFiles(paths);
                    return;
                }
                if (System.Windows.Forms.Clipboard.ContainsImage())
                {
                    using (var img = System.Windows.Forms.Clipboard.GetImage())
                    {
                        if (img == null) return;
                        byte[] bytes;
                        using (var ms = new MemoryStream()) { img.Save(ms, System.Drawing.Imaging.ImageFormat.Png); bytes = ms.ToArray(); }
                        var src = ImageConverterCore.LoadBitmapFromBytes(bytes);
                        var item = new QueueItem
                        {
                            Key = "clip:" + Guid.NewGuid().ToString("N"),
                            FilePath = null,
                            DisplayName = "clipboard_" + DateTime.Now.ToString("HHmmss") + ".png",
                            SourceBytes = bytes.Length,
                            PixelWidth = src.PixelWidth,
                            PixelHeight = src.PixelHeight,
                            Bitmap = src
                        };
                        queue.Add(item);
                        queueList.Items.Add(item);
                        queueList.SelectedIndex = queue.Count - 1;
                        SetStatus(string.Format(lang.QueueCount, queue.Count));
                        UpdateControls();
                    }
                }
            }
            catch (Exception ex) { SetStatus("Paste error: " + ex.Message); }
        }

        private void OnQueueOpenLocation(object sender, EventArgs e)
        {
            int idx = queueList.SelectedIndex;
            if (idx < 0 || idx >= queue.Count) return;
            string fp = queue[idx].FilePath;
            if (!string.IsNullOrEmpty(fp) && File.Exists(fp))
                Process.Start("explorer.exe", "/select,\"" + fp + "\"");
        }

        private void OnQueueDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= queue.Count) return;
            bool dark = settings.DarkMode;
            bool selected = (e.State & DrawItemState.Selected) != 0;

            var bg = selected
                ? (dark ? System.Drawing.Color.FromArgb(46, 76, 114) : System.Drawing.Color.FromArgb(218, 234, 252))
                : (dark ? System.Drawing.Color.FromArgb(34, 34, 38) : System.Drawing.Color.White);
            var nameFg = selected
                ? (dark ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(14, 36, 64))
                : (dark ? System.Drawing.Color.FromArgb(230, 230, 235) : System.Drawing.Color.FromArgb(32, 32, 36));
            var metaFg = selected
                ? (dark ? System.Drawing.Color.FromArgb(200, 218, 240) : System.Drawing.Color.FromArgb(52, 82, 118))
                : (dark ? System.Drawing.Color.FromArgb(142, 142, 154) : System.Drawing.Color.FromArgb(115, 118, 126));

            using (var brush = new SolidBrush(bg)) e.Graphics.FillRectangle(brush, e.Bounds);

            var item = queue[e.Index];
            string meta = string.Format("{0}x{1}  {2}", item.PixelWidth, item.PixelHeight, FormatBytes(item.SourceBytes));
            int metaW = 108;
            TextRenderer.DrawText(e.Graphics, item.DisplayName, Font,
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y, Math.Max(10, e.Bounds.Width - metaW - 14), e.Bounds.Height),
                nameFg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, meta, Font,
                new Rectangle(e.Bounds.Right - metaW - 8, e.Bounds.Y, metaW, e.Bounds.Height),
                metaFg, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private void ApplyLanguage()
        {
            bool prev = initializing;
            initializing = true;
            Text = AppName;
            queueEmptyLabel.Text = lang.EmptyHint;
            addButton.Text = lang.Add;
            removeButton.Text = lang.Remove;
            clearButton.Text = lang.Clear;
            formatLabel.Text = lang.FormatLabel;
            qualityLabel.Text = lang.QualityLabel;
            maxSizeLabel.Text = lang.MaxSizeLabel;
            openFolderButton.Text = lang.OpenFolder;
            menuOpenLoc.Text = lang.OpenLocationMenu;
            menuRemove.Text = lang.RemoveMenu;
            tip.SetToolTip(gearBtn, lang.SettingsTip);

            menuTheme.Text = lang.ThemeLabel;
            menuThemeLight.Text = lang.Light;
            menuThemeDark.Text = lang.Dark;
            menuLang.Text = lang.LanguageLabel;
            menuIco.Text = lang.IcoModeLabel;
            menuIcoFit.Text = lang.IcoFit;
            menuIcoCrop.Text = lang.IcoCrop;
            menuIcoFav.Text = lang.IcoFavicon;
            menuSave.Text = lang.SaveToLabel;
            menuSaveSame.Text = lang.SameFolder;
            menuSaveCustom.Text = lang.CustomFolder;
            menuDeleteOrig.Text = lang.DeleteCheck;
            menuUninstall.Text = lang.Uninstall;

            maxSizeCombo.Items.Clear();
            int rIdx = 0;
            for (int i = 0; i < ResizeValues.Length; i++)
            {
                maxSizeCombo.Items.Add(ResizeValues[i] == 0 ? lang.Original : (ResizeValues[i] + " px"));
                if (ResizeValues[i] == settings.ResizeMax) rIdx = i;
            }
            maxSizeCombo.SelectedIndex = rIdx;

            if (!hasCustomStatus) statusLabel.Text = lang.Ready;
            UpdateControls();
            RefreshPreview();
            UpdateSettingsMenuChecks();
            initializing = prev;
        }

        private void ApplyTheme()
        {
            SuspendLayout();
            bool dark = settings.DarkMode;
            var bg = dark ? System.Drawing.Color.FromArgb(28, 28, 31) : System.Drawing.SystemColors.Control;
            var bar = dark ? System.Drawing.Color.FromArgb(22, 22, 25) : System.Drawing.Color.FromArgb(242, 244, 247);
            var input = dark ? System.Drawing.Color.FromArgb(34, 34, 38) : System.Drawing.Color.White;
            var border = dark ? System.Drawing.Color.FromArgb(62, 62, 70) : System.Drawing.Color.FromArgb(196, 200, 208);
            var btnBg = dark ? System.Drawing.Color.FromArgb(48, 48, 54) : System.Drawing.Color.FromArgb(225, 225, 225);
            var btnBorder = dark ? System.Drawing.Color.FromArgb(78, 78, 88) : System.Drawing.Color.FromArgb(173, 173, 173);
            var btnHover = dark ? System.Drawing.Color.FromArgb(64, 64, 72) : System.Drawing.Color.FromArgb(229, 241, 251);
            var btnDown = dark ? System.Drawing.Color.FromArgb(76, 76, 86) : System.Drawing.Color.FromArgb(204, 228, 247);
            var fg = dark ? System.Drawing.Color.FromArgb(232, 232, 236) : System.Drawing.Color.FromArgb(28, 28, 32);
            var muted = dark ? System.Drawing.Color.FromArgb(156, 156, 168) : System.Drawing.Color.FromArgb(96, 100, 108);
            var div = dark ? System.Drawing.Color.FromArgb(52, 52, 58) : System.Drawing.Color.FromArgb(212, 216, 222);
            var checkLight = dark ? System.Drawing.Color.FromArgb(50, 50, 54) : System.Drawing.Color.FromArgb(244, 244, 244);
            var checkDark = dark ? System.Drawing.Color.FromArgb(36, 36, 40) : System.Drawing.Color.FromArgb(214, 214, 214);
            var link = dark ? System.Drawing.Color.FromArgb(118, 178, 255) : System.Drawing.Color.FromArgb(0, 102, 204);
            var linkAct = dark ? System.Drawing.Color.FromArgb(164, 204, 255) : System.Drawing.Color.FromArgb(0, 132, 255);

            var nextChecker = CreateCheckerboard(PreviewSize, PreviewSize, 10, checkLight, checkDark);
            var renderer = new ThemedMenuRenderer(dark);

            BackColor = bg;
            ForeColor = fg;
            topBar.BackColor = bar;
            topDivider.BackColor = div;
            gearBtn.DarkModeEnabled = dark;

            previewFrame.BackColor = border;
            previewMetaLabel.ForeColor = muted;
            queueFrame.BackColor = border;
            queueList.BackColor = input;
            queueList.ForeColor = fg;
            queueEmptyLabel.BackColor = input;
            queueEmptyLabel.ForeColor = muted;

            formatLabel.ForeColor = fg;
            statusLabel.ForeColor = muted;

            footerBar.BackColor = bar;
            footerDivider.BackColor = div;
            footerLogo.BackColor = bar;
            footerVerLabel.ForeColor = muted;
            footerDot.ForeColor = muted;
            githubLink.LinkColor = link; githubLink.ActiveLinkColor = linkAct; githubLink.VisitedLinkColor = link;
            websiteLink.LinkColor = link; websiteLink.ActiveLinkColor = linkAct; websiteLink.VisitedLinkColor = link;

            settingsMenu.Renderer = renderer;
            queueMenu.Renderer = renderer;
            menuUninstall.ForeColor = dark ? System.Drawing.Color.FromArgb(245, 135, 135) : System.Drawing.Color.FromArgb(165, 36, 36);

            ThemedComboBox[] combos = { formatCombo, qualityCombo, maxSizeCombo };
            for (int i = 0; i < combos.Length; i++) combos[i].DarkModeEnabled = dark;

            ThemedButton[] buttons = { addButton, removeButton, clearButton, openFolderButton, convertButton };
            for (int i = 0; i < buttons.Length; i++)
            {
                var btn = buttons[i];
                btn.DarkModeEnabled = dark;
                btn.BackColor = btnBg;
                btn.ForeColor = fg;
                btn.FlatAppearance.BorderColor = btnBorder;
                btn.FlatAppearance.MouseOverBackColor = btnHover;
                btn.FlatAppearance.MouseDownBackColor = btnDown;
            }

            var oldBg = previewBox.BackgroundImage;
            previewBox.BackgroundImage = nextChecker;
            if (oldBg != null) oldBg.Dispose();

            UpdateFormatOptionStates();
            Program.ApplyTitleBar(Handle, dark);
            Program.ApplyScrollbar(queueList.Handle, dark);
            ResumeLayout(false);
            Invalidate(true);
            Update();
        }

        private void UpdateFormatOptionStates()
        {
            string ext = (settings.OutputFormat ?? ".ico").ToLowerInvariant();
            bool isIco = (ext == ".ico");
            bool isJpg = (ext == ".jpg" || ext == ".jpeg");
            var activeFg = settings.DarkMode ? System.Drawing.Color.FromArgb(232, 232, 236) : System.Drawing.Color.FromArgb(28, 28, 32);
            var mutedFg = settings.DarkMode ? System.Drawing.Color.FromArgb(132, 132, 144) : System.Drawing.Color.FromArgb(128, 132, 140);

            qualityLabel.ForeColor = isJpg ? activeFg : mutedFg;
            qualityCombo.Enabled = isJpg;
            qualityCombo.Invalidate();
            maxSizeLabel.ForeColor = !isIco ? activeFg : mutedFg;
            maxSizeCombo.Enabled = !isIco;
            maxSizeCombo.Invalidate();
        }

        private static Bitmap CreateCheckerboard(int width, int height, int cell, System.Drawing.Color lCol, System.Drawing.Color dCol)
        {
            var bmp = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bmp))
            using (var l = new SolidBrush(lCol))
            using (var d = new SolidBrush(dCol))
            {
                for (int y = 0; y < height; y += cell)
                    for (int x = 0; x < width; x += cell)
                        g.FillRectangle((((x / cell) + (y / cell)) % 2) == 0 ? l : d, x, y, cell, cell);
            }
            return bmp;
        }

        private void OnDragEnter(object sender, System.Windows.Forms.DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(System.Windows.Forms.DataFormats.FileDrop)
                ? System.Windows.Forms.DragDropEffects.Copy : System.Windows.Forms.DragDropEffects.None;
        }

        private void OnDragDrop(object sender, System.Windows.Forms.DragEventArgs e)
        {
            var files = e.Data.GetData(System.Windows.Forms.DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0) AddFiles(files);
        }

        private void OnAddClick(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = lang.SelectTitle;
                dlg.Multiselect = true;
                dlg.Filter = string.Format("{0}|*.png;*.jpg;*.jpeg;*.webp;*.heic;*.heif;*.bmp;*.gif;*.tif;*.tiff;*.ico;*.avif|{1}|*.*",
                    lang.FilterImages, lang.FilterAll);
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.FileNames.Length > 0) AddFiles(dlg.FileNames);
            }
        }

        private void AddFiles(string[] paths)
        {
            int added = 0, failed = 0;
            string lastErr = null;
            foreach (string raw in paths)
            {
                if (!File.Exists(raw)) continue;
                string full = Path.GetFullPath(raw);
                bool exists = false;
                for (int i = 0; i < queue.Count; i++)
                    if (string.Equals(queue[i].Key, full, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
                if (exists) continue;
                try
                {
                    var fi = new FileInfo(full);
                    var bmp = ImageConverterCore.LoadBitmap(full);
                    var item = new QueueItem { Key = full, FilePath = full, DisplayName = fi.Name, SourceBytes = fi.Length, PixelWidth = bmp.PixelWidth, PixelHeight = bmp.PixelHeight, Bitmap = bmp };
                    queue.Add(item);
                    queueList.Items.Add(item);
                    added++;
                }
                catch (Exception ex) { failed++; lastErr = Path.GetFileName(full) + ": " + ex.Message; }
            }
            if (added > 0 && queueList.SelectedIndex < 0) queueList.SelectedIndex = 0;
            else if (added > 0) queueList.SelectedIndex = queue.Count - 1;
            if (failed > 0 && lastErr != null) SetStatus(lastErr);
            else if (queue.Count > 0) SetStatus(string.Format(lang.QueueCount, queue.Count));
            UpdateControls();
            RefreshPreview();
        }

        private void RemoveSelected()
        {
            int idx = queueList.SelectedIndex;
            if (idx < 0 || idx >= queue.Count) return;
            queue.RemoveAt(idx);
            queueList.Items.RemoveAt(idx);
            if (queue.Count > 0) queueList.SelectedIndex = Math.Min(idx, queue.Count - 1);
            UpdateControls();
            RefreshPreview();
            SetStatus(queue.Count > 0 ? string.Format(lang.QueueCount, queue.Count) : lang.Ready);
        }

        private void ClearQueue()
        {
            queue.Clear();
            queueList.Items.Clear();
            UpdateControls();
            RefreshPreview();
            SetStatus(lang.QueueCleared);
        }

        private void SetStatus(string text)
        {
            hasCustomStatus = true;
            statusLabel.Text = text;
            tip.SetToolTip(statusLabel, text);
        }

        private void UpdateControls()
        {
            int count = queue.Count;
            bool has = count > 0;
            queueEmptyLabel.Visible = !has;
            queueList.Visible = has;
            convertButton.Enabled = has;
            removeButton.Enabled = has && queueList.SelectedIndex >= 0;
            clearButton.Enabled = has;
            convertButton.Text = settings.DeleteOriginal
                ? (count > 1 ? string.Format(lang.ConvertDeleteCount, count) : lang.ConvertDelete)
                : (count > 1 ? string.Format(lang.ConvertKeepCount, count) : lang.ConvertKeep);
            if (!string.IsNullOrEmpty(lastOutputFolder) || (settings.UseCustomOutputDir && Directory.Exists(settings.CustomOutputDir)))
                openFolderButton.Enabled = true;
            convertButton.Invalidate();
            removeButton.Invalidate();
            clearButton.Invalidate();
        }

        private void DisposePreviewImage()
        {
            if (previewBox.Image != null) { var old = previewBox.Image; previewBox.Image = null; old.Dispose(); }
        }

        private void RefreshPreview()
        {
            DisposePreviewImage();
            int idx = queueList.SelectedIndex;
            if (idx < 0 || idx >= queue.Count)
            {
                previewMetaLabel.Text = lang.NoImage;
                removeButton.Enabled = false;
                removeButton.Invalidate();
                return;
            }
            removeButton.Enabled = true;
            menuOpenLoc.Enabled = queue[idx].FilePath != null;
            removeButton.Invalidate();
            var item = queue[idx];
            try
            {
                string ext = (settings.OutputFormat ?? ".ico").ToLowerInvariant();
                bool isIco = (ext == ".ico");
                bool flat = (ext == ".jpg" || ext == ".bmp");
                byte[] png = ImageConverterCore.RenderPreviewPng(item.Bitmap, PreviewSize - 4, isIco && settings.CropIco, flat);
                using (var ms = new MemoryStream(png))
                using (var tmp = new Bitmap(ms))
                    previewBox.Image = new Bitmap(tmp);
                previewMetaLabel.Text = string.Format("{0}x{1} · {2}", item.PixelWidth, item.PixelHeight, FormatBytes(item.SourceBytes));
            }
            catch { previewMetaLabel.Text = item.DisplayName; }
        }

        private void OnOpenFolderClick(object sender, EventArgs e)
        {
            string target = lastOutputFolder;
            if (string.IsNullOrEmpty(target) && settings.UseCustomOutputDir) target = settings.CustomOutputDir;
            if (!string.IsNullOrEmpty(target) && Directory.Exists(target))
                Process.Start("explorer.exe", "\"" + target + "\"");
        }

        private void OnConvertClick(object sender, EventArgs e)
        {
            if (queue.Count == 0) return;
            bool hasClip = false, hasFile = false;
            for (int i = 0; i < queue.Count; i++)
            {
                if (queue[i].FilePath == null) hasClip = true;
                else hasFile = true;
            }

            string targetFolder = null;
            if (settings.UseCustomOutputDir || hasClip)
            {
                if (settings.UseCustomOutputDir && !string.IsNullOrEmpty(settings.CustomOutputDir) && Directory.Exists(settings.CustomOutputDir))
                    targetFolder = settings.CustomOutputDir;
                else
                {
                    using (var fbd = new FolderBrowserDialog { Description = lang.FolderPickerDesc })
                    {
                        if (fbd.ShowDialog(this) != DialogResult.OK) return;
                        targetFolder = fbd.SelectedPath;
                        if (settings.UseCustomOutputDir) { settings.CustomOutputDir = targetFolder; settings.Save(); UpdateSettingsMenuChecks(); }
                    }
                }
            }

            string ext = (settings.OutputFormat ?? ".ico").ToLowerInvariant();
            bool deleteOrig = settings.DeleteOriginal && hasFile;

            var sb = new StringBuilder();
            if (queue.Count == 1)
            {
                var item = queue[0];
                string od = targetFolder ?? Path.GetDirectoryName(item.FilePath);
                string bn = Path.GetFileNameWithoutExtension(item.DisplayName);
                string op = Path.Combine(od, bn + ext);
                if (item.FilePath != null && string.Equals(Path.GetFullPath(op), Path.GetFullPath(item.FilePath), StringComparison.OrdinalIgnoreCase))
                    op = Path.Combine(od, bn + "_converted" + ext);
                sb.AppendLine(string.Format(deleteOrig ? lang.ConfirmSingleDelete : lang.ConfirmSingleKeep, ext.ToUpperInvariant()));
                sb.AppendLine().AppendLine(lang.ConfirmSource + item.DisplayName).AppendLine(lang.ConfirmOutput + op);
            }
            else
            {
                sb.AppendLine(string.Format(deleteOrig ? lang.ConfirmMultiDelete : lang.ConfirmMultiKeep, queue.Count, ext.ToUpperInvariant())).AppendLine();
                int show = Math.Min(5, queue.Count);
                for (int i = 0; i < show; i++) sb.AppendLine("- " + queue[i].DisplayName);
                if (queue.Count > show) sb.AppendLine(string.Format(lang.ConfirmMore, queue.Count - show));
            }
            sb.AppendLine().Append(deleteOrig ? lang.ConfirmRecycleNote : lang.ConfirmKeepNote);

            if (System.Windows.Forms.MessageBox.Show(this, sb.ToString(), lang.ConfirmTitle, MessageBoxButtons.YesNo,
                deleteOrig ? MessageBoxIcon.Warning : MessageBoxIcon.Question,
                deleteOrig ? MessageBoxDefaultButton.Button2 : MessageBoxDefaultButton.Button1) != DialogResult.Yes) return;

            var remaining = new List<QueueItem>();
            int ok = 0, fail = 0;
            long inB = 0, outB = 0;
            string lastErr = null;

            progressBar.Minimum = 0; progressBar.Maximum = queue.Count; progressBar.Value = 0; progressBar.Visible = true;
            Cursor = System.Windows.Forms.Cursors.WaitCursor;
            try
            {
                int[] icoSizes = settings.GetIcoSizes();
                for (int i = 0; i < queue.Count; i++)
                {
                    var item = queue[i];
                    try
                    {
                        string od = targetFolder ?? Path.GetDirectoryName(item.FilePath);
                        string bn = Path.GetFileNameWithoutExtension(item.DisplayName);
                        string op = Path.Combine(od, bn + ext);
                        if (item.FilePath != null && string.Equals(Path.GetFullPath(op), Path.GetFullPath(item.FilePath), StringComparison.OrdinalIgnoreCase))
                            op = Path.Combine(od, bn + "_converted" + ext);

                        ImageConverterCore.SaveBitmapAs(item.Bitmap, op, ext, icoSizes, settings.CropIco, settings.JpegQuality, settings.ResizeMax);
                        var fi = new FileInfo(op);
                        if (!fi.Exists || fi.Length <= 0) throw new IOException("Empty output.");
                        inB += item.SourceBytes; outB += fi.Length;
                        if (settings.DeleteOriginal && item.FilePath != null && File.Exists(item.FilePath))
                            FileSystem.DeleteFile(item.FilePath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                        lastOutputFolder = od;
                        ok++;
                    }
                    catch (Exception ex) { fail++; lastErr = ex.Message; remaining.Add(item); }
                    progressBar.Value = i + 1;
                    System.Windows.Forms.Application.DoEvents();
                }
            }
            finally { Cursor = System.Windows.Forms.Cursors.Default; progressBar.Visible = false; }

            queue.Clear(); queueList.Items.Clear();
            for (int i = 0; i < remaining.Count; i++) { queue.Add(remaining[i]); queueList.Items.Add(remaining[i]); }
            if (queue.Count > 0) queueList.SelectedIndex = 0;

            if (fail > 0) SetStatus(string.Format(lang.DoneWithErrors, ok, fail) + (lastErr != null ? " - " + lastErr : ""));
            else if (ok > 0) SetStatus(string.Format(lang.DoneSummary, ok, ext.ToUpperInvariant(), FormatBytes(inB), FormatBytes(outB)));
            UpdateControls();
            RefreshPreview();
        }

        private static string FormatBytes(long b)
        {
            if (b < 1024) return b + " B";
            if (b < 1048576) return (b / 1024.0).ToString("0.#") + " KB";
            return (b / 1048576.0).ToString("0.##") + " MB";
        }
    }

    public static class ImageConverterCore
    {
        public static BitmapSource LoadBitmap(string path)
        {
            using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                return DecodeStream(s, string.Equals(Path.GetExtension(path), ".ico", StringComparison.OrdinalIgnoreCase));
        }

        public static BitmapSource LoadBitmapFromBytes(byte[] data)
        {
            using (var ms = new MemoryStream(data)) return DecodeStream(ms, false);
        }

        private static BitmapSource DecodeStream(Stream s, bool pickLargestIco)
        {
            var dec = BitmapDecoder.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            BitmapFrame best = dec.Frames[0];
            if (dec.Frames.Count > 1 && pickLargestIco)
            {
                int area = best.PixelWidth * best.PixelHeight;
                for (int i = 1; i < dec.Frames.Count; i++)
                {
                    int a = dec.Frames[i].PixelWidth * dec.Frames[i].PixelHeight;
                    if (a > area) { best = dec.Frames[i]; area = a; }
                }
            }
            BitmapSource res = ApplyExif(best);
            if (res.Format != PixelFormats.Pbgra32)
            {
                var c = new FormatConvertedBitmap(res, PixelFormats.Pbgra32, null, 0);
                c.Freeze();
                return c;
            }
            res.Freeze();
            return res;
        }

        public static void SaveBitmapAs(BitmapSource src, string outPath, string ext, int[] icoSizes, bool cropIco, int jpgQuality, int maxDim)
        {
            string fmt = (ext ?? ".ico").ToLowerInvariant();
            if (fmt == ".ico") { SaveIco(src, outPath, icoSizes, cropIco); return; }

            BitmapSource target = ResizeIfNeeded(src, maxDim);
            BitmapEncoder enc;
            switch (fmt)
            {
                case ".png": enc = new PngBitmapEncoder(); break;
                case ".jpg":
                case ".jpeg":
                    target = FlattenOnWhite(target);
                    var j = new JpegBitmapEncoder();
                    j.QualityLevel = Math.Max(10, Math.Min(100, jpgQuality));
                    enc = j;
                    break;
                case ".bmp": target = FlattenOnWhite(target); enc = new BmpBitmapEncoder(); break;
                case ".tif":
                case ".tiff": enc = new TiffBitmapEncoder(); break;
                case ".gif": enc = new GifBitmapEncoder(); break;
                default: throw new NotSupportedException("Unsupported format: " + fmt);
            }
            enc.Frames.Add(BitmapFrame.Create(target));
            using (var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None)) enc.Save(fs);
        }

        private static BitmapSource ResizeIfNeeded(BitmapSource src, int maxDim)
        {
            if (maxDim <= 0) return src;
            int w = src.PixelWidth, h = src.PixelHeight;
            if (w <= maxDim && h <= maxDim) return src;
            double sc = (double)maxDim / Math.Max(w, h);
            int nw = Math.Max(1, (int)Math.Round(w * sc)), nh = Math.Max(1, (int)Math.Round(h * sc));
            var v = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
            using (var ctx = v.RenderOpen()) ctx.DrawImage(src, new Rect(0, 0, nw, nh));
            var rtb = new RenderTargetBitmap(nw, nh, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(v); rtb.Freeze();
            return rtb;
        }

        private static BitmapSource FlattenOnWhite(BitmapSource src)
        {
            var v = new DrawingVisual();
            using (var ctx = v.RenderOpen())
            {
                ctx.DrawRectangle(System.Windows.Media.Brushes.White, null, new Rect(0, 0, src.PixelWidth, src.PixelHeight));
                ctx.DrawImage(src, new Rect(0, 0, src.PixelWidth, src.PixelHeight));
            }
            var rtb = new RenderTargetBitmap(src.PixelWidth, src.PixelHeight, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(v); rtb.Freeze();
            var bgr = new FormatConvertedBitmap(rtb, PixelFormats.Bgr32, null, 0);
            bgr.Freeze();
            return bgr;
        }

        private static void SaveIco(BitmapSource src, string outPath, int[] sizes, bool crop)
        {
            var frames = new List<byte[]>(sizes.Length);
            for (int i = 0; i < sizes.Length; i++) frames.Add(RenderPreviewPng(src, sizes[i], crop, false));
            using (var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write((ushort)0); bw.Write((ushort)1); bw.Write((ushort)sizes.Length);
                int off = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte d = sizes[i] >= 256 ? (byte)0 : (byte)sizes[i];
                    bw.Write(d); bw.Write(d); bw.Write((byte)0); bw.Write((byte)0);
                    bw.Write((ushort)1); bw.Write((ushort)32);
                    bw.Write((uint)frames[i].Length); bw.Write((uint)off);
                    off += frames[i].Length;
                }
                for (int i = 0; i < frames.Count; i++) bw.Write(frames[i]);
            }
        }

        private static BitmapSource ApplyExif(BitmapFrame f)
        {
            try
            {
                var m = f.Metadata as BitmapMetadata;
                if (m != null && m.ContainsQuery("/app1/ifd/{ushort=274}"))
                {
                    object v = m.GetQuery("/app1/ifd/{ushort=274}");
                    if (v is ushort)
                    {
                        Transform t = null;
                        switch ((ushort)v)
                        {
                            case 2: t = new ScaleTransform(-1, 1); break;
                            case 3: t = new RotateTransform(180); break;
                            case 4: t = new ScaleTransform(1, -1); break;
                            case 5: var g5 = new TransformGroup(); g5.Children.Add(new RotateTransform(90)); g5.Children.Add(new ScaleTransform(-1, 1)); t = g5; break;
                            case 6: t = new RotateTransform(90); break;
                            case 7: var g7 = new TransformGroup(); g7.Children.Add(new RotateTransform(90)); g7.Children.Add(new ScaleTransform(1, -1)); t = g7; break;
                            case 8: t = new RotateTransform(270); break;
                        }
                        if (t != null) { var tb = new TransformedBitmap(f, t); tb.Freeze(); return tb; }
                    }
                }
            }
            catch { }
            return f;
        }

        public static byte[] RenderPreviewPng(BitmapSource src, int size, bool crop, bool flat)
        {
            int w = src.PixelWidth, h = src.PixelHeight;
            var v = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
            using (var ctx = v.RenderOpen())
            {
                double sc = crop ? Math.Max((double)size / w, (double)size / h) : Math.Min((double)size / w, (double)size / h);
                double dw = w * sc, dh = h * sc;
                double x = (size - dw) / 2.0, y = (size - dh) / 2.0;
                if (crop) ctx.PushClip(new RectangleGeometry(new Rect(0, 0, size, size)));
                if (flat) ctx.DrawRectangle(System.Windows.Media.Brushes.White, null, new Rect(0, 0, size, size));
                ctx.DrawImage(src, new Rect(x, y, dw, dh));
                if (crop) ctx.Pop();
            }
            var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(v); rtb.Freeze();
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var ms = new MemoryStream()) { enc.Save(ms); return ms.ToArray(); }
        }
    }
}
