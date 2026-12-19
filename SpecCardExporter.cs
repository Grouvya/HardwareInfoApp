using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace HardwareInfoApp
{
    public static class SpecCardExporter
    {
        public static void ExportPng(HardwareSnapshot s, BenchmarkResult bench, bool privacyMode, string outputPath)
        {
            const int w = 1200;
            const int h = 630;

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                // Deep dark Aero gradient background
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    new Rectangle(0, 0, w, h),
                    Color.FromArgb(255, 11, 18, 32),
                    Color.FromArgb(255, 22, 18, 42),
                    35f))
                {
                    g.FillRectangle(bg, 0, 0, w, h);
                }

                // Subtle top Aero gloss highlight
                using (LinearGradientBrush sheen = new LinearGradientBrush(
                    new Rectangle(0, 0, w, 180),
                    Color.FromArgb(30, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255),
                    90f))
                {
                    g.FillRectangle(sheen, 0, 0, w, 180);
                }

                using (Font fTitle = new Font("Segoe UI", 34, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fSub = new Font("Segoe UI", 16, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCat = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fVal = new Font("Segoe UI", 20, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fDetail = new Font("Segoe UI", 14, FontStyle.Regular, GraphicsUnit.Pixel))
                using (SolidBrush brWhite = new SolidBrush(Color.FromArgb(255, 248, 250, 252)))
                using (SolidBrush brMuted = new SolidBrush(Color.FromArgb(255, 148, 163, 184)))
                using (SolidBrush brAccent = new SolidBrush(Color.FromArgb(255, 96, 205, 255)))
                using (SolidBrush brGreen = new SolidBrush(Color.FromArgb(255, 52, 211, 153)))
                using (SolidBrush brPurple = new SolidBrush(Color.FromArgb(255, 167, 139, 250)))
                using (SolidBrush brAmber = new SolidBrush(Color.FromArgb(255, 251, 191, 36)))
                using (SolidBrush brCyan = new SolidBrush(Color.FromArgb(255, 34, 211, 238)))
                {
                    // Header
                    g.DrawString("Hardware Info — PC Specs", fTitle, brWhite, 44, 34);
                    string osLine = s.Os.Caption + " " + s.Os.DisplayVersion + "  •  Build " + s.Os.BuildNumber + "  •  " + s.Os.Architecture;
                    g.DrawString(osLine, fSub, brAccent, 46, 80);

                    // 6 Spec Cards (2 columns x 3 rows)
                    string cpuMain = s.Cpu.Name;
                    string cpuSub = string.Format("{0} Cores / {1} Threads  •  Max {2}  •  {3}", s.Cpu.PhysicalCores, s.Cpu.LogicalProcessors, HardwareCollector.FormatClockMhz(s.Cpu.MaxClockMhz), s.Cpu.Socket);

                    string gpuMain = s.Gpus.Count > 0 ? s.Gpus[0].Name : "N/A";
                    string gpuSub = s.Gpus.Count > 0
                        ? string.Format("VRAM: {0}  •  Driver {1}", HardwareCollector.FormatBytes(s.Gpus[0].VramBytes), s.Gpus[0].DriverVersion)
                        : "N/A";

                    string ramMain = HardwareCollector.FormatBytes(s.Memory.TotalBytes) + " RAM";
                    string ramSub = s.Memory.Modules.Count > 0
                        ? string.Format("{0}x {1} {2} @ {3} MHz ({4})", s.Memory.Modules.Count, HardwareCollector.FormatBytes(s.Memory.Modules[0].CapacityBytes), s.Memory.Modules[0].MemoryType, s.Memory.Modules[0].SpeedMhz, s.Memory.Modules[0].Manufacturer)
                        : (s.Memory.UsagePercent + "% used");

                    ulong totalDisk = 0;
                    foreach (PhysicalDiskInfo d in s.PhysicalDisks) totalDisk += d.SizeBytes;
                    string diskMain = s.PhysicalDisks.Count + " Drive(s) — " + HardwareCollector.FormatBytes(totalDisk);
                    string diskSub = s.PhysicalDisks.Count > 0
                        ? (s.PhysicalDisks[0].Model + " [" + s.PhysicalDisks[0].DriveKind + "]")
                        : "N/A";

                    string mbMain = (s.Motherboard.BoardManufacturer + " " + s.Motherboard.BoardProduct).Trim();
                    string mbSub = "BIOS " + s.Motherboard.BiosVersion + "  •  " + s.Motherboard.FirmwareType + "  •  Secure Boot: " + s.Motherboard.SecureBoot;

                    string sixthCat = bench != null ? "QUICK BENCHMARK SCORE" : "DISPLAY & SECURITY";
                    string sixthMain = bench != null
                        ? string.Format("Single {0:N0}  •  Multi {1:N0}", bench.SingleCoreScore, bench.MultiCoreScore)
                        : (s.Displays.Count > 0 ? (s.Displays[0].Name + " (" + s.Displays[0].Resolution + ")") : "Windows 11 Ready");
                    string sixthSub = bench != null
                        ? string.Format("Memory Bandwidth: {0:0.0} GB/s  •  {1} Threads", bench.MemoryBandwidthGbSec, bench.LogicalCores)
                        : ("TPM: " + s.Health.TpmStatus + "  •  HAGS: " + s.Health.HagsStatus);

                    DrawCard(g, 44,  128, 544, 134, "PROCESSOR",  cpuMain,   cpuSub,   brAccent, fCat, fVal, fDetail, brWhite, brMuted);
                    DrawCard(g, 612, 128, 544, 134, "GRAPHICS",   gpuMain,   gpuSub,   brPurple, fCat, fVal, fDetail, brWhite, brMuted);
                    DrawCard(g, 44,  280, 544, 134, "MEMORY",     ramMain,   ramSub,   brGreen,  fCat, fVal, fDetail, brWhite, brMuted);
                    DrawCard(g, 612, 280, 544, 134, "STORAGE",    diskMain,  diskSub,  brAmber,  fCat, fVal, fDetail, brWhite, brMuted);
                    DrawCard(g, 44,  432, 544, 134, "MOTHERBOARD", mbMain,   mbSub,    brCyan,   fCat, fVal, fDetail, brWhite, brMuted);
                    DrawCard(g, 612, 432, 544, 134, sixthCat,     sixthMain, sixthSub, brAccent, fCat, fVal, fDetail, brWhite, brMuted);

                    // Footer
                    string footer = "Hardware Info — created with <3 by Grouvya!  •  " + (privacyMode ? "Privacy Mode Protected" : "Full Report") + "  •  " + DateTime.Now.ToString("yyyy-MM-dd");
                    g.DrawString(footer, fDetail, brMuted, 46, 586);
                }

                bmp.Save(outputPath, ImageFormat.Png);
            }
        }

        private static void DrawCard(Graphics g, int x, int y, int w, int h, string cat, string main, string sub,
            Brush catBrush, Font fCat, Font fVal, Font fDetail, Brush brWhite, Brush brMuted)
        {
            using (GraphicsPath path = RoundedRect(new Rectangle(x, y, w, h), 14))
            using (LinearGradientBrush fill = new LinearGradientBrush(
                new Rectangle(x, y, w, h),
                Color.FromArgb(190, 32, 44, 64),
                Color.FromArgb(205, 18, 24, 38),
                90f))
            using (Pen border = new Pen(Color.FromArgb(80, 255, 255, 255), 1.2f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            RectangleF mainRect = new RectangleF(x + 20, y + 44, w - 40, 34);
            RectangleF subRect = new RectangleF(x + 20, y + 84, w - 40, 32);
            StringFormat sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

            g.DrawString(cat, fCat, catBrush, x + 20, y + 18);
            g.DrawString(string.IsNullOrEmpty(main) ? "N/A" : main, fVal, brWhite, mainRect, sf);
            g.DrawString(string.IsNullOrEmpty(sub) ? "" : sub, fDetail, brMuted, subRect, sf);
            sf.Dispose();
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
