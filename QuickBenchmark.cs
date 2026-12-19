using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace HardwareInfoApp
{
    public class BenchmarkResult
    {
        public int SingleCoreScore { get; set; }
        public int MultiCoreScore { get; set; }
        public double MemoryBandwidthGbSec { get; set; }
        public long ElapsedMs { get; set; }
        public int LogicalCores { get; set; }
        public DateTime CompletedAt { get; set; }
    }

    public static class QuickBenchmark
    {
        public static BenchmarkResult Run()
        {
            Stopwatch totalSw = Stopwatch.StartNew();
            BenchmarkResult res = new BenchmarkResult();
            res.LogicalCores = Environment.ProcessorCount;

            // 1. Single-Core test (~400ms): integer + floating-point mix
            long singleOps = RunCpuWork(400);
            res.SingleCoreScore = Math.Max(100, (int)(singleOps / 12000L));

            // 2. Multi-Core test (~550ms): parallel across all logical cores
            int threads = Math.Max(1, Environment.ProcessorCount);
            long totalMultiOps = 0;
            Parallel.For(0, threads, delegate(int idx)
            {
                long ops = RunCpuWork(550);
                Interlocked.Add(ref totalMultiOps, ops);
            });
            res.MultiCoreScore = Math.Max(res.SingleCoreScore, (int)(totalMultiOps / 12000L));

            // 3. Memory Bandwidth test (~350ms): sequential Buffer.BlockCopy on 32 MB buffer
            res.MemoryBandwidthGbSec = RunMemoryBandwidthTest(350);

            totalSw.Stop();
            res.ElapsedMs = totalSw.ElapsedMilliseconds;
            res.CompletedAt = DateTime.Now;
            return res;
        }

        private static long RunCpuWork(int durationMs)
        {
            Stopwatch sw = Stopwatch.StartNew();
            long ops = 0;
            double acc = 1.0001;
            uint x = 2463534242u;

            while (sw.ElapsedMilliseconds < durationMs)
            {
                for (int i = 0; i < 4096; i++)
                {
                    x ^= x << 13;
                    x ^= x >> 17;
                    x ^= x << 5;
                    acc = (acc * 1.0000001) + ((x & 255) * 0.0001);
                    if (acc > 1000000.0) acc *= 0.0001;
                }
                ops += 4096;
            }
            if (acc < 0) ops++; // prevent dead-code elimination
            return ops;
        }

        private static double RunMemoryBandwidthTest(int durationMs)
        {
            const int sizeBytes = 32 * 1024 * 1024; // 32 MB
            byte[] src = new byte[sizeBytes];
            byte[] dst = new byte[sizeBytes];
            for (int i = 0; i < sizeBytes; i += 4096) src[i] = (byte)(i & 255);

            Stopwatch sw = Stopwatch.StartNew();
            long bytesCopied = 0;
            while (sw.ElapsedMilliseconds < durationMs)
            {
                Buffer.BlockCopy(src, 0, dst, 0, sizeBytes);
                bytesCopied += sizeBytes * 2L; // read + write
            }
            sw.Stop();
            double sec = Math.Max(0.001, sw.Elapsed.TotalSeconds);
            return (bytesCopied / (1024.0 * 1024.0 * 1024.0)) / sec;
        }
    }
}
