using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PDFPack
{
    public enum ImagePageMode
    {
        FitToImage = 0,
        A4 = 1,
        Letter = 2
    }

    public class PdfFileEntry
    {
        public string FullPath { get; set; }
        public string FileName { get; set; }
        public long FileBytes { get; set; }
        public int PageCount { get; set; }
        public string PageRange { get; set; }
    }

    public static class PdfEngine
    {
        private static readonly object PdfiumLock = new object();
        private static bool pdfiumInitialized = false;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpLibFileName);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDF_InitLibrary();

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr FPDF_LoadMemDocument(IntPtr dataBuf, int size, [MarshalAs(UnmanagedType.LPStr)] string password);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDF_CloseDocument(IntPtr document);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int FPDF_GetPageCount(IntPtr document);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr FPDF_LoadPage(IntPtr document, int pageIndex);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDF_ClosePage(IntPtr page);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern double FPDF_GetPageWidth(IntPtr page);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern double FPDF_GetPageHeight(IntPtr page);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr FPDFBitmap_CreateEx(int width, int height, int format, IntPtr firstScan, int stride);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDFBitmap_FillRect(IntPtr bitmap, int left, int top, int width, int height, uint color);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDF_RenderPageBitmap(IntPtr bitmap, IntPtr page, int startX, int startY, int sizeX, int sizeY, int rotate, int flags);

        [DllImport("pdfium.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDFBitmap_Destroy(IntPtr bitmap);

        public static bool SupportsPdfToImages
        {
            get { return true; }
        }

        private static void EnsurePdfiumInitialized()
        {
            if (pdfiumInitialized) return;
            lock (PdfiumLock)
            {
                if (pdfiumInitialized) return;
                string sideBySide = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdfium.dll");
                string dllPath = sideBySide;
                if (!File.Exists(dllPath))
                {
                    string cacheDir = Path.Combine(Path.GetTempPath(), "PDFPack_Native_1_0_0");
                    Directory.CreateDirectory(cacheDir);
                    dllPath = Path.Combine(cacheDir, "pdfium.dll");
                    if (!File.Exists(dllPath))
                    {
                        using (Stream res = Assembly.GetExecutingAssembly().GetManifestResourceStream("PDFPack.pdfium.dll.gz"))
                        {
                            if (res == null) throw new DllNotFoundException("Embedded pdfium.dll.gz resource was not found.");
                            string tmpPart = dllPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                            using (GZipStream gz = new GZipStream(res, CompressionMode.Decompress))
                            using (FileStream fs = new FileStream(tmpPart, FileMode.Create, FileAccess.Write, FileShare.None))
                            {
                                gz.CopyTo(fs);
                            }
                            try { File.Move(tmpPart, dllPath); }
                            catch { try { File.Delete(tmpPart); } catch { } }
                        }
                    }
                }
                IntPtr mod = LoadLibrary(dllPath);
                if (mod == IntPtr.Zero) throw new DllNotFoundException("Failed to load pdfium.dll from " + dllPath);
                FPDF_InitLibrary();
                pdfiumInitialized = true;
            }
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;
            if (bytes < 1024L) return bytes + " B";
            if (bytes < 1024L * 1024L) return string.Format("{0:0.0} KB", (double)bytes / 1024.0);
            if (bytes < 1024L * 1024L * 1024L) return string.Format("{0:0.00} MB", (double)bytes / (1024.0 * 1024.0));
            return string.Format("{0:0.00} GB", (double)bytes / (1024.0 * 1024.0 * 1024.0));
        }

        public static int GetPdfPageCount(string path)
        {
            using (PdfDocument doc = PdfReader.Open(path, PdfDocumentOpenMode.InformationOnly))
            {
                return doc.PageCount;
            }
        }

        public static PdfFileEntry InspectPdf(string path)
        {
            FileInfo fi = new FileInfo(path);
            int pages = GetPdfPageCount(path);
            PdfFileEntry entry = new PdfFileEntry();
            entry.FullPath = fi.FullName;
            entry.FileName = fi.Name;
            entry.FileBytes = fi.Length;
            entry.PageCount = pages;
            entry.PageRange = pages > 0 ? string.Format("1-{0}", pages) : "";
            return entry;
        }

        /// <summary>
        /// Parses ranges like "1-3, 5, 8-10" into 1-based sorted/ordered page numbers.
        /// Empty or "all" returns 1..maxPage.
        /// </summary>
        public static List<int> ParsePageRange(string rangeSpec, int maxPage)
        {
            List<int> pages = new List<int>();
            if (maxPage <= 0) return pages;

            if (string.IsNullOrEmpty(rangeSpec) || string.Equals(rangeSpec.Trim(), "all", StringComparison.OrdinalIgnoreCase))
            {
                for (int i = 1; i <= maxPage; i++) pages.Add(i);
                return pages;
            }

            string[] parts = rangeSpec.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string rawPart in parts)
            {
                string part = rawPart.Trim();
                if (string.IsNullOrEmpty(part)) continue;

                int dash = part.IndexOf('-');
                if (dash > 0)
                {
                    int start, end;
                    if (int.TryParse(part.Substring(0, dash).Trim(), out start) &&
                        int.TryParse(part.Substring(dash + 1).Trim(), out end))
                    {
                        if (start < 1) start = 1;
                        if (end > maxPage) end = maxPage;
                        if (start <= end)
                        {
                            for (int p = start; p <= end; p++) pages.Add(p);
                        }
                        else
                        {
                            for (int p = start; p >= end; p--) pages.Add(p);
                        }
                    }
                    else
                    {
                        throw new ArgumentException("Invalid page range token: " + part);
                    }
                }
                else
                {
                    int single;
                    if (!int.TryParse(part, out single))
                    {
                        throw new ArgumentException("Invalid page number: " + part);
                    }
                    if (single >= 1 && single <= maxPage)
                    {
                        pages.Add(single);
                    }
                }
            }

            if (pages.Count == 0)
            {
                throw new ArgumentException("No valid pages matched range '" + rangeSpec + "' (1-" + maxPage + ").");
            }
            return pages;
        }

        public static int MergePdfs(IList<PdfFileEntry> inputs, string outputPath, int rotateDegrees)
        {
            if (inputs == null || inputs.Count == 0) throw new ArgumentException("Add at least one PDF file.");
            using (PdfDocument output = new PdfDocument())
            {
                output.Info.Creator = "PDFPack by GrafiGrow";
                int totalPages = 0;

                foreach (PdfFileEntry entry in inputs)
                {
                    using (PdfDocument input = PdfReader.Open(entry.FullPath, PdfDocumentOpenMode.Import))
                    {
                        List<int> selected = ParsePageRange(entry.PageRange, input.PageCount);
                        foreach (int pageNum in selected)
                        {
                            PdfPage page = output.AddPage(input.Pages[pageNum - 1]);
                            if (rotateDegrees != 0)
                            {
                                page.Rotate = ((page.Rotate + rotateDegrees) % 360 + 360) % 360;
                            }
                            totalPages++;
                        }
                    }
                }

                output.Save(outputPath);
                return totalPages;
            }
        }

        public static List<string> SplitIntoSinglePages(string inputPath, string outputFolder, string filePrefix)
        {
            Directory.CreateDirectory(outputFolder);
            List<string> created = new List<string>();
            using (PdfDocument input = PdfReader.Open(inputPath, PdfDocumentOpenMode.Import))
            {
                string safePrefix = string.IsNullOrEmpty(filePrefix) ? "page" : filePrefix.Trim();
                for (int i = 0; i < input.PageCount; i++)
                {
                    using (PdfDocument single = new PdfDocument())
                    {
                        single.Info.Creator = "PDFPack by GrafiGrow";
                        single.AddPage(input.Pages[i]);
                        string outFile = Path.Combine(outputFolder, string.Format("{0}_page_{1:000}.pdf", safePrefix, i + 1));
                        single.Save(outFile);
                        created.Add(outFile);
                    }
                }
            }
            return created;
        }

        public static int ImagesToPdf(IList<string> imagePaths, string outputPath, ImagePageMode mode, int marginPt)
        {
            if (imagePaths == null || imagePaths.Count == 0) throw new ArgumentException("Add at least one image.");
            if (marginPt < 0) marginPt = 0;

            using (PdfDocument doc = new PdfDocument())
            {
                doc.Info.Creator = "PDFPack by GrafiGrow";

                foreach (string imgPath in imagePaths)
                {
                    // Normalize via System.Drawing.Bitmap to MemoryStream (PNG/JPEG) so all formats & DPI load cleanly
                    using (Image src = Image.FromFile(imgPath))
                    using (MemoryStream ms = new MemoryStream())
                    {
                        bool isJpg = imgPath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                                     imgPath.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase);
                        if (isJpg)
                        {
                            src.Save(ms, ImageFormat.Jpeg);
                        }
                        else
                        {
                            src.Save(ms, ImageFormat.Png);
                        }
                        ms.Position = 0;

                        using (XImage xImg = XImage.FromStream(ms))
                        {
                            PdfPage page = doc.AddPage();
                            double imgW = xImg.PointWidth;
                            double imgH = xImg.PointHeight;

                            if (mode == ImagePageMode.A4)
                            {
                                page.Size = PageSize.A4;
                                page.Orientation = imgW > imgH ? PageOrientation.Landscape : PageOrientation.Portrait;
                            }
                            else if (mode == ImagePageMode.Letter)
                            {
                                page.Size = PageSize.Letter;
                                page.Orientation = imgW > imgH ? PageOrientation.Landscape : PageOrientation.Portrait;
                            }
                            else
                            {
                                page.Width = XUnit.FromPoint(imgW + marginPt * 2);
                                page.Height = XUnit.FromPoint(imgH + marginPt * 2);
                            }

                            using (XGraphics gfx = XGraphics.FromPdfPage(page))
                            {
                                double availW = Math.Max(10, page.Width.Point - marginPt * 2);
                                double availH = Math.Max(10, page.Height.Point - marginPt * 2);
                                double scale = Math.Min(availW / imgW, availH / imgH);
                                double drawW = imgW * scale;
                                double drawH = imgH * scale;
                                double dx = (page.Width.Point - drawW) / 2.0;
                                double dy = (page.Height.Point - drawH) / 2.0;
                                gfx.DrawImage(xImg, dx, dy, drawW, drawH);
                            }
                        }
                    }
                }

                doc.Save(outputPath);
                return doc.PageCount;
            }
        }

        public static List<string> ExportPdfPagesToImages(string inputPdfPath, string outputFolder, int dpi, bool asJpg)
        {
            EnsurePdfiumInitialized();
            Directory.CreateDirectory(outputFolder);
            List<string> files = new List<string>();
            byte[] pdfBytes = File.ReadAllBytes(Path.GetFullPath(inputPdfPath));
            string baseName = Path.GetFileNameWithoutExtension(inputPdfPath);
            double scale = Math.Max(0.5, dpi / 72.0);

            lock (PdfiumLock)
            {
                GCHandle pinned = GCHandle.Alloc(pdfBytes, GCHandleType.Pinned);
                IntPtr doc = IntPtr.Zero;
                try
                {
                    doc = FPDF_LoadMemDocument(pinned.AddrOfPinnedObject(), pdfBytes.Length, null);
                    if (doc == IntPtr.Zero)
                    {
                        throw new InvalidOperationException("Could not open PDF document with PDFium (file may be password-protected or corrupt).");
                    }

                    int count = FPDF_GetPageCount(doc);
                    for (int i = 0; i < count; i++)
                    {
                        IntPtr page = FPDF_LoadPage(doc, i);
                        if (page == IntPtr.Zero) continue;
                        try
                        {
                            int w = Math.Max(64, (int)Math.Round(FPDF_GetPageWidth(page) * scale));
                            int h = Math.Max(64, (int)Math.Round(FPDF_GetPageHeight(page) * scale));

                            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                            {
                                BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                                IntPtr pbmp = IntPtr.Zero;
                                try
                                {
                                    // FPDFBitmap_BGRA = 4 matches PixelFormat.Format32bppArgb memory layout on little-endian x64
                                    pbmp = FPDFBitmap_CreateEx(w, h, 4, bd.Scan0, bd.Stride);
                                    if (pbmp == IntPtr.Zero) throw new OutOfMemoryException("PDFium failed to allocate render bitmap.");
                                    FPDFBitmap_FillRect(pbmp, 0, 0, w, h, 0xFFFFFFFF);
                                    FPDF_RenderPageBitmap(pbmp, page, 0, 0, w, h, 0, 0x10);
                                }
                                finally
                                {
                                    if (pbmp != IntPtr.Zero) FPDFBitmap_Destroy(pbmp);
                                    bmp.UnlockBits(bd);
                                }

                                string ext = asJpg ? ".jpg" : ".png";
                                string outPath = Path.Combine(outputFolder, string.Format("{0}_page_{1:000}{2}", baseName, i + 1, ext));
                                bmp.Save(outPath, asJpg ? ImageFormat.Jpeg : ImageFormat.Png);
                                files.Add(outPath);
                            }
                        }
                        finally
                        {
                            FPDF_ClosePage(page);
                        }
                    }
                }
                finally
                {
                    if (doc != IntPtr.Zero) FPDF_CloseDocument(doc);
                    if (pinned.IsAllocated) pinned.Free();
                }
            }
            return files;
        }
    }
}
