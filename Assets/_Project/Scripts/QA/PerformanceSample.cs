#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.Profiling;

namespace GasSafari.QA
{
    internal sealed class PerformanceSample : IDisposable
    {
        public const string CsvHeader = "frames,fps,p95_ms,slow_pct,tris_mean,tris_peak,batches_mean,used_mib_peak,cpu_main_ms_mean,physics_ms_mean,gc_bytes_mean,cpu_work_ms_mean,gpu_ms_mean,present_wait_ms_mean";
        private const double MiB = 1024 * 1024;
        private const double NanosecondsPerMillisecond = 1000000;
        private readonly List<float> frameTimes = new List<float>(8192);
        private ProfilerRecorder triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        private ProfilerRecorder batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        private ProfilerRecorder memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
        private ProfilerRecorder mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
        private ProfilerRecorder physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Simulate");
        private ProfilerRecorder garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        private ProfilerRecorder cpuWork = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Main Thread Frame Time");
        private ProfilerRecorder gpu = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GPU Frame Time");
        private ProfilerRecorder presentWait = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Gfx.WaitForPresentOnGfxThread");
        private double totalSeconds;
        private int slowFrames;
        private long triangleTotal;
        private long trianglePeak;
        private long batchTotal;
        private long memoryPeak;
        private long mainThreadTotal;
        private long physicsTotal;
        private long garbageTotal;
        private long cpuWorkTotal;
        private long gpuTotal;
        private long presentWaitTotal;

        public void AddFrame(float seconds)
        {
            totalSeconds += seconds;
            frameTimes.Add(seconds);
            if (seconds > 1f / 60f)
                slowFrames++;
            long tris = Value(triangles);
            triangleTotal += tris;
            trianglePeak = Math.Max(trianglePeak, tris);
            batchTotal += Value(batches);
            memoryPeak = Math.Max(memoryPeak, Value(memory));
            mainThreadTotal += Value(mainThread);
            physicsTotal += physics.Valid && physics.Count > 0 ? physics.CurrentValue : 0;
            garbageTotal += Value(garbage);
            cpuWorkTotal += Value(cpuWork);
            gpuTotal += Value(gpu);
            presentWaitTotal += Value(presentWait);
        }

        public string ToCsv()
        {
            int count = frameTimes.Count;
            if (count == 0)
                return "0,,,,,,,,,,,,,";
            frameTimes.Sort();
            float p95 = frameTimes[(int)Math.Ceiling(count * 0.95) - 1];
            return string.Format(CultureInfo.InvariantCulture,
                "{0},{1:F2},{2:F2},{3:F2},{4},{5},{6},{7:F1},{8},{9},{10},{11},{12},{13}",
                count, count / totalSeconds, p95 * 1000, 100.0 * slowFrames / count,
                Mean(triangles, triangleTotal, count), triangles.Valid ? trianglePeak.ToString(CultureInfo.InvariantCulture) : "",
                Mean(batches, batchTotal, count), memory.Valid ? (memoryPeak / MiB).ToString("F1", CultureInfo.InvariantCulture) : "",
                MeanTime(mainThread, mainThreadTotal, count), MeanTime(physics, physicsTotal, count),
                Mean(garbage, garbageTotal, count), MeanTime(cpuWork, cpuWorkTotal, count),
                MeanTime(gpu, gpuTotal, count), MeanTime(presentWait, presentWaitTotal, count));
        }

        private static long Value(ProfilerRecorder recorder) => recorder.Valid ? recorder.LastValue : 0;

        private static string Mean(ProfilerRecorder recorder, long sum, int count, double divisor = 1) =>
            recorder.Valid ? (sum / (count * divisor)).ToString("0.##", CultureInfo.InvariantCulture) : "";

        private static string MeanTime(ProfilerRecorder recorder, long sum, int count) =>
            Mean(recorder, sum, count, NanosecondsPerMillisecond);

        public void Dispose()
        {
            triangles.Dispose();
            batches.Dispose();
            memory.Dispose();
            mainThread.Dispose();
            physics.Dispose();
            garbage.Dispose();
            cpuWork.Dispose();
            gpu.Dispose();
            presentWait.Dispose();
        }
    }
}
#endif
