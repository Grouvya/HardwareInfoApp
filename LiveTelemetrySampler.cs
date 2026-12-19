using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace HardwareInfoApp
{
    public class LiveTelemetrySampler
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                this.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSystemTimes(out FILETIME idleTime, out FILETIME kernelTime, out FILETIME userTime);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        private bool _initialized;
        private ulong _prevIdle;
        private ulong _prevKernel;
        private ulong _prevUser;
        private long _prevRxBytes;
        private long _prevTxBytes;
        private DateTime _prevTime;
        private readonly object _gpuLock = new object();
        private bool _gpuInitStarted;
        private List<PerformanceCounter> _gpuEngineCounters = new List<PerformanceCounter>();
        private List<PerformanceCounter> _gpuMemCounters = new List<PerformanceCounter>();
        private volatile float _lastGpuPct;
        private long _lastGpuVramBytes;
        private bool _gpuSampleBusy;

        private void EnsureGpuCountersAsync()
        {
            if (_gpuInitStarted) return;
            _gpuInitStarted = true;
            Task.Factory.StartNew(delegate
            {
                try
                {
                    if (PerformanceCounterCategory.Exists("GPU Engine"))
                    {
                        PerformanceCounterCategory cat = new PerformanceCounterCategory("GPU Engine");
                        string[] names = cat.GetInstanceNames();
                        List<PerformanceCounter> list = new List<PerformanceCounter>();
                        foreach (string n in names)
                        {
                            if (n.IndexOf("engtype_3D", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                try
                                {
                                    PerformanceCounter pc = new PerformanceCounter("GPU Engine", "Utilization Percentage", n, true);
                                    pc.NextValue();
                                    list.Add(pc);
                                }
                                catch { }
                            }
                        }
                        lock (_gpuLock) { _gpuEngineCounters = list; }
                    }

                    if (PerformanceCounterCategory.Exists("GPU Adapter Memory"))
                    {
                        PerformanceCounterCategory memCat = new PerformanceCounterCategory("GPU Adapter Memory");
                        string[] names = memCat.GetInstanceNames();
                        List<PerformanceCounter> mlist = new List<PerformanceCounter>();
                        foreach (string n in names)
                        {
                            try
                            {
                                PerformanceCounter pc = new PerformanceCounter("GPU Adapter Memory", "Dedicated Usage", n, true);
                                pc.NextValue();
                                mlist.Add(pc);
                            }
                            catch { }
                        }
                        lock (_gpuLock) { _gpuMemCounters = mlist; }
                    }
                }
                catch { }
            });
        }

        private void TriggerGpuSampleAsync()
        {
            if (_gpuSampleBusy) return;
            _gpuSampleBusy = true;
            Task.Factory.StartNew(delegate
            {
                try
                {
                    float totalPct = 0f;
                    long maxVram = 0;
                    lock (_gpuLock)
                    {
                        foreach (PerformanceCounter pc in _gpuEngineCounters)
                        {
                            try { totalPct += pc.NextValue(); } catch { }
                        }
                        foreach (PerformanceCounter pc in _gpuMemCounters)
                        {
                            try
                            {
                                long v = (long)pc.NextValue();
                                if (v > maxVram) maxVram = v;
                            }
                            catch { }
                        }
                    }
                    _lastGpuPct = Math.Max(0f, Math.Min(100f, totalPct));
                    _lastGpuVramBytes = maxVram;
                }
                catch { }
                finally { _gpuSampleBusy = false; }
            });
        }

        public LiveSample Sample()
        {
            LiveSample s = new LiveSample();

            // 1. CPU % via GetSystemTimes delta
            try
            {
                FILETIME ftIdle, ftKernel, ftUser;
                if (GetSystemTimes(out ftIdle, out ftKernel, out ftUser))
                {
                    ulong idle = ToUInt64(ftIdle);
                    ulong kernel = ToUInt64(ftKernel);
                    ulong user = ToUInt64(ftUser);

                    if (_initialized)
                    {
                        ulong idleDelta = idle >= _prevIdle ? (idle - _prevIdle) : 0;
                        ulong kernelDelta = kernel >= _prevKernel ? (kernel - _prevKernel) : 0;
                        ulong userDelta = user >= _prevUser ? (user - _prevUser) : 0;
                        ulong total = kernelDelta + userDelta;
                        if (total > 0)
                        {
                            double busy = (double)(total - idleDelta) * 100.0 / (double)total;
                            s.CpuPercent = Math.Max(0.0, Math.Min(100.0, busy));
                        }
                    }

                    _prevIdle = idle;
                    _prevKernel = kernel;
                    _prevUser = user;
                }
            }
            catch
            {
            }

            // 2. RAM % via GlobalMemoryStatusEx
            try
            {
                MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(mem))
                {
                    s.RamTotalBytes = mem.ullTotalPhys;
                    s.RamUsedBytes = mem.ullTotalPhys >= mem.ullAvailPhys ? (mem.ullTotalPhys - mem.ullAvailPhys) : 0;
                    s.RamPercent = mem.dwMemoryLoad;
                }
            }
            catch
            {
            }

            // 3. Network RX/TX speed delta
            try
            {
                long rx = 0;
                long tx = 0;
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    try
                    {
                        IPv4InterfaceStatistics stats = ni.GetIPv4Statistics();
                        rx += stats.BytesReceived;
                        tx += stats.BytesSent;
                    }
                    catch { }
                }

                DateTime now = DateTime.UtcNow;
                if (_initialized)
                {
                    double sec = (now - _prevTime).TotalSeconds;
                    if (sec > 0.1)
                    {
                        s.NetDownBytesPerSec = rx >= _prevRxBytes ? (rx - _prevRxBytes) / sec : 0;
                        s.NetUpBytesPerSec = tx >= _prevTxBytes ? (tx - _prevTxBytes) / sec : 0;
                    }
                }

                _prevRxBytes = rx;
                _prevTxBytes = tx;
                _prevTime = now;
            }
            catch
            {
            }

            _initialized = true;

            // 4. GPU % & Dedicated VRAM Usage (non-blocking background refresh)
            EnsureGpuCountersAsync();
            TriggerGpuSampleAsync();
            s.GpuPercent = _lastGpuPct;
            s.GpuVramUsedBytes = _lastGpuVramBytes > 0 ? (ulong)_lastGpuVramBytes : 0;

            return s;
        }

        private static ulong ToUInt64(FILETIME ft)
        {
            return ((ulong)ft.dwHighDateTime << 32) | (uint)ft.dwLowDateTime;
        }

        public static string FormatRate(double bytesPerSec)
        {
            if (bytesPerSec < 1024.0) return string.Format("{0:0} B/s", bytesPerSec);
            if (bytesPerSec < 1024.0 * 1024.0) return string.Format("{0:0.0} KB/s", bytesPerSec / 1024.0);
            return string.Format("{0:0.00} MB/s", bytesPerSec / (1024.0 * 1024.0));
        }
    }
}
