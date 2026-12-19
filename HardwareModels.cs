using System;
using System.Collections.Generic;

namespace HardwareInfoApp
{
    public class HardwareSnapshot
    {
        public DateTime CollectedAt { get; set; }
        public CpuInfo Cpu { get; set; }
        public List<GpuInfo> Gpus { get; set; }
        public MemoryInfo Memory { get; set; }
        public List<PhysicalDiskInfo> PhysicalDisks { get; set; }
        public List<LogicalVolumeInfo> Volumes { get; set; }
        public MotherboardInfo Motherboard { get; set; }
        public List<NetworkAdapterInfo> NetworkAdapters { get; set; }
        public List<DisplayInfo> Displays { get; set; }
        public List<AudioDeviceInfo> AudioDevices { get; set; }
        public List<UsbDeviceInfo> UsbDevices { get; set; }
        public List<ProcessSummaryInfo> TopProcesses { get; set; }
        public List<StartupAppInfo> StartupApps { get; set; }
        public HealthReadinessInfo Health { get; set; }
        public OsInfo Os { get; set; }
        public BatteryInfo Battery { get; set; }

        public HardwareSnapshot()
        {
            Gpus = new List<GpuInfo>();
            PhysicalDisks = new List<PhysicalDiskInfo>();
            Volumes = new List<LogicalVolumeInfo>();
            NetworkAdapters = new List<NetworkAdapterInfo>();
            Displays = new List<DisplayInfo>();
            AudioDevices = new List<AudioDeviceInfo>();
            UsbDevices = new List<UsbDeviceInfo>();
            TopProcesses = new List<ProcessSummaryInfo>();
            StartupApps = new List<StartupAppInfo>();
        }
    }

    public class CpuInfo
    {
        public string Name { get; set; }
        public string Manufacturer { get; set; }
        public string Description { get; set; }
        public string Architecture { get; set; }
        public string Socket { get; set; }
        public int PhysicalCores { get; set; }
        public int LogicalProcessors { get; set; }
        public uint MaxClockMhz { get; set; }
        public uint CurrentClockMhz { get; set; }
        public uint L2CacheKb { get; set; }
        public uint L3CacheKb { get; set; }
        public int LoadPercentage { get; set; }
        public string Virtualization { get; set; }
        public string ProcessorId { get; set; }
    }

    public class GpuInfo
    {
        public string Name { get; set; }
        public string Manufacturer { get; set; }
        public string VideoProcessor { get; set; }
        public ulong VramBytes { get; set; }
        public string DriverVersion { get; set; }
        public string DriverDate { get; set; }
        public string Resolution { get; set; }
        public string RefreshRate { get; set; }
        public string Status { get; set; }
    }

    public class MemoryInfo
    {
        public ulong TotalBytes { get; set; }
        public ulong AvailableBytes { get; set; }
        public ulong UsedBytes { get; set; }
        public int UsagePercent { get; set; }
        public List<MemoryModuleInfo> Modules { get; set; }

        public MemoryInfo()
        {
            Modules = new List<MemoryModuleInfo>();
        }
    }

    public class MemoryModuleInfo
    {
        public string Slot { get; set; }
        public ulong CapacityBytes { get; set; }
        public uint SpeedMhz { get; set; }
        public string MemoryType { get; set; }
        public string FormFactor { get; set; }
        public string Manufacturer { get; set; }
        public string PartNumber { get; set; }
    }

    public class PhysicalDiskInfo
    {
        public string Model { get; set; }
        public string InterfaceType { get; set; }
        public string MediaType { get; set; }
        public string DriveKind { get; set; }
        public string BusType { get; set; }
        public string HealthStatus { get; set; }
        public ulong SizeBytes { get; set; }
        public int Partitions { get; set; }
        public string SerialNumber { get; set; }
        public string Status { get; set; }
    }

    public class LogicalVolumeInfo
    {
        public string DriveLetter { get; set; }
        public string VolumeLabel { get; set; }
        public string FileSystem { get; set; }
        public ulong TotalBytes { get; set; }
        public ulong FreeBytes { get; set; }
        public ulong UsedBytes { get; set; }
        public int UsagePercent { get; set; }
    }

    public class MotherboardInfo
    {
        public string BoardManufacturer { get; set; }
        public string BoardProduct { get; set; }
        public string BoardVersion { get; set; }
        public string BoardSerial { get; set; }
        public string SystemManufacturer { get; set; }
        public string SystemModel { get; set; }
        public string BiosManufacturer { get; set; }
        public string BiosVersion { get; set; }
        public string BiosReleaseDate { get; set; }
        public string SmbiosVersion { get; set; }
        public string FirmwareType { get; set; }
        public string SecureBoot { get; set; }
    }

    public class NetworkAdapterInfo
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string AdapterType { get; set; }
        public string Status { get; set; }
        public string Speed { get; set; }
        public string MacAddress { get; set; }
        public string IPv4Addresses { get; set; }
        public string IPv6Addresses { get; set; }
        public string Gateways { get; set; }
        public string DnsServers { get; set; }
    }

    public class OsInfo
    {
        public string Caption { get; set; }
        public string DisplayVersion { get; set; }
        public string BuildNumber { get; set; }
        public string Architecture { get; set; }
        public string ComputerName { get; set; }
        public string UserName { get; set; }
        public string InstallDate { get; set; }
        public string Uptime { get; set; }
        public string PowerPlan { get; set; }
    }

    public class BatteryInfo
    {
        public bool HasBattery { get; set; }
        public string Name { get; set; }
        public int ChargePercent { get; set; }
        public string Status { get; set; }
        public string EstimatedRuntime { get; set; }
    }

    public class DisplayInfo
    {
        public string Name { get; set; }
        public string DeviceName { get; set; }
        public string Resolution { get; set; }
        public string WorkingArea { get; set; }
        public int BitsPerPixel { get; set; }
        public bool IsPrimary { get; set; }
    }

    public class AudioDeviceInfo
    {
        public string Name { get; set; }
        public string Manufacturer { get; set; }
        public string Status { get; set; }
    }

    public class UsbDeviceInfo
    {
        public string Name { get; set; }
        public string Category { get; set; }
        public string Manufacturer { get; set; }
    }

    public class ProcessSummaryInfo
    {
        public string Name { get; set; }
        public int Pid { get; set; }
        public double MemoryMb { get; set; }
    }

    public class StartupAppInfo
    {
        public string Name { get; set; }
        public string Scope { get; set; }
        public string Command { get; set; }
    }

    public class LiveSample
    {
        public double CpuPercent { get; set; }
        public double GpuPercent { get; set; }
        public ulong GpuVramUsedBytes { get; set; }
        public double RamPercent { get; set; }
        public ulong RamUsedBytes { get; set; }
        public ulong RamTotalBytes { get; set; }
        public double NetDownBytesPerSec { get; set; }
        public double NetUpBytesPerSec { get; set; }
    }

    public class HealthReadinessInfo
    {
        public string TpmStatus { get; set; }
        public string SecureBootStatus { get; set; }
        public string HvciStatus { get; set; }
        public string HagsStatus { get; set; }
        public string GameModeStatus { get; set; }
        public string RamSpeedHint { get; set; }
        public bool RamSpeedOptimal { get; set; }
    }

    public class PingResultInfo
    {
        public string Label { get; set; }
        public string Host { get; set; }
        public long RoundtripMs { get; set; }
        public bool Success { get; set; }
    }
}
