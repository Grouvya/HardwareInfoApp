using System;
using System.IO;
using System.Text;

namespace HardwareInfoApp
{
    public static class ReportExporter
    {
        public static void Export(HardwareSnapshot snap, bool privacyMode, string filePath)
        {
            string ext = Path.GetExtension(filePath);
            if (ext == null) ext = ".txt";
            ext = ext.ToLowerInvariant();

            string content;
            if (ext == ".json")
            {
                content = BuildJson(snap, privacyMode);
            }
            else if (ext == ".html" || ext == ".htm")
            {
                content = BuildHtml(snap, privacyMode);
            }
            else
            {
                content = HardwareCollector.BuildTextSummary(snap, privacyMode);
            }

            File.WriteAllText(filePath, content, new UTF8Encoding(false));
        }

        public static string BuildJson(HardwareSnapshot s, bool privacyMode)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"generatedAt\": " + J(s.CollectedAt.ToString("yyyy-MM-ddTHH:mm:ss")) + ",");
            sb.AppendLine("  \"privacyMode\": " + (privacyMode ? "true" : "false") + ",");
            sb.AppendLine("  \"os\": {");
            sb.AppendLine("    \"edition\": " + J(s.Os.Caption) + ",");
            sb.AppendLine("    \"version\": " + J(s.Os.DisplayVersion) + ",");
            sb.AppendLine("    \"build\": " + J(s.Os.BuildNumber) + ",");
            sb.AppendLine("    \"architecture\": " + J(s.Os.Architecture) + ",");
            sb.AppendLine("    \"computerName\": " + J(HardwareCollector.Redact(s.Os.ComputerName, privacyMode)) + ",");
            sb.AppendLine("    \"userName\": " + J(HardwareCollector.Redact(s.Os.UserName, privacyMode)) + ",");
            sb.AppendLine("    \"uptime\": " + J(s.Os.Uptime) + ",");
            sb.AppendLine("    \"powerPlan\": " + J(s.Os.PowerPlan));
            sb.AppendLine("  },");
            sb.AppendLine("  \"cpu\": {");
            sb.AppendLine("    \"name\": " + J(s.Cpu.Name) + ",");
            sb.AppendLine("    \"manufacturer\": " + J(s.Cpu.Manufacturer) + ",");
            sb.AppendLine("    \"socket\": " + J(s.Cpu.Socket) + ",");
            sb.AppendLine("    \"physicalCores\": " + s.Cpu.PhysicalCores + ",");
            sb.AppendLine("    \"logicalProcessors\": " + s.Cpu.LogicalProcessors + ",");
            sb.AppendLine("    \"maxClockMhz\": " + s.Cpu.MaxClockMhz + ",");
            sb.AppendLine("    \"l2CacheKb\": " + s.Cpu.L2CacheKb + ",");
            sb.AppendLine("    \"l3CacheKb\": " + s.Cpu.L3CacheKb + ",");
            sb.AppendLine("    \"virtualization\": " + J(s.Cpu.Virtualization));
            sb.AppendLine("  },");

            sb.AppendLine("  \"gpus\": [");
            for (int i = 0; i < s.Gpus.Count; i++)
            {
                GpuInfo g = s.Gpus[i];
                sb.Append("    { \"name\": " + J(g.Name) + ", \"vram\": " + J(HardwareCollector.FormatBytes(g.VramBytes)) + ", \"driverVersion\": " + J(g.DriverVersion) + ", \"resolution\": " + J(g.Resolution) + " }");
                sb.AppendLine(i < s.Gpus.Count - 1 ? "," : "");
            }
            sb.AppendLine("  ],");

            sb.AppendLine("  \"memory\": {");
            sb.AppendLine("    \"total\": " + J(HardwareCollector.FormatBytes(s.Memory.TotalBytes)) + ",");
            sb.AppendLine("    \"used\": " + J(HardwareCollector.FormatBytes(s.Memory.UsedBytes)) + ",");
            sb.AppendLine("    \"usagePercent\": " + s.Memory.UsagePercent + ",");
            sb.AppendLine("    \"modules\": [");
            for (int i = 0; i < s.Memory.Modules.Count; i++)
            {
                MemoryModuleInfo m = s.Memory.Modules[i];
                sb.Append("      { \"slot\": " + J(m.Slot) + ", \"capacity\": " + J(HardwareCollector.FormatBytes(m.CapacityBytes)) + ", \"type\": " + J(m.MemoryType) + ", \"speedMhz\": " + m.SpeedMhz + ", \"manufacturer\": " + J(m.Manufacturer) + " }");
                sb.AppendLine(i < s.Memory.Modules.Count - 1 ? "," : "");
            }
            sb.AppendLine("    ]");
            sb.AppendLine("  },");

