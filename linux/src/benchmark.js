'use strict';

const os = require('os');
const { Worker, isMainThread, parentPort, workerData } = require('worker_threads');

function runCpuLoop(durationMs) {
  const start = Date.now();
  let ops = 0;
  let acc = 1.0001;
  let x = 2463534242 >>> 0;
  while (Date.now() - start < durationMs) {
    for (let i = 0; i < 4096; i++) {
      x = (x ^ (x << 13)) >>> 0;
      x = (x ^ (x >>> 17)) >>> 0;
      x = (x ^ (x << 5)) >>> 0;
      acc = acc * 1.0000001 + (x & 255) * 0.0001;
      if (acc > 1000000) acc *= 0.0001;
    }
    ops += 4096;
  }
  if (acc < 0) ops++;
  return ops;
}

if (!isMainThread) {
  const ops = runCpuLoop(workerData.durationMs || 500);
  parentPort.postMessage(ops);
}

function runMemoryBandwidth(durationMs) {
  const sizeBytes = 32 * 1024 * 1024;
  const src = Buffer.allocUnsafe(sizeBytes);
  const dst = Buffer.allocUnsafe(sizeBytes);
  for (let i = 0; i < sizeBytes; i += 4096) src[i] = i & 255;

  const start = Date.now();
  let bytesCopied = 0;
  while (Date.now() - start < durationMs) {
    src.copy(dst, 0, 0, sizeBytes);
    bytesCopied += sizeBytes * 2;
  }
  const sec = Math.max(0.001, (Date.now() - start) / 1000);
  return (bytesCopied / (1024 * 1024 * 1024)) / sec;
}

async function runBenchmark() {
  const t0 = Date.now();
  const logicalCores = Math.max(1, (os.cpus() || []).length);

  // 1. Single-Core
  const singleOps = runCpuLoop(400);
  const singleCoreScore = Math.max(100, Math.round(singleOps / 12000));

  // 2. Multi-Core via Worker Threads
  const workers = [];
  for (let i = 0; i < logicalCores; i++) {
    workers.push(new Promise((resolve) => {
      const w = new Worker(__filename, { workerData: { durationMs: 550 } });
      w.on('message', (ops) => resolve(Number(ops) || 0));
      w.on('error', () => resolve(0));
    }));
  }
  const results = await Promise.all(workers);
  const totalMultiOps = results.reduce((a, b) => a + b, 0);
  const multiCoreScore = Math.max(singleCoreScore, Math.round(totalMultiOps / 12000));

  // 3. Memory Bandwidth
  const memoryBandwidthGbSec = runMemoryBandwidth(350);

  return {
    singleCoreScore,
    multiCoreScore,
    memoryBandwidthGbSec: Number(memoryBandwidthGbSec.toFixed(1)),
    logicalCores,
    elapsedMs: Date.now() - t0
  };
}

module.exports = { runBenchmark };
