using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;

namespace PDFPack
{
    static class Program
    {
        private const string MutexName = "Local\\PDFPack_SingleInstance_Mutex_731942";

        [STAThread]
        static void Main(string[] args)
        {
            // Resolve embedded MIT PdfSharp.dll cleanly so PDFPack.exe remains a single self-contained file
            AppDomain.CurrentDomain.AssemblyResolve += (sender, resolveArgs) =>
            {
                AssemblyName an = new AssemblyName(resolveArgs.Name);
                if (string.Equals(an.Name, "PdfSharp", StringComparison.OrdinalIgnoreCase))
                {
                    using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("PDFPack.PdfSharp.dll"))
                    {
                        if (s != null)
                        {
                            byte[] raw = new byte[s.Length];
                            s.Read(raw, 0, raw.Length);
                            return Assembly.Load(raw);
                        }
                    }
                }
                return null;
            };

            RunEntry(args);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RunEntry(string[] args)
        {
            bool selfTest = false;
            string showcaseDir = null;
            List<string> preloadPdfs = new List<string>();
            int initialTab = 0;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (string.Equals(a, "--selftest", StringComparison.OrdinalIgnoreCase)) selfTest = true;
                    else if (string.Equals(a, "--showcase", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        showcaseDir = args[++i];
                    }
                    else if (string.Equals(a, "--tab", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        int.TryParse(args[++i], out initialTab);
                    }
                    else if (File.Exists(a) && a.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    {
                        preloadPdfs.Add(a);
                    }
                }
            }

            if (selfTest)
            {
                int rc = RunSelfTest();
                Console.Out.Flush();
                Environment.ExitCode = rc;
                return;
            }

            NativeMethods.EnableHighDpi();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool createdNew = false;
            Mutex mutex = null;
            try { mutex = new Mutex(true, MutexName, out createdNew); }
            catch { createdNew = true; }

            if (!createdNew && mutex != null)
            {
                return;
            }

            PdfMainForm form = new PdfMainForm();
            if (!string.IsNullOrEmpty(showcaseDir))
            {
                PopulateShowcase(form, showcaseDir);
            }
            else if (preloadPdfs.Count > 0)
            {
                form.LoadMergePdfs(preloadPdfs.ToArray());
            }
            if (initialTab >= 0 && initialTab <= 3) form.SwitchTab(initialTab);
            Application.Run(form);

            if (mutex != null)
            {
                try { mutex.ReleaseMutex(); } catch { }
                mutex.Dispose();
            }
        }

        private static void PopulateShowcase(PdfMainForm form, string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string img1 = Path.Combine(dir, "Scan_Invoice_2026_01.png");
                string img2 = Path.Combine(dir, "Receipt_Cloud_Backup.png");
                string img3 = Path.Combine(dir, "Whiteboard_Architecture.png");
                CreateSampleSheet(img1, Color.FromArgb(245, 248, 252), Color.FromArgb(0, 145, 200));
                CreateSampleSheet(img2, Color.FromArgb(248, 250, 246), Color.FromArgb(30, 175, 110));
                CreateSampleSheet(img3, Color.FromArgb(247, 245, 252), Color.FromArgb(120, 95, 210));

                string p1 = Path.Combine(dir, "Quarterly_Financial_Report_2026.pdf");
                string p2 = Path.Combine(dir, "Signed_Client_Agreement.pdf");
                string p3 = Path.Combine(dir, "Product_Architecture_Deck.pdf");

                PdfEngine.ImagesToPdf(new[] { img1, img2, img3, img1, img2, img3 }, p1, ImagePageMode.A4, 18);
                PdfEngine.ImagesToPdf(new[] { img2, img1 }, p2, ImagePageMode.A4, 18);
                PdfEngine.ImagesToPdf(new[] { img3, img1, img2, img3 }, p3, ImagePageMode.Letter, 14);

                form.LoadMergePdfs(new[] { p1, p2, p3 });
                form.LoadSplitPdf(p1);
                form.LoadImagesList(new[] { img1, img2, img3 });
                form.LoadPdfToImg(p3);
            }
            catch { }
        }

        private static void CreateSampleSheet(string path, Color bg, Color accent)
        {
            using (Bitmap b = new Bitmap(800, 1040))
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(bg);
                using (SolidBrush br = new SolidBrush(accent)) g.FillRectangle(br, 60, 60, 680, 18);
                using (SolidBrush ink = new SolidBrush(Color.FromArgb(200, 210, 224)))
                {
                    for (int y = 130; y < 920; y += 44) g.FillRectangle(ink, 60, y, (y % 88 == 0 ? 520 : 660), 14);
                }
                b.Save(path, ImageFormat.Png);
            }
        }

        private static int RunSelfTest()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "PDFPack_SelfTest_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tmp);
                string img1 = Path.Combine(tmp, "p1.png");
                string img2 = Path.Combine(tmp, "p2.png");
                using (Bitmap b1 = new Bitmap(400, 300))
                using (Graphics g = Graphics.FromImage(b1))
                {
                    g.Clear(Color.FromArgb(14, 20, 27));
                    b1.Save(img1, ImageFormat.Png);
                }
                using (Bitmap b2 = new Bitmap(300, 400))
                using (Graphics g = Graphics.FromImage(b2))
                {
                    g.Clear(Color.FromArgb(0, 229, 255));
                    b2.Save(img2, ImageFormat.Png);
                }

                string pdfA = Path.Combine(tmp, "a.pdf");
                string pdfB = Path.Combine(tmp, "b.pdf");
                string merged = Path.Combine(tmp, "merged.pdf");
                string splitDir = Path.Combine(tmp, "split");
                string imgOutDir = Path.Combine(tmp, "rendered");

                int pA = PdfEngine.ImagesToPdf(new[] { img1, img2 }, pdfA, ImagePageMode.A4, 18);
                int pB = PdfEngine.ImagesToPdf(new[] { img1 }, pdfB, ImagePageMode.FitToImage, 0);

                PdfFileEntry eA = PdfEngine.InspectPdf(pdfA);
                PdfFileEntry eB = PdfEngine.InspectPdf(pdfB);
                int mergedPages = PdfEngine.MergePdfs(new[] { eA, eB }, merged, 0);
                List<string> splitFiles = PdfEngine.SplitIntoSinglePages(merged, splitDir, "doc");

                bool renderOk = true;
                int renderedCount = 0;
                if (PdfEngine.SupportsPdfToImages)
                {
                    List<string> imgs = PdfEngine.ExportPdfPagesToImages(merged, imgOutDir, 150, false);
                    renderedCount = imgs.Count;
                    renderOk = (renderedCount == mergedPages);
                }

                Console.WriteLine("SELFTEST pdf_to_img_winrt=" + (PdfEngine.SupportsPdfToImages ? "YES" : "NO"));
                Console.WriteLine("SELFTEST img_to_pdf_pages=" + pA + "," + pB);
                Console.WriteLine("SELFTEST merged_pages=" + mergedPages);
                Console.WriteLine("SELFTEST split_files=" + splitFiles.Count);
                Console.WriteLine("SELFTEST rendered_images=" + renderedCount);

                bool ok = (pA == 2 && pB == 1 && mergedPages == 3 && splitFiles.Count == 3 && renderOk);
                Console.WriteLine("SELFTEST verdict=" + (ok ? "PASS" : "FAIL"));
                return ok ? 0 : 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine("SELFTEST error=" + ex.Message);
                return 1;
            }
            finally
            {
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            }
        }
    }
}
