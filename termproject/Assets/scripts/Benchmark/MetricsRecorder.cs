using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

// References:
//   ProfilerRecorder:   https://docs.unity3d.com/ScriptReference/Unity.Profiling.ProfilerRecorder.html
//   FrameTimingManager: https://docs.unity3d.com/ScriptReference/FrameTimingManager.html
//   GC.CollectionCount: https://learn.microsoft.com/dotnet/api/system.gc.collectioncount
public class MetricsRecorder : IDisposable
{
    public const string Header =
        "frames,frame_ms_avg,frame_ms_median,frame_ms_p95,frame_ms_p99,frame_ms_max," +
        "cpu_main_ms_avg,gpu_ms_avg,render_thread_ms_avg,physics_ms_avg,scripts_ms_avg," +
        "animation_ms_avg,skinning_ms_avg,particles_ms_avg,gc_alloc_kb_per_frame_avg,gc_collections,stalls";

    private const int MaxSamples = 60000;
    private readonly float stallThresholdMs;

    private readonly float[] frame = new float[MaxSamples];
    private readonly float[] cpuMain = new float[MaxSamples];
    private readonly float[] gpu = new float[MaxSamples];
    private readonly float[] renderThread = new float[MaxSamples];
    private readonly float[] physics = new float[MaxSamples];
    private readonly float[] scripts = new float[MaxSamples];
    private readonly float[] animation = new float[MaxSamples];
    private readonly float[] skinning = new float[MaxSamples];
    private readonly float[] particles = new float[MaxSamples];
    private readonly float[] gc = new float[MaxSamples];
    private readonly float[] scratch = new float[MaxSamples];
    private readonly FrameTiming[] timings = new FrameTiming[1];

    private ProfilerRecorder physicsRec, updateRec, fixedRec, animRec, skinRec, particleRec, gcRec;
    private int count;
    private int stalls;
    private int gcBefore;
    private bool running;

    public string Markers { get; private set; } = "";
    public bool FrameTimingEnabled => FrameTimingManager.IsFeatureEnabled();

    public MetricsRecorder(float stallThresholdMs = 1000f)
    {
        this.stallThresholdMs = stallThresholdMs;
        List<ProfilerRecorderHandle> handles = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(handles);
        physicsRec = Start(handles, "Physics.Simulate", "FixedUpdate.PhysicsFixedUpdate");
        updateRec = Start(handles, "BehaviourUpdate");
        fixedRec = Start(handles, "FixedBehaviourUpdate");
        animRec = Start(handles, "Animators.Update", "PreLateUpdate.DirectorUpdateAnimationBegin");
        skinRec = Start(handles, "MeshSkinning.Update", "PostLateUpdate.UpdateAllSkinnedMeshes");
        particleRec = Start(handles, "ParticleSystem.EndUpdateAll", "PostLateUpdate.ParticleSystemEndUpdateAll");
        gcRec = Start(handles, "GC Allocated In Frame");
    }

    public void Begin()
    {
        count = 0;
        stalls = 0;
        gcBefore = GC.CollectionCount(0);
        running = true;
    }

    public void Sample()
    {
        FrameTimingManager.CaptureFrameTimings();
        if (!running) return;

        float ms = Time.unscaledDeltaTime * 1000f;
        if (ms > stallThresholdMs) { stalls++; return; }
        if (count >= MaxSamples) return;

        int i = count++;
        frame[i] = ms;
        if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
        {
            cpuMain[i] = Positive(timings[0].cpuMainThreadFrameTime);
            gpu[i] = Positive(timings[0].gpuFrameTime);
            renderThread[i] = Positive(timings[0].cpuRenderThreadFrameTime);
        }
        else cpuMain[i] = gpu[i] = renderThread[i] = float.NaN;

        physics[i] = Ms(physicsRec);
        float u = Ms(updateRec), f = Ms(fixedRec);
        scripts[i] = float.IsNaN(f) ? u : u + f;
        animation[i] = Ms(animRec);
        skinning[i] = Ms(skinRec);
        particles[i] = Ms(particleRec);
        gc[i] = gcRec.Valid ? gcRec.LastValue / 1024f : float.NaN;
    }

    public string End()
    {
        running = false;
        int collections = GC.CollectionCount(0) - gcBefore;
        return string.Join(",",
            count.ToString(CultureInfo.InvariantCulture),
            F(Avg(frame)), F(Pct(frame, 0.5f)), F(Pct(frame, 0.95f)), F(Pct(frame, 0.99f)), F(Max(frame)),
            F(Avg(cpuMain)), F(Avg(gpu)), F(Avg(renderThread)), F(Avg(physics)), F(Avg(scripts)),
            F(Avg(animation)), F(Avg(skinning)), F(Avg(particles)), F(Avg(gc)),
            collections.ToString(CultureInfo.InvariantCulture), stalls.ToString(CultureInfo.InvariantCulture));
    }

    public void Dispose()
    {
        Stop(ref physicsRec); Stop(ref updateRec); Stop(ref fixedRec); Stop(ref animRec);
        Stop(ref skinRec); Stop(ref particleRec); Stop(ref gcRec);
    }

    private ProfilerRecorder Start(List<ProfilerRecorderHandle> handles, params string[] names)
    {
        foreach (string wanted in names)
            foreach (ProfilerRecorderHandle h in handles)
            {
                ProfilerRecorderDescription d = ProfilerRecorderHandle.GetDescription(h);
                if (d.Name != wanted) continue;
                Markers += $"{d.Name}; ";
                return ProfilerRecorder.StartNew(d.Category, d.Name, 1);
            }
        Markers += $"(missing: {string.Join("/", names)}); ";
        return default;
    }

    private static void Stop(ref ProfilerRecorder r)
    {
        if (r.Valid) r.Dispose();
        r = default;
    }

    private static float Ms(ProfilerRecorder r) => r.Valid ? r.LastValue * 1e-6f : float.NaN;
    private static float Positive(double v) => v > 0 ? (float)v : float.NaN;

    private float Avg(float[] v)
    {
        double sum = 0; int used = 0;
        for (int i = 0; i < count; i++) if (!float.IsNaN(v[i])) { sum += v[i]; used++; }
        return used > 0 ? (float)(sum / used) : float.NaN;
    }

    private float Max(float[] v)
    {
        float m = float.NaN;
        for (int i = 0; i < count; i++) if (!float.IsNaN(v[i]) && (float.IsNaN(m) || v[i] > m)) m = v[i];
        return m;
    }

    private float Pct(float[] v, float p)
    {
        int used = 0;
        for (int i = 0; i < count; i++) if (!float.IsNaN(v[i])) scratch[used++] = v[i];
        if (used == 0) return float.NaN;
        Array.Sort(scratch, 0, used);
        return scratch[Mathf.Clamp(Mathf.CeilToInt(p * used) - 1, 0, used - 1)];
    }

    private static string F(float v) => float.IsNaN(v) ? "" : v.ToString("0.###", CultureInfo.InvariantCulture);
}