            sb.AppendLine("  \"motherboard\": {");
            sb.AppendLine("    \"manufacturer\": " + J(s.Motherboard.BoardManufacturer) + ",");
            sb.AppendLine("    \"product\": " + J(s.Motherboard.BoardProduct) + ",");
            sb.AppendLine("    \"biosVersion\": " + J(s.Motherboard.BiosVersion) + ",");
            sb.AppendLine("    \"firmware\": " + J(s.Motherboard.FirmwareType) + ",");
            sb.AppendLine("    \"secureBoot\": " + J(s.Motherboard.SecureBoot));
            sb.AppendLine("  },");

            sb.AppendLine("  \"displays\": [");
            for (int i = 0; i < s.Displays.Count; i++)
            {
                DisplayInfo d = s.Displays[i];
                sb.Append("    { \"name\": " + J(d.Name) + ", \"resolution\": " + J(d.Resolution) + ", \"primary\": " + (d.IsPrimary ? "true" : "false") + " }");
                sb.AppendLine(i < s.Displays.Count - 1 ? "," : "");
            }
            sb.AppendLine("  ],");

            sb.AppendLine("  \"audioDevices\": [");
            for (int i = 0; i < s.AudioDevices.Count; i++)
            {
                AudioDeviceInfo a = s.AudioDevices[i];
                sb.Append("    { \"name\": " + J(a.Name) + ", \"manufacturer\": " + J(a.Manufacturer) + ", \"status\": " + J(a.Status) + " }");
                sb.AppendLine(i < s.AudioDevices.Count - 1 ? "," : "");
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            return sb.ToString();
        }

        public static string BuildHtml(HardwareSnapshot s, bool privacyMode)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='en'><head><meta charset='UTF-8'><title>Hardware Info Report</title>");
            sb.AppendLine("<style>body{margin:0;padding:32px;background:#0B0E14;color:#F8FAFC;font-family:'Segoe UI',sans-serif;}main{max-width:900px;margin:0 auto;}h1{margin:0 0 6px;font-size:26px;}p.meta{color:#94A3B8;margin:0 0 24px;font-size:13px;}.card{background:#161B26;border:1px solid #232B3B;border-radius:12px;padding:18px 22px;margin-bottom:16px;}h2{margin:0 0 12px;font-size:16px;color:#60CDFF;}table{width:100%;border-collapse:collapse;}td{padding:6px 0;border-bottom:1px solid #1F2635;font-size:13.5px;}td:first-child{color:#94A3B8;width:220px;}</style></head><body><main>");
            sb.AppendLine("<h1>Hardware Info — System Report</h1>");
            sb.AppendLine("<p class='meta'>Generated: " + H(s.CollectedAt.ToString("yyyy-MM-dd HH:mm:ss")) + " &nbsp;•&nbsp; Privacy Mode: " + (privacyMode ? "Enabled" : "Disabled") + "</p>");

            AppendHtmlSection(sb, "Operating System", new string[,] {
                { "Edition", s.Os.Caption + " " + s.Os.DisplayVersion },
                { "OS Build", s.Os.BuildNumber + " (" + s.Os.Architecture + ")" },
                { "Computer / User", HardwareCollector.Redact(s.Os.ComputerName, privacyMode) + " / " + HardwareCollector.Redact(s.Os.UserName, privacyMode) },
                { "Uptime", s.Os.Uptime },
                { "Power Plan", s.Os.PowerPlan }
            });

            AppendHtmlSection(sb, "Processor (CPU)", new string[,] {
                { "Model", s.Cpu.Name },
                { "Cores / Threads", s.Cpu.PhysicalCores + " Physical / " + s.Cpu.LogicalProcessors + " Logical" },
                { "Max Clock", HardwareCollector.FormatClockMhz(s.Cpu.MaxClockMhz) },
                { "Socket", s.Cpu.Socket },
                { "L2 / L3 Cache", s.Cpu.L2CacheKb + " KB / " + s.Cpu.L3CacheKb + " KB" }
            });

