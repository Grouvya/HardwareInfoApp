using System;
using System.Collections.Generic;
using System.Globalization;

namespace HardwareInfoApp
{
    public static class Localization
    {
        public static bool IsGeorgian { get; private set; }

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Ka = new Dictionary<string, string>();

        static Localization()
        {
            try
            {
                string lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                IsGeorgian = string.Equals(lang, "ka", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                IsGeorgian = false;
            }

            // App & Sidebar
            Add("AppTitle",           "Hardware Info — Windows 11",          "Hardware Info — Windows 11");
            Add("BrandTitle",         "Hardware Info",                        "Hardware Info");
            Add("PrivacyActive",      "Privacy Mode Active",                  "კონფიდენციალურობა ჩართულია");
            Add("Scanning",           "Scanning hardware...",                 "აპარატურის სკანირება...");
            Add("QueryingSensors",    "Querying Windows hardware sensors...", "სისტემის მონაცემების წაკითხვა...");
            Add("CollectingInfo",     "Collecting system hardware information...", "მიმდინარეობს სისტემის ინფორმაციის შეგროვება...");
            Add("UpdatedAt",          "Updated at ",                          "განახლდა ");
            Add("ScanFailed",         "Scan failed.",                         "სკანირება ვერ მოხერხდა.");
            Add("CreatedBy",          "created with <3 by Grouvya!",          "შექმნილია <3-ით Grouvya!-ს მიერ!");
            Add("SupportLabel",       "Support: ",                            "მხარდაჭერა: ");

            // Nav items
            Add("NavOverview",        "Overview",                             "მიმოხილვა");
            Add("NavCpu",             "Processor (CPU)",                      "პროცესორი (CPU)");
            Add("NavGpu",             "Graphics (GPU)",                       "გრაფიკა (GPU)");
            Add("NavMemory",          "Memory (RAM)",                         "მეხსიერება (RAM)");
            Add("NavStorage",         "Storage & Disks",                      "დისკები და საცავი");
            Add("NavMotherboard",     "Motherboard & BIOS",                   "დედაპლატა და BIOS");
            Add("NavNetwork",         "Network Adapters",                     "ქსელის ადაპტერები");
            Add("NavPeripherals",     "Displays & Audio",                     "ეკრანები და აუდიო");
            Add("NavProcesses",       "Processes & Startup",                  "პროცესები და ავტოგაშვება");
            Add("NavHealth",          "Health & Gaming",                      "ჯანმრთელობა და Gaming");
            Add("NavBenchmark",       "Quick Benchmark",                      "სწრაფი ტესტი");
            Add("NavOs",              "OS & Power",                           "სისტემა და კვება");

            // Section titles & subtitles
            Add("TitleOverview",      "System Overview",                      "სისტემის მიმოხილვა");
            Add("SubOverview",        "At-a-glance snapshot of your Windows 11 hardware", "თქვენი Windows 11 აპარატურის მთავარი მონაცემები");
            Add("TitleCpu",           "Processor (CPU)",                      "პროცესორი (CPU)");
            Add("SubCpu",             "Cores, clock speeds, cache, and architecture", "ბირთვები, სიხშირეები, ქეში და არქიტექტურა");
            Add("TitleGpu",           "Graphics & Display",                   "გრაფიკა და ეკრანი");
            Add("SubGpu",             "Dedicated VRAM, drivers, and active display mode", "გამოყოფილი VRAM, დრაივერები და ეკრანის რეჟიმი");
            Add("TitleMemory",        "Memory (RAM)",                         "ოპერატიული მეხსიერება (RAM)");
            Add("SubMemory",          "Physical utilization and installed DIMM modules", "დატვირთვა და დაყენებული DIMM მოდულები");
            Add("TitleStorage",       "Storage & Disks",                      "დისკები და საცავი");
            Add("SubStorage",         "Mounted volumes and physical storage drives", "ლოგიკური დანაყოფები და ფიზიკური დისკები");
            Add("TitleMotherboard",   "Motherboard & BIOS",                   "დედაპლატა და BIOS");
            Add("SubMotherboard",     "Baseboard, UEFI firmware, and Secure Boot status", "დედაპლატა, UEFI ფირმვეარი და Secure Boot");
            Add("TitleNetwork",       "Network Adapters",                     "ქსელის ადაპტერები");
            Add("SubNetwork",         "Active interfaces, link speeds, and IP configuration", "აქტიური ინტერფეისები, სიჩქარე და IP პარამეტრები");
            Add("TitleOs",            "Operating System & Power",             "ოპერაციული სისტემა და კვება");
            Add("SubOs",              "Windows 11 build details, uptime, and power plan", "Windows 11 Build, მუშაობის დრო და კვების გეგმა");

            // Top buttons
            Add("PrivacyOn",          "Privacy: On",                          "კონფიდ.: ჩართ.");
            Add("PrivacyOff",         "Privacy: Off",                         "კონფიდ.: გამორთ.");
            Add("PrivacyTooltip",     "Masks serial numbers, MAC/IP addresses, and machine/user names", "მალავს სერიულ ნომრებს, MAC/IP მისამართებსა და მომხმარებლის სახელს");
            Add("CopyReport",         "Copy Report",                          "კოპირება");
            Add("Copied",             "Copied!",                              "დაკოპირდა!");
            Add("Refresh",            "Refresh",                              "განახლება");
            Add("ScanningBtn",        "Scanning...",                          "სკანირება...");
            Add("LangButton",         "ქარ",                                  "EN");
            Add("LangTooltip",        "Switch language to Georgian (ქართული)", "ენის შეცვლა ინგლისურზე (English)");

            // Overview categories & pills
            Add("CatCpu",             "PROCESSOR",                            "პროცესორი");
            Add("CatGpu",             "GRAPHICS",                             "გრაფიკა");
            Add("CatMemory",          "MEMORY",                               "მეხსიერება");
            Add("CatStorage",         "STORAGE",                              "საცავი");
            Add("CatMotherboard",     "MOTHERBOARD",                          "დედაპლატა");
            Add("CatNetwork",         "NETWORK",                              "ქსელი");
            Add("UtilCardTitle",      "Memory & Storage Utilization",         "მეხსიერებისა და დისკების დატვირთვა");
            Add("SystemRam",          "System Memory (RAM)",                  "ოპერატიული მეხსიერება (RAM)");
            Add("DrivePrefix",        "Drive ",                               "დისკი ");
            Add("ActiveNetAdapters",  " Active Network Adapter(s)",           " აქტიური ქსელის ადაპტერი");
            Add("TotalInterfaces",    " total interface(s) detected",         " სულ ნაპოვნი ინტერფეისი");
            Add("MountedVolumes",     " mounted logical volume(s)",           " დამაგრებული დანაყოფი");
            Add("NoGpuDetected",      "No GPU Detected",                      "ვიდეობარათი არ მოიძებნა");

            // Detail Card Titles
            Add("MemoryOverview",     "Memory Overview",                      "მეხსიერების მიმოხილვა");
            Add("PhysicalRamUsage",   "Physical RAM Usage",                   "ფიზიკური RAM-ის გამოყენება");
            Add("SlotPrefix",         "Slot: ",                               "სლოტი: ");
            Add("LogicalVolumes",     "Logical Volumes",                      "ლოგიკური დანაყოფები");
            Add("NoVolumes",          "No mounted volumes found.",            "დამაგრებული დანაყოფები არ მოიძებნა.");
            Add("PhysicalDiskPrefix", "Physical Disk #",                      "ფიზიკური დისკი #");
            Add("MotherboardSystem",  "Motherboard & System",                 "დედაპლატა და სისტემა");
            Add("BiosUefi",           "BIOS / UEFI Firmware",                 "BIOS / UEFI ფირმვეარი");
            Add("NoNetwork",          "No network adapters found.",           "ქსელის ადაპტერები არ მოიძებნა.");
            Add("NoGpuMsg",           "No graphics adapters were reported by Windows.", "Windows-მა ვიდეობარათები ვერ აღმოაჩინა.");
            Add("WindowsOs",          "Windows Operating System",             "Windows ოპერაციული სისტემა");
            Add("PowerBattery",       "Power & Battery",                      "კვება და ელემენტი");
            Add("BatteryCharge",      "Battery Charge",                       "ელემენტის მუხტი");

            // Field Labels
            Add("LblManufacturer",    "Manufacturer",                         "მწარმოებელი");
            Add("LblDescription",     "Description",                          "აღწერა");
            Add("LblArchitecture",    "Architecture",                         "არქიტექტურა");
            Add("LblSocket",          "Socket",                               "სოკეტი");
            Add("LblPhysicalCores",   "Physical Cores",                       "ფიზიკური ბირთვები");
            Add("LblLogicalProcs",    "Logical Processors",                   "ლოგიკური ნაკადები");
            Add("LblMaxClock",        "Max Clock Speed",                      "მაქს. სიხშირე");
            Add("LblCurrentClock",    "Current Clock Speed",                  "მიმდინარე სიხშირე");
            Add("LblL2Cache",         "L2 Cache",                             "L2 ქეში");
            Add("LblL3Cache",         "L3 Cache",                             "L3 ქეში");
            Add("LblVirtualization",  "Virtualization (Firmware)",            "ვირტუალიზაცია (BIOS)");
            Add("LblCurrentLoad",     "Current Load (WMI Snapshot)",          "მიმდინარე დატვირთვა");
            Add("LblProcessorId",     "Processor ID",                         "პროცესორის ID");
            Add("LblVideoProcessor",  "Video Processor",                      "ვიდეო პროცესორი");
            Add("LblDedicatedVram",   "Dedicated VRAM",                       "გამოყოფილი VRAM");
            Add("LblDriverVersion",   "Driver Version",                       "დრაივერის ვერსია");
            Add("LblDriverDate",      "Driver Date",                          "დრაივერის თარიღი");
            Add("LblResolution",      "Current Resolution",                   "გაფართოება");
            Add("LblRefreshRate",     "Refresh Rate",                         "განახლების სიხშირე");
            Add("LblStatus",          "Status",                               "სტატუსი");
            Add("LblTotalRam",        "Total Physical RAM",                   "სრული RAM");
            Add("LblAvailRam",        "Available RAM",                        "თავისუფალი RAM");
            Add("LblUsedRam",         "Used RAM",                             "გამოყენებული RAM");
            Add("LblPopulatedSlots",  "Populated Slots",                      "შევსებული სლოტები");
            Add("LblCapacity",        "Capacity",                             "მოცულობა");
            Add("LblType",            "Type",                                 "ტიპი");
            Add("LblSpeed",           "Speed",                                "სიჩქარე");
            Add("LblFormFactor",      "Form Factor",                          "ფორმ-ფაქტორი");
            Add("LblPartNumber",      "Part Number",                          "პარტიის ნომერი");
            Add("LblInterface",       "Interface",                            "ინტერფეისი");
            Add("LblMediaType",       "Media Type",                           "მედიის ტიპი");
            Add("LblPartitions",      "Partitions",                           "დანაყოფები");
            Add("LblSerialNumber",    "Serial Number",                        "სერიული ნომერი");
            Add("LblBoardMfg",        "Board Manufacturer",                   "დედაპლატის მწარმოებელი");
            Add("LblBoardProduct",    "Board Product",                        "დედაპლატის მოდელი");
            Add("LblBoardVersion",    "Board Version",                        "დედაპლატის ვერსია");
            Add("LblBoardSerial",     "Board Serial",                         "დედაპლატის სერიული");
            Add("LblSysMfg",          "System Manufacturer",                  "სისტემის მწარმოებელი");
            Add("LblSysModel",        "System Model",                         "სისტემის მოდელი");
            Add("LblBiosVendor",      "BIOS Vendor",                          "BIOS მწარმოებელი");
            Add("LblBiosVersion",     "BIOS Version",                         "BIOS ვერსია");
            Add("LblReleaseDate",     "Release Date",                         "გამოშვების თარიღი");
            Add("LblSmbios",          "SMBIOS Version",                       "SMBIOS ვერსია");
            Add("LblFirmwareMode",    "Firmware Mode",                        "ფირმვეარის რეჟიმი");
            Add("LblSecureBoot",      "Secure Boot",                          "Secure Boot");
            Add("LblInterfaceType",   "Interface Type",                       "ინტერფეისის ტიპი");
            Add("LblLinkSpeed",       "Link Speed",                           "კავშირის სიჩქარე");
            Add("LblMacAddress",      "MAC Address",                          "MAC მისამართი");
            Add("LblIPv4",            "IPv4 Address(es)",                     "IPv4 მისამართ(ებ)ი");
            Add("LblIPv6",            "IPv6 Address(es)",                     "IPv6 მისამართ(ებ)ი");
            Add("LblGateway",         "Default Gateway",                      "ნაგულისხმევი Gateway");
            Add("LblDns",             "DNS Servers",                          "DNS სერვერები");
            Add("LblEdition",         "Edition",                              "გამოცემა");
            Add("LblVersion",         "Version",                              "ვერსია");
            Add("LblOsBuild",         "OS Build",                             "OS Build");
            Add("LblComputerName",    "Computer Name",                        "კომპიუტერის სახელი");
            Add("LblCurrentUser",     "Current User",                         "მომხმარებელი");
            Add("LblInstallDate",     "Install Date",                         "ინსტალაციის თარიღი");
            Add("LblUptime",          "System Uptime",                        "მუშაობის დრო");
            Add("LblPowerPlan",       "Active Power Plan",                    "კვების გეგმა");
            Add("LblBattery",         "Battery",                              "ელემენტი");
            Add("LblEstRuntime",      "Estimated Runtime",                    "დარჩენილი დრო");
            Add("RedactedText",       "[Hidden — Privacy Mode]",              "[დამალულია — Privacy Mode]");

            // v2.0 Features (Glass, Live Telemetry, Export, Search, Displays & Audio)
            Add("TitlePeripherals",   "Displays & Audio",                     "ეკრანები და აუდიო");
            Add("SubPeripherals",     "Connected monitors, scaling, and sound devices", "დაკავშირებული მონიტორები და აუდიო მოწყობილობები");
            Add("GlassOn",            "Glass: On",                            "შუშა: ჩართ.");
            Add("GlassOff",           "Glass: Off",                           "შუშა: გამორთ.");
            Add("GlassTooltip",       "Toggle 85% semi-transparent Windows 11 Acrylic glass UI", "85%-იანი ნახევრად გამჭვირვალე Windows 11 Acrylic დიზაინის ჩართვა/გამორთვა");
            Add("ExportBtn",          "Export",                               "ექსპორტი");
            Add("Exported",           "Saved!",                               "შენახულია!");
            Add("ExportFailed",       "Could not save the report.",           "რეპორტის შენახვა ვერ მოხერხდა.");
            Add("ExportTooltip",      "Save hardware report to HTML, JSON, or TXT", "რეპორტის შენახვა HTML, JSON ან TXT ფორმატში");
            Add("SearchPlaceholder",  "Search specs (CPU, BIOS, VRAM...)",    "ძებნა (CPU, BIOS, VRAM...)");
            Add("SearchResultsTitle", "Search Results",                       "ძებნის შედეგები");
            Add("SearchResultsSub",   "Matching hardware specifications across all categories", "ნაპოვნი მონაცემები ყველა კატეგორიაში");
            Add("SearchNoMatches",    "No matching specifications found.",    "შესაბამისი მონაცემი ვერ მოიძებნა.");
            Add("LiveCpu",            "LIVE CPU",                             "CPU დატვირთვა");
            Add("LiveRam",            "LIVE MEMORY",                          "RAM გამოყენება");
            Add("LiveNet",            "LIVE NETWORK",                         "ქსელის სიჩქარე");
            Add("ConnectedDisplays",  "Connected Monitors",                   "დაკავშირებული მონიტორები");
            Add("AudioDevices",       "Audio & Sound Devices",                "აუდიო მოწყობილობები");
            Add("LblPrimary",         "Primary Display",                      "მთავარი ეკრანი");
            Add("LblWorkingArea",     "Working Area",                         "სამუშაო არე");
            Add("LblColorDepth",      "Color Depth",                          "ფერის სიღრმე");
            Add("LblDeviceName",      "Device Path",                          "მოწყობილობა");
            Add("YesText",            "Yes",                                  "დიახ");
            Add("NoText",             "No",                                   "არა");
            Add("NoDisplays",         "No displays detected.",                "მონიტორები ვერ მოიძებნა.");
            Add("NoAudio",            "No audio devices detected.",           "აუდიო მოწყობილობები ვერ მოიძებნა.");

            // v2.1 Features (Win7 Aero Glass, Opacity, Accent, Mini HUD, Processes, Benchmark, SSD Health, USB/BT)
            Add("GlassAero",          "Aero (Win7)",                          "Aero (Win7)");
            Add("GlassAcrylic",       "Acrylic",                              "Acrylic");
            Add("GlassSolid",         "Solid",                                "მყარი");
            Add("GlassCycleTip",      "Cycle Glass Style: Windows 7 Aero Glass → Acrylic → Solid", "სტილის შეცვლა: Windows 7 Aero Glass → Acrylic → მყარი");
            Add("OpacityLabel",       "Glass Opacity",                        "გამჭვირვალობა");
            Add("AccentLabel",        "Accent Color",                         "აქცენტის ფერი");
            Add("MiniHudBtn",         "Mini HUD",                             "მინი HUD");
            Add("MiniHudTip",         "Pop out into a compact Always-on-Top floating glass HUD", "კომპაქტური Always-on-Top მინი პანელის გახსნა");
            Add("TitleProcesses",     "Processes & Startup",                  "პროცესები და ავტოგაშვება");
            Add("SubProcesses",       "Top memory-consuming apps and Windows startup items", "ყველაზე მეტი RAM-ის მომხმარებელი პროცესები და ავტოგაშვება");
            Add("TopProcessesCard",   "Top Running Processes (by RAM)",       "ტოპ აქტიური პროცესები (RAM-ით)");
            Add("StartupAppsCard",    "Windows Startup Applications",         "Windows-ის ავტოგაშვების პროგრამები");
            Add("NoStartupApps",      "No startup applications registered.",  "ავტოგაშვების პროგრამები არ მოიძებნა.");
            Add("TitleBenchmark",     "Quick Hardware Benchmark",             "სწრაფი აპარატურული ტესტი");
            Add("SubBenchmark",       "Fast 1.5-second CPU single/multi-core and memory bandwidth test", "სწრაფი 1.5-წამიანი CPU და RAM სიჩქარის ტესტი");
            Add("RunBenchBtn",        "Run Quick Benchmark",                  "ტესტის გაშვება");
            Add("RunningBenchBtn",    "Running Benchmark...",                 "ტესტი მიმდინარეობს...");
            Add("BenchSingle",        "SINGLE-CORE SCORE",                    "ერთბირთვიანი ქულა");
            Add("BenchMulti",         "MULTI-CORE SCORE",                     "მრავალბირთვიანი ქულა");
            Add("BenchMem",           "MEMORY BANDWIDTH",                     "RAM გამტარუნარიანობა");
            Add("BenchHint",          "Click 'Run Quick Benchmark' to measure single-core CPU, multi-core CPU, and RAM copy bandwidth locally.", "დააჭირეთ 'ტესტის გაშვება' ღილაკს პროცესორისა და RAM-ის სიჩქარის გასაზომად.");
            Add("UsbBtDevices",       "USB & Bluetooth Peripherals",          "USB და Bluetooth მოწყობილობები");
            Add("NoUsbDevices",       "No USB or Bluetooth peripherals detected.", "USB ან Bluetooth მოწყობილობები არ მოიძებნა.");
            Add("LblDriveType",       "Drive Type",                           "დისკის ტიპი");
            Add("LblBusType",         "Bus Type",                             "სალტის ტიპი");
            Add("LblHealthStatus",    "Health Status",                        "ჯანმრთელობა");

            // v2.2 Features (Live GPU, Health & Gaming, Ping Tester, Share PNG, Tray)
            Add("LiveGpu",            "LIVE GPU",                             "GPU დატვირთვა");
            Add("TitleHealth",        "PC Health & Gaming Readiness",         "სისტემის ჯანმრთელობა და Gaming");
            Add("SubHealth",          "Windows 11 security, GPU scheduling, and RAM speed checks", "Windows 11 უსაფრთხოება, HAGS და RAM სიჩქარის შემოწმება");
            Add("HealthSecurityCard", "Windows 11 Security & Readiness",      "Windows 11 უსაფრთხოება და მზადყოფნა");
            Add("HealthGamingCard",   "Gaming & Performance Checks",          "Gaming და წარმადობის შემოწმება");
            Add("LblTpm",             "TPM Security Module",                  "TPM უსაფრთხოების მოდული");
            Add("LblHvci",            "Core Isolation (HVCI)",                "ბირთვის იზოლაცია (HVCI)");
            Add("LblHags",            "Hardware GPU Scheduling (HAGS)",       "აპარატურული GPU გეგმვა (HAGS)");
            Add("LblGameMode",        "Windows Game Mode",                    "Windows თამაშის რეჟიმი");
            Add("LblRamSpeedCheck",   "RAM Speed / XMP-EXPO",                 "RAM სიჩქარე / XMP-EXPO");
            Add("PingCardTitle",      "DNS & Network Latency Test",           "DNS და ქსელის შეყოვნების ტესტი");
            Add("RunPingBtn",         "Test Ping",                            "პინგის ტესტი");
            Add("RunningPingBtn",     "Testing...",                           "იტესტება...");
            Add("PingHint",           "Check latency to major DNS resolvers (Cloudflare, Google, Quad9).", "შეამოწმეთ კავშირის შეყოვნება DNS სერვერებთან (Cloudflare, Google, Quad9).");
            Add("ExportFilter",       "PNG Spec Card (*.png)|*.png|HTML Report (*.html)|*.html|JSON Report (*.json)|*.json|Text Report (*.txt)|*.txt", "PNG სპეციფიკაციის ბარათი (*.png)|*.png|HTML რეპორტი (*.html)|*.html|JSON რეპორტი (*.json)|*.json|ტექსტური რეპორტი (*.txt)|*.txt");
        }

        private static void Add(string key, string en, string ka)
        {
            En[key] = en;
            Ka[key] = ka;
        }

        public static void ToggleLanguage()
        {
            IsGeorgian = !IsGeorgian;
        }

        public static void SetGeorgian(bool georgian)
        {
            IsGeorgian = georgian;
        }

        public static string T(string key)
        {
            Dictionary<string, string> dict = IsGeorgian ? Ka : En;
            string val;
            if (dict.TryGetValue(key, out val)) return val;
            if (En.TryGetValue(key, out val)) return val;
            return key;
        }
    }
}
