using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PDFPack
{
    public class PdfMainForm : Form
    {
        private Panel tabBar;
        private Button tabMerge;
        private Button tabSplit;
        private Button tabImagesToPdf;
        private Button tabPdfToImages;

        private Panel panelMerge;
        private Panel panelSplit;
        private Panel panelImg2Pdf;
        private Panel panelPdf2Img;

        private ListView lvMerge;
        private ComboBox cmbRotate;
        private ListView lvImg;
        private ComboBox cmbPageSize;
        private NumericUpDown numMargin;

        private TextBox txtSplitFile;
        private Label lblSplitInfo;
        private TextBox txtSplitRange;
        private RadioButton rbSplitRange;
        private RadioButton rbSplitSingle;

        private TextBox txtPdf2ImgFile;
        private Label lblPdf2ImgInfo;
        private ComboBox cmbDpi;
        private ComboBox cmbImgFmt;

        private Label lblStatus;
        private float scale = 1.0f;

        private static readonly Color BgDark = Color.FromArgb(14, 20, 27);
        private static readonly Color PanelDark = Color.FromArgb(24, 28, 36);
        private static readonly Color CardDark = Color.FromArgb(28, 34, 45);
        private static readonly Color BorderDark = Color.FromArgb(46, 54, 68);
        private static readonly Color Cyan = Color.FromArgb(0, 229, 255);
        private static readonly Color Emerald = Color.FromArgb(52, 211, 153);
        private static readonly Color Amber = Color.FromArgb(255, 145, 0);

        public PdfMainForm()
        {
            InitializeComponent();
        }

        private int S(float px) { return (int)Math.Round(px * scale); }

        public static Icon LoadAppIcon()
        {
            try
            {
                Icon ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ico != null) return ico;
            }
            catch { }
            return SystemIcons.Application;
        }

        private void InitializeComponent()
        {
            IntPtr unused = Handle;
            scale = Math.Max(1.0f, NativeMethods.GetWindowDpiScale(Handle));

            Text = "PDFPack by GrafiGrow - Offline PDF Merger, Splitter & Converter";
            Font = new Font("Segoe UI", 9.5f);
            Size = new Size(S(940), S(660));
            MinimumSize = new Size(S(820), S(560));
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = Color.FromArgb(238, 240, 246);
            Icon = LoadAppIcon();
            AllowDrop = true;

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = S(70);
            header.BackColor = PanelDark;
            Controls.Add(header);

            Label lblTitle = new Label();
            lblTitle.Text = "PDFPack Studio";
            lblTitle.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(S(20), S(10));
            header.Controls.Add(lblTitle);

            Label lblTag = new Label();
            lblTag.Text = "100% offline PDF tools — your bank statements, IDs, and documents never leave your PC.";
            lblTag.Font = new Font("Segoe UI", 9f);
            lblTag.ForeColor = Cyan;
            lblTag.AutoSize = true;
            lblTag.Location = new Point(S(20), S(40));
            header.Controls.Add(lblTag);

            tabBar = new Panel();
            tabBar.Dock = DockStyle.Top;
            tabBar.Height = S(44);
            tabBar.BackColor = BgDark;
            Controls.Add(tabBar);

            tabMerge = MakeTabBtn("1. Merge PDFs", S(20), true);
            tabSplit = MakeTabBtn("2. Split / Extract", S(194), false);
            tabImagesToPdf = MakeTabBtn("3. Images to PDF", S(368), false);
            tabPdfToImages = MakeTabBtn("4. PDF to Images", S(542), false);

            tabMerge.Click += (s, e) => SwitchTab(0);
            tabSplit.Click += (s, e) => SwitchTab(1);
            tabImagesToPdf.Click += (s, e) => SwitchTab(2);
            tabPdfToImages.Click += (s, e) => SwitchTab(3);
            tabBar.Controls.Add(tabMerge);
            tabBar.Controls.Add(tabSplit);
            tabBar.Controls.Add(tabImagesToPdf);
            tabBar.Controls.Add(tabPdfToImages);

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = S(46);
            footer.BackColor = PanelDark;
            Controls.Add(footer);

            lblStatus = new Label();
            lblStatus.Text = "Ready — zero file limits, zero watermarks, zero internet uploads.";
            lblStatus.ForeColor = Emerald;
            lblStatus.Font = new Font("Segoe UI", 9f);
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(S(20), S(14));
            footer.Controls.Add(lblStatus);

            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            host.BackColor = BgDark;
            host.Padding = new Padding(S(20), S(8), S(20), S(10));
            Controls.Add(host);

            host.BringToFront();
            Controls.SetChildIndex(tabBar, 1);
            Controls.SetChildIndex(header, 2);
            Controls.SetChildIndex(footer, 3);

            BuildMergePanel(host);
            BuildSplitPanel(host);
            BuildImagesToPdfPanel(host);
            BuildPdfToImagesPanel(host);
            SwitchTab(0);
        }

        private void BuildMergePanel(Panel host)
        {
            panelMerge = new Panel();
            panelMerge.Dock = DockStyle.Fill;
            panelMerge.BackColor = BgDark;
            host.Controls.Add(panelMerge);

            Label hint = new Label();
            hint.Text = "Add PDFs in the order you want. Double-click or edit a page range (e.g. '1-3, 5') to include specific pages.";
            hint.ForeColor = Color.FromArgb(180, 190, 205);
            hint.AutoSize = true;
            hint.Location = new Point(0, S(4));
            panelMerge.Controls.Add(hint);

            lvMerge = new ListView();
            lvMerge.View = View.Details;
            lvMerge.FullRowSelect = true;
            lvMerge.GridLines = true;
            lvMerge.BackColor = PanelDark;
            lvMerge.ForeColor = Color.White;
            lvMerge.Font = new Font("Segoe UI", 9.5f);
            lvMerge.Location = new Point(0, S(30));
            lvMerge.Size = new Size(S(884), S(370));
            lvMerge.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lvMerge.Columns.Add("#", S(45));
            lvMerge.Columns.Add("PDF File Name", S(280));
            lvMerge.Columns.Add("Pages", S(75));
            lvMerge.Columns.Add("Size", S(95));
            lvMerge.Columns.Add("Page Range (editable)", S(150));
            lvMerge.Columns.Add("Path", S(220));
            lvMerge.DoubleClick += (s, e) => EditMergePageRange();
            panelMerge.Controls.Add(lvMerge);
            IntPtr h = lvMerge.Handle;

            int y = S(412);
            Button btnAdd = MakeBtn("+ Add PDFs...", 0, y, S(125), S(34), Color.FromArgb(37, 99, 235), Color.White);
            btnAdd.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnAdd.Click += (s, e) => AddMergePdfs();
            panelMerge.Controls.Add(btnAdd);

            Button btnUp = MakeBtn("Move Up", S(132), y, S(90), S(34), CardDark, Color.White);
            btnUp.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnUp.Click += (s, e) => MoveListItem(lvMerge, -1);
            panelMerge.Controls.Add(btnUp);

            Button btnDown = MakeBtn("Move Down", S(228), y, S(96), S(34), CardDark, Color.White);
            btnDown.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnDown.Click += (s, e) => MoveListItem(lvMerge, 1);
            panelMerge.Controls.Add(btnDown);

            Button btnRem = MakeBtn("Remove", S(330), y, S(86), S(34), CardDark, Color.White);
            btnRem.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnRem.Click += (s, e) => RemoveSelected(lvMerge);
            panelMerge.Controls.Add(btnRem);

            Label lblRot = new Label();
            lblRot.Text = "Rotate:";
            lblRot.ForeColor = Color.FromArgb(190, 200, 215);
            lblRot.AutoSize = true;
            lblRot.Location = new Point(S(435), y + S(8));
            lblRot.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            panelMerge.Controls.Add(lblRot);

            cmbRotate = new ComboBox();
            cmbRotate.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbRotate.BackColor = CardDark;
            cmbRotate.ForeColor = Color.White;
            cmbRotate.Items.AddRange(new object[] { "None (0°)", "90° CW", "180°", "270° CW" });
            cmbRotate.SelectedIndex = 0;
            cmbRotate.Location = new Point(S(490), y + S(4));
            cmbRotate.Width = S(105);
            cmbRotate.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            panelMerge.Controls.Add(cmbRotate);

            Button btnMergeGo = MakeBtn("Merge & Save PDF...", S(684), y, S(200), S(34), Color.FromArgb(16, 185, 129), Color.Black);
            btnMergeGo.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnMergeGo.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnMergeGo.Click += (s, e) => RunMerge();
            panelMerge.Controls.Add(btnMergeGo);
        }

        private void BuildSplitPanel(Panel host)
        {
            panelSplit = new Panel();
            panelSplit.Dock = DockStyle.Fill;
            panelSplit.BackColor = BgDark;
            host.Controls.Add(panelSplit);

            Panel card = new Panel();
            card.Location = new Point(0, S(8));
            card.Size = new Size(S(884), S(290));
            card.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            card.BackColor = PanelDark;
            panelSplit.Controls.Add(card);

            Label l1 = new Label { Text = "Select Source PDF:", ForeColor = Color.White, Font = new Font("Segoe UI", 10f, FontStyle.Bold), AutoSize = true, Location = new Point(S(20), S(20)) };
            card.Controls.Add(l1);

            txtSplitFile = new TextBox { ReadOnly = true, BackColor = CardDark, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Location = new Point(S(20), S(48)), Width = S(710) };
            txtSplitFile.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            card.Controls.Add(txtSplitFile);

            Button btnPick = MakeBtn("Browse PDF...", S(742), S(46), S(120), S(30), Color.FromArgb(37, 99, 235), Color.White);
            btnPick.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPick.Click += (s, e) => PickSinglePdf(txtSplitFile, lblSplitInfo);
            card.Controls.Add(btnPick);

            lblSplitInfo = new Label { Text = "No file selected.", ForeColor = Cyan, AutoSize = true, Location = new Point(S(20), S(82)) };
            card.Controls.Add(lblSplitInfo);

            rbSplitRange = new RadioButton { Text = "Extract selected page range into one PDF (e.g. 1-3, 5, 8-10):", ForeColor = Color.White, Checked = true, AutoSize = true, Location = new Point(S(20), S(124)) };
            card.Controls.Add(rbSplitRange);

            txtSplitRange = new TextBox { Text = "1", BackColor = CardDark, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Location = new Point(S(42), S(152)), Width = S(300) };
            card.Controls.Add(txtSplitRange);

            rbSplitSingle = new RadioButton { Text = "Split EVERY page into its own separate PDF file (1_page_001.pdf, ...)", ForeColor = Color.White, AutoSize = true, Location = new Point(S(20), S(196)) };
            card.Controls.Add(rbSplitSingle);

            Button btnSplitGo = MakeBtn("Split / Extract PDF...", S(20), S(238), S(210), S(36), Color.FromArgb(16, 185, 129), Color.Black);
            btnSplitGo.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnSplitGo.Click += (s, e) => RunSplit();
            card.Controls.Add(btnSplitGo);
        }

        private void BuildImagesToPdfPanel(Panel host)
        {
            panelImg2Pdf = new Panel();
            panelImg2Pdf.Dock = DockStyle.Fill;
            panelImg2Pdf.BackColor = BgDark;
            host.Controls.Add(panelImg2Pdf);

            Label hint = new Label();
            hint.Text = "Combine JPG, PNG, BMP, or TIFF photos/scans into a single PDF document cleanly.";
            hint.ForeColor = Color.FromArgb(180, 190, 205);
            hint.AutoSize = true;
            hint.Location = new Point(0, S(4));
            panelImg2Pdf.Controls.Add(hint);

            lvImg = new ListView();
            lvImg.View = View.Details;
            lvImg.FullRowSelect = true;
            lvImg.GridLines = true;
            lvImg.BackColor = PanelDark;
            lvImg.ForeColor = Color.White;
            lvImg.Font = new Font("Segoe UI", 9.5f);
            lvImg.Location = new Point(0, S(30));
            lvImg.Size = new Size(S(884), S(370));
            lvImg.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lvImg.Columns.Add("#", S(45));
            lvImg.Columns.Add("Image File", S(300));
            lvImg.Columns.Add("Size", S(105));
            lvImg.Columns.Add("Full Path", S(410));
            panelImg2Pdf.Controls.Add(lvImg);
            IntPtr h = lvImg.Handle;

            int y = S(412);
            Button btnAddImg = MakeBtn("+ Add Images...", 0, y, S(130), S(34), Color.FromArgb(37, 99, 235), Color.White);
            btnAddImg.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnAddImg.Click += (s, e) => AddImages();
            panelImg2Pdf.Controls.Add(btnAddImg);

            Button btnUp = MakeBtn("Up", S(136), y, S(64), S(34), CardDark, Color.White);
            btnUp.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnUp.Click += (s, e) => MoveListItem(lvImg, -1);
            panelImg2Pdf.Controls.Add(btnUp);

            Button btnDown = MakeBtn("Down", S(206), y, S(68), S(34), CardDark, Color.White);
            btnDown.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnDown.Click += (s, e) => MoveListItem(lvImg, 1);
            panelImg2Pdf.Controls.Add(btnDown);

            Button btnRem = MakeBtn("Remove", S(280), y, S(82), S(34), CardDark, Color.White);
            btnRem.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnRem.Click += (s, e) => RemoveSelected(lvImg);
            panelImg2Pdf.Controls.Add(btnRem);

            Label lblPage = new Label { Text = "Page:", ForeColor = Color.FromArgb(190, 200, 215), AutoSize = true, Location = new Point(S(374), y + S(8)), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            panelImg2Pdf.Controls.Add(lblPage);

            cmbPageSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = CardDark, ForeColor = Color.White, Location = new Point(S(418), y + S(4)), Width = S(115), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            cmbPageSize.Items.AddRange(new object[] { "Fit to Image", "A4", "US Letter" });
            cmbPageSize.SelectedIndex = 1;
            panelImg2Pdf.Controls.Add(cmbPageSize);

            Label lblMargin = new Label { Text = "Margin:", ForeColor = Color.FromArgb(190, 200, 215), AutoSize = true, Location = new Point(S(542), y + S(8)), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            panelImg2Pdf.Controls.Add(lblMargin);

            numMargin = new NumericUpDown { Minimum = 0, Maximum = 72, Value = 18, BackColor = CardDark, ForeColor = Color.White, Location = new Point(S(598), y + S(4)), Width = S(55), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            panelImg2Pdf.Controls.Add(numMargin);

            Button btnCreate = MakeBtn("Create PDF...", S(684), y, S(200), S(34), Color.FromArgb(16, 185, 129), Color.Black);
            btnCreate.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnCreate.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnCreate.Click += (s, e) => RunImagesToPdf();
            panelImg2Pdf.Controls.Add(btnCreate);
        }

        private void BuildPdfToImagesPanel(Panel host)
        {
            panelPdf2Img = new Panel();
            panelPdf2Img.Dock = DockStyle.Fill;
            panelPdf2Img.BackColor = BgDark;
            host.Controls.Add(panelPdf2Img);

            Panel card = new Panel();
            card.Location = new Point(0, S(8));
            card.Size = new Size(S(884), S(260));
            card.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            card.BackColor = PanelDark;
            panelPdf2Img.Controls.Add(card);

            Label l1 = new Label { Text = "Select PDF to Render as Images:", ForeColor = Color.White, Font = new Font("Segoe UI", 10f, FontStyle.Bold), AutoSize = true, Location = new Point(S(20), S(20)) };
            card.Controls.Add(l1);

            txtPdf2ImgFile = new TextBox { ReadOnly = true, BackColor = CardDark, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Location = new Point(S(20), S(48)), Width = S(710) };
            txtPdf2ImgFile.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            card.Controls.Add(txtPdf2ImgFile);

            Button btnPick = MakeBtn("Browse PDF...", S(742), S(46), S(120), S(30), Color.FromArgb(37, 99, 235), Color.White);
            btnPick.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPick.Click += (s, e) => PickSinglePdf(txtPdf2ImgFile, lblPdf2ImgInfo);
            card.Controls.Add(btnPick);

            lblPdf2ImgInfo = new Label { Text = "Offline Chromium PDFium renderer ready (zero upload).", ForeColor = Cyan, AutoSize = true, Location = new Point(S(20), S(82)) };
            card.Controls.Add(lblPdf2ImgInfo);

            Label lDpi = new Label { Text = "Resolution:", ForeColor = Color.White, AutoSize = true, Location = new Point(S(20), S(128)) };
            card.Controls.Add(lDpi);

            cmbDpi = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = CardDark, ForeColor = Color.White, Location = new Point(S(110), S(124)), Width = S(140) };
            cmbDpi.Items.AddRange(new object[] { "150 DPI (Fast)", "200 DPI (Sharp)", "300 DPI (Print)" });
            cmbDpi.SelectedIndex = 1;
            card.Controls.Add(cmbDpi);

            Label lFmt = new Label { Text = "Format:", ForeColor = Color.White, AutoSize = true, Location = new Point(S(275), S(128)) };
            card.Controls.Add(lFmt);

            cmbImgFmt = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = CardDark, ForeColor = Color.White, Location = new Point(S(338), S(124)), Width = S(120) };
            cmbImgFmt.Items.AddRange(new object[] { "PNG", "JPEG" });
            cmbImgFmt.SelectedIndex = 0;
            card.Controls.Add(cmbImgFmt);

            Button btnExportImg = MakeBtn("Export Pages as Images...", S(20), S(188), S(230), S(36), Color.FromArgb(16, 185, 129), Color.Black);
            btnExportImg.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnExportImg.Enabled = PdfEngine.SupportsPdfToImages;
            btnExportImg.Click += (s, e) => RunPdfToImages();
            card.Controls.Add(btnExportImg);
        }

        private Button MakeBtn(string text, int x, int y, int w, int h, Color back, Color fore)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = BorderDark;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Cursor = Cursors.Hand;
            return b;
        }

        private Button MakeTabBtn(string text, int x, bool active)
        {
            Button b = MakeBtn(text, x, S(6), S(166), S(32), active ? PanelDark : BgDark, active ? Cyan : Color.FromArgb(160, 170, 185));
            b.Font = new Font("Segoe UI", 9.5f, active ? FontStyle.Bold : FontStyle.Regular);
            return b;
        }

        public void SwitchTab(int idx)
        {
            panelMerge.Visible = (idx == 0);
            panelSplit.Visible = (idx == 1);
            panelImg2Pdf.Visible = (idx == 2);
            panelPdf2Img.Visible = (idx == 3);

            StyleTab(tabMerge, idx == 0);
            StyleTab(tabSplit, idx == 1);
            StyleTab(tabImagesToPdf, idx == 2);
            StyleTab(tabPdfToImages, idx == 3);
        }

        private void StyleTab(Button b, bool active)
        {
            b.BackColor = active ? PanelDark : BgDark;
            b.ForeColor = active ? Cyan : Color.FromArgb(160, 170, 185);
            b.Font = new Font("Segoe UI", 9.5f, active ? FontStyle.Bold : FontStyle.Regular);
        }

        public void LoadMergePdfs(string[] paths)
        {
            if (paths == null) return;
            foreach (string p in paths)
            {
                try
                {
                    PdfFileEntry entry = PdfEngine.InspectPdf(p);
                    ListViewItem item = new ListViewItem((lvMerge.Items.Count + 1).ToString());
                    item.SubItems.Add(entry.FileName);
                    item.SubItems.Add(entry.PageCount.ToString());
                    item.SubItems.Add(PdfEngine.FormatBytes(entry.FileBytes));
                    item.SubItems.Add(entry.PageRange);
                    item.SubItems.Add(entry.FullPath);
                    item.Tag = entry;
                    lvMerge.Items.Add(item);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Could not open '" + Path.GetFileName(p) + "': " + ex.Message, "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            Renumber(lvMerge);
            lblStatus.Text = string.Format("Loaded {0} PDF file(s) ready to merge.", lvMerge.Items.Count);
        }

        public void LoadImagesList(string[] paths)
        {
            if (paths == null) return;
            foreach (string p in paths)
            {
                FileInfo fi = new FileInfo(p);
                ListViewItem item = new ListViewItem((lvImg.Items.Count + 1).ToString());
                item.SubItems.Add(fi.Name);
                item.SubItems.Add(PdfEngine.FormatBytes(fi.Length));
                item.SubItems.Add(fi.FullName);
                item.Tag = fi.FullName;
                lvImg.Items.Add(item);
            }
            Renumber(lvImg);
            lblStatus.Text = string.Format("Loaded {0} image(s) ready to pack into PDF.", lvImg.Items.Count);
        }

        private void AddMergePdfs()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "PDF Files (*.pdf)|*.pdf";
                dlg.Multiselect = true;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    LoadMergePdfs(dlg.FileNames);
                }
            }
        }

        private void AddImages()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.tiff";
                dlg.Multiselect = true;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    LoadImagesList(dlg.FileNames);
                }
            }
        }

        public void LoadSplitPdf(string path)
        {
            LoadSinglePdf(path, txtSplitFile, lblSplitInfo);
        }

        public void LoadPdfToImg(string path)
        {
            LoadSinglePdf(path, txtPdf2ImgFile, lblPdf2ImgInfo);
        }

        private void LoadSinglePdf(string path, TextBox targetBox, Label infoLbl)
        {
            try
            {
                PdfFileEntry entry = PdfEngine.InspectPdf(path);
                targetBox.Text = entry.FullPath;
                infoLbl.Text = string.Format("{0} · {1} page(s) · {2}", entry.FileName, entry.PageCount, PdfEngine.FormatBytes(entry.FileBytes));
                if (targetBox == txtSplitFile) txtSplitRange.Text = "1-" + entry.PageCount;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not inspect PDF: " + ex.Message, "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void PickSinglePdf(TextBox targetBox, Label infoLbl)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "PDF Files (*.pdf)|*.pdf";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    LoadSinglePdf(dlg.FileName, targetBox, infoLbl);
                }
            }
        }

        private void EditMergePageRange()
        {
            if (lvMerge.SelectedItems.Count == 0) return;
            ListViewItem item = lvMerge.SelectedItems[0];
            PdfFileEntry entry = item.Tag as PdfFileEntry;
            if (entry == null) return;

            using (Form prompt = new Form())
            {
                prompt.Text = "Page Range - " + entry.FileName;
                prompt.Size = new Size(S(380), S(160));
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.BackColor = PanelDark;
                prompt.ForeColor = Color.White;
                prompt.FormBorderStyle = FormBorderStyle.FixedDialog;
                prompt.MaximizeBox = false;
                prompt.MinimizeBox = false;

                Label l = new Label { Text = string.Format("Enter pages (1-{0}, e.g. '1-3, 5'):", entry.PageCount), AutoSize = true, Location = new Point(S(16), S(16)) };
                TextBox tb = new TextBox { Text = entry.PageRange, BackColor = CardDark, ForeColor = Color.White, Location = new Point(S(16), S(42)), Width = S(330) };
                Button ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(S(266), S(78)), Size = new Size(S(80), S(30)) };
                prompt.Controls.AddRange(new Control[] { l, tb, ok });
                prompt.AcceptButton = ok;

                if (prompt.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        PdfEngine.ParsePageRange(tb.Text, entry.PageCount);
                        entry.PageRange = tb.Text.Trim();
                        item.SubItems[4].Text = entry.PageRange;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, ex.Message, "Invalid Range", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void MoveListItem(ListView lv, int delta)
        {
            if (lv.SelectedIndices.Count == 0) return;
            int idx = lv.SelectedIndices[0];
            int target = idx + delta;
            if (target < 0 || target >= lv.Items.Count) return;
            ListViewItem item = lv.Items[idx];
            lv.Items.RemoveAt(idx);
            lv.Items.Insert(target, item);
            item.Selected = true;
            Renumber(lv);
        }

        private void RemoveSelected(ListView lv)
        {
            while (lv.SelectedIndices.Count > 0)
            {
                lv.Items.RemoveAt(lv.SelectedIndices[0]);
            }
            Renumber(lv);
        }

        private void Renumber(ListView lv)
        {
            for (int i = 0; i < lv.Items.Count; i++)
            {
                lv.Items[i].Text = (i + 1).ToString();
            }
        }

        private void RunMerge()
        {
            if (lvMerge.Items.Count == 0)
            {
                MessageBox.Show(this, "Add at least one PDF file first.", "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog { Filter = "PDF Files (*.pdf)|*.pdf", FileName = "Merged.pdf" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                List<PdfFileEntry> list = new List<PdfFileEntry>();
                foreach (ListViewItem item in lvMerge.Items)
                {
                    PdfFileEntry e = item.Tag as PdfFileEntry;
                    if (e != null) list.Add(e);
                }
                int rot = cmbRotate.SelectedIndex * 90;
                try
                {
                    int pages = PdfEngine.MergePdfs(list, dlg.FileName, rot);
                    lblStatus.Text = string.Format("Merged {0} page(s) -> {1}", pages, Path.GetFileName(dlg.FileName));
                    MessageBox.Show(this, string.Format("Successfully saved {0} page(s) to:\r\n{1}", pages, dlg.FileName), "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Merge failed: " + ex.Message, "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void RunSplit()
        {
            string src = txtSplitFile.Text;
            if (string.IsNullOrEmpty(src) || !File.Exists(src))
            {
                MessageBox.Show(this, "Choose a source PDF first.", "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                if (rbSplitRange.Checked)
                {
                    using (SaveFileDialog dlg = new SaveFileDialog { Filter = "PDF Files (*.pdf)|*.pdf", FileName = Path.GetFileNameWithoutExtension(src) + "_extracted.pdf" })
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK) return;
                        PdfFileEntry entry = PdfEngine.InspectPdf(src);
                        entry.PageRange = txtSplitRange.Text;
                        int count = PdfEngine.MergePdfs(new[] { entry }, dlg.FileName, 0);
                        lblStatus.Text = string.Format("Extracted {0} page(s) -> {1}", count, Path.GetFileName(dlg.FileName));
                        MessageBox.Show(this, string.Format("Extracted {0} page(s) to:\r\n{1}", count, dlg.FileName), "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    using (FolderBrowserDialog fbd = new FolderBrowserDialog { Description = "Choose folder for individual PDF pages" })
                    {
                        if (fbd.ShowDialog(this) != DialogResult.OK) return;
                        List<string> files = PdfEngine.SplitIntoSinglePages(src, fbd.SelectedPath, Path.GetFileNameWithoutExtension(src));
                        lblStatus.Text = string.Format("Split into {0} single-page PDF file(s).", files.Count);
                        MessageBox.Show(this, string.Format("Created {0} PDF files in:\r\n{1}", files.Count, fbd.SelectedPath), "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Split failed: " + ex.Message, "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RunImagesToPdf()
        {
            if (lvImg.Items.Count == 0)
            {
                MessageBox.Show(this, "Add at least one image first.", "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog { Filter = "PDF Files (*.pdf)|*.pdf", FileName = "Images_Packed.pdf" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                List<string> imgs = new List<string>();
                foreach (ListViewItem item in lvImg.Items)
                {
                    string p = item.Tag as string;
                    if (!string.IsNullOrEmpty(p)) imgs.Add(p);
                }
                ImagePageMode mode = ImagePageMode.A4;
                if (cmbPageSize.SelectedIndex == 0) mode = ImagePageMode.FitToImage;
                else if (cmbPageSize.SelectedIndex == 2) mode = ImagePageMode.Letter;

                try
                {
                    int pages = PdfEngine.ImagesToPdf(imgs, dlg.FileName, mode, (int)numMargin.Value);
                    lblStatus.Text = string.Format("Created {0}-page PDF -> {1}", pages, Path.GetFileName(dlg.FileName));
                    MessageBox.Show(this, string.Format("Saved {0}-page PDF to:\r\n{1}", pages, dlg.FileName), "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Conversion failed: " + ex.Message, "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void RunPdfToImages()
        {
            string src = txtPdf2ImgFile.Text;
            if (string.IsNullOrEmpty(src) || !File.Exists(src))
            {
                MessageBox.Show(this, "Choose a source PDF first.", "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (FolderBrowserDialog fbd = new FolderBrowserDialog { Description = "Choose folder for exported images" })
            {
                if (fbd.ShowDialog(this) != DialogResult.OK) return;
                int dpi = cmbDpi.SelectedIndex == 0 ? 150 : (cmbDpi.SelectedIndex == 2 ? 300 : 200);
                bool asJpg = (cmbImgFmt.SelectedIndex == 1);
                try
                {
                    List<string> files = PdfEngine.ExportPdfPagesToImages(src, fbd.SelectedPath, dpi, asJpg);
                    lblStatus.Text = string.Format("Exported {0} image(s) ({1} DPI).", files.Count, dpi);
                    MessageBox.Show(this, string.Format("Exported {0} image(s) to:\r\n{1}", files.Count, fbd.SelectedPath), "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Export failed: " + ex.Message, "PDFPack", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