            sb.AppendLine("<div class='card'><h2>Graphics (GPU)</h2><table>");
            foreach (GpuInfo g in s.Gpus)
            {
                sb.AppendLine("<tr><td>" + H(g.Name) + "</td><td>VRAM: " + H(HardwareCollector.FormatBytes(g.VramBytes)) + " &nbsp;•&nbsp; Driver: " + H(g.DriverVersion) + " &nbsp;•&nbsp; " + H(g.Resolution) + "</td></tr>");
            }
            sb.AppendLine("</table></div>");

            sb.AppendLine("<div class='card'><h2>Memory (RAM)</h2><table>");
            sb.AppendLine("<tr><td>Total / Used</td><td>" + H(HardwareCollector.FormatBytes(s.Memory.TotalBytes)) + " (" + H(HardwareCollector.FormatBytes(s.Memory.UsedBytes)) + " used, " + s.Memory.UsagePercent + "%)</td></tr>");
            foreach (MemoryModuleInfo m in s.Memory.Modules)
            {
                sb.AppendLine("<tr><td>" + H(m.Slot) + "</td><td>" + H(HardwareCollector.FormatBytes(m.CapacityBytes)) + " " + H(m.MemoryType) + " @ " + m.SpeedMhz + " MHz (" + H(m.Manufacturer) + ")</td></tr>");
            }
            sb.AppendLine("</table></div>");

            AppendHtmlSection(sb, "Motherboard & BIOS", new string[,] {
                { "Board", s.Motherboard.BoardManufacturer + " " + s.Motherboard.BoardProduct },
                { "BIOS", s.Motherboard.BiosManufacturer + " " + s.Motherboard.BiosVersion + " (" + s.Motherboard.BiosReleaseDate + ")" },
                { "Firmware / Secure Boot", s.Motherboard.FirmwareType + " / " + s.Motherboard.SecureBoot }
            });

            sb.AppendLine("<div class='card'><h2>Storage</h2><table>");
            foreach (PhysicalDiskInfo d in s.PhysicalDisks)
            {
                sb.AppendLine("<tr><td>" + H(d.Model) + "</td><td>" + H(HardwareCollector.FormatBytes(d.SizeBytes)) + " (" + H(d.InterfaceType) + ")</td></tr>");
            }
            foreach (LogicalVolumeInfo v in s.Volumes)
            {
                sb.AppendLine("<tr><td>Drive " + H(v.DriveLetter) + " (" + H(v.VolumeLabel) + ")</td><td>" + H(HardwareCollector.FormatBytes(v.FreeBytes)) + " free of " + H(HardwareCollector.FormatBytes(v.TotalBytes)) + " [" + H(v.FileSystem) + "]</td></tr>");
            }
            sb.AppendLine("</table></div>");

            sb.AppendLine("<p class='meta'>Generated by Hardware Info — created with &lt;3 by Grouvya!</p></main></body></html>");
            return sb.ToString();
        }

        private static void AppendHtmlSection(StringBuilder sb, string title, string[,] rows)
        {
            sb.AppendLine("<div class='card'><h2>" + H(title) + "</h2><table>");
            int len = rows.GetLength(0);
            for (int i = 0; i < len; i++)
            {
                sb.AppendLine("<tr><td>" + H(rows[i, 0]) + "</td><td>" + H(rows[i, 1]) + "</td></tr>");
            }
            sb.AppendLine("</table></div>");
        }

        private static string J(string val)
        {
            if (val == null) return "null";
            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            for (int i = 0; i < val.Length; i++)
            {
                char c = val[i];
                if (c == '"') sb.Append("\\\"");
                else if (c == '\\') sb.Append("\\\\");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\t') sb.Append("\\t");
                else if (c < 32) sb.Append(" ");
                else sb.Append(c);
            }
            sb.Append('"');
            return sb.ToString();
        }

        private static string H(string val)
        {
            if (string.IsNullOrEmpty(val)) return "N/A";
            return val.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }
    }
}
