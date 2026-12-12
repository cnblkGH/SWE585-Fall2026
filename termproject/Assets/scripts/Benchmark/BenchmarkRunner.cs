using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.AI.Navigation;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Pool;
using Random = UnityEngine.Random;

// References:
//   ProfilerRecorder:              https://docs.unity3d.com/ScriptReference/Unity.Profiling.ProfilerRecorder.html
//   FrameTimingManager:            https://docs.unity3d.com/ScriptReference/FrameTimingManager.html
//   ProfilerRecorderHandle.GetAvailable: https://docs.unity3d.com/ScriptReference/Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable.html
//   Continuous collision detection: https://docs.unity3d.com/Manual/ContinuousCollisionDetection.html
//   NavMeshSurface.BuildNavMesh:   https://docs.unity3d.com/Packages/com.unity.ai.navigation@latest (NavMeshSurface)
//   ObjectPool<T>:                 https://docs.unity3d.com/ScriptReference/Pool.ObjectPool_1.html
//   GC.CollectionCount:            https://learn.microsoft.com/dotnet/api/system.gc.collectioncount
//   CultureInfo.InvariantCulture:  https://learn.microsoft.com/dotnet/api/system.globalization.cultureinfo.invariantculture
public class BenchmarkRunner : MonoBehaviour
{
    public enum CcdMode { Discrete, InFlightOnly, AlwaysContinuous }
    public enum SpawnMode { InstantiateDestroy, ObjectPool }

    [Header("Scene")]
    [SerializeField] private NavMeshSurface navMeshSurface;
    [SerializeField] private Transform target;
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private GameObject churnPrefab;
    [SerializeField] private Material propMaterial;
    [SerializeField] private Vector2 arenaHalfSize = new Vector2(14f, 14f);
    [SerializeField] private float targetCircleRadius = 8f;
    [SerializeField] private float targetSpeed = 4f;

    [Header("Timing")]
    [SerializeField] private float warmupSeconds = 2f;
    [SerializeField] private float measureSeconds = 10f;
    [SerializeField] private int seed = 12345;
    [Tooltip("Frames longer than this (editor freezes, window switching) are counted as stalls and left out of the stats.")]
    [SerializeField] private float stallThresholdMs = 1000f;

    [Header("Physics / CCD")]
    [SerializeField] private bool runPhysics = true;
    [SerializeField] private int[] propCounts = { 50, 100, 200, 400 };
    [SerializeField] private float throwInterval = 0.25f;
    [Range(0f, 1f)]
    [SerializeField] private float throwFraction = 0.05f;
    [SerializeField] private Vector2 throwSpeedRange = new Vector2(15f, 25f);

    [Header("Tunneling")]
    [SerializeField] private bool runTunneling = true;
    [SerializeField] private int tunnelingShots = 100;
    [SerializeField] private float tunnelingSpeed = 50f;
    [SerializeField] private float tunnelingWallThickness = 0.1f;

    [Header("Pathfinding")]
    [SerializeField] private bool runPathfinding = true;
    [SerializeField] private int[] enemyCounts = { 10, 25, 50 };
    [SerializeField] private float[] repathIntervals = { 0.2f, 0.4f, 1f };

    [Header("Pooling")]
    [SerializeField] private bool runPooling = true;
    [SerializeField] private int[] spawnsPerSecond = { 20, 50, 100 };
    [SerializeField] private float churnLifetime = 1.5f;

    [Header("Output")]
    [SerializeField] private bool quitWhenDone = false;
    [Tooltip("Record render thread, animation, skinning and particle markers (turn off if a build crashes at start).")]
    [SerializeField] private bool recordExtraMarkers = true;

    private const int MaxSamples = 30000;
    private readonly float[] frameMs = new float[MaxSamples];
    private readonly float[] mainMs = new float[MaxSamples];
    private readonly float[] physicsMs = new float[MaxSamples];
    private readonly float[] scriptMs = new float[MaxSamples];
    private readonly float[] gcKb = new float[MaxSamples];
    private readonly float[] renderMs = new float[MaxSamples];
    private readonly float[] animMs = new float[MaxSamples];
    private readonly float[] skinMs = new float[MaxSamples];
    private readonly float[] particleMs = new float[MaxSamples];
    private readonly float[] gpuMs = new float[MaxSamples];
    private readonly float[] renderThreadMs = new float[MaxSamples];
    private readonly FrameTiming[] frameTimings = new FrameTiming[1];
    private readonly float[] scratch = new float[MaxSamples];
    private int sampleCount;
    private int stallCount;
    private bool measuring;

    private ProfilerRecorder mainRecorder;
    private ProfilerRecorder physicsRecorder;
    private ProfilerRecorder scriptRecorder;
    private ProfilerRecorder fixedScriptRecorder;
    private ProfilerRecorder gcAllocRecorder;
    private ProfilerRecorder renderRecorder;
    private ProfilerRecorder animBeginRecorder;
    private ProfilerRecorder animEndRecorder;
    private ProfilerRecorder skinRecorder;
    private ProfilerRecorder particleRecorder;
    private readonly StringBuilder info = new StringBuilder();

    private string csvPath;
    private string infoPath;
    private float targetAngle;

    private CcdMode ccdMode;
    private readonly List<Rigidbody> props = new();
    private readonly List<Rigidbody> inFlight = new();

    private SpawnMode churnMode;
    private ObjectPool<GameObject> churnPool;
    private struct LiveObject
    {
        public GameObject go;
        public float despawnAt;
    }
    private readonly Queue<LiveObject> live = new();

    private int savedVSync = -1;
    private int savedTargetFrameRate = -1;

    private IEnumerator Start()
    {
        savedVSync = QualitySettings.vSyncCount;
        savedTargetFrameRate = Application.targetFrameRate;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        PrepareOutput();
        Step("output files created");

        if (navMeshSurface != null)
        {
            Step("building NavMesh");
            navMeshSurface.BuildNavMesh();
            Step("NavMesh built");
        }

        StartRecorders();
        Step("all profiler recorders started");
        Step(FrameTimingManager.IsFeatureEnabled()
            ? "FrameTimingManager enabled (gpu_ms_avg, ftm_render_thread_ms_avg recorded)"
            : "FrameTimingManager NOT enabled: turn on Player Settings > Frame Timing Stats; GPU columns left empty");
        yield return null;

        if (runPhysics) { Step("physics scenario"); yield return RunPhysics(); }
        if (runTunneling) { Step("tunneling scenario"); yield return RunTunneling(); }
        if (runPathfinding) { Step("pathfinding scenario"); yield return RunPathfinding(); }
        if (runPooling) { Step("pooling scenario"); yield return RunPooling(); }
        Step("finished");

        Debug.Log($"Benchmark finished. Results: {csvPath}");
        if (quitWhenDone)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    private void OnDestroy()
    {
        if (savedVSync >= 0)
        {
            QualitySettings.vSyncCount = savedVSync;
            Application.targetFrameRate = savedTargetFrameRate;
        }
        DisposeRecorder(ref mainRecorder);
        DisposeRecorder(ref physicsRecorder);
        DisposeRecorder(ref scriptRecorder);
        DisposeRecorder(ref fixedScriptRecorder);
        DisposeRecorder(ref gcAllocRecorder);
        DisposeRecorder(ref renderRecorder);
        DisposeRecorder(ref animBeginRecorder);
        DisposeRecorder(ref animEndRecorder);
        DisposeRecorder(ref skinRecorder);
        DisposeRecorder(ref particleRecorder);
    }

    private void Update()
    {
        if (target != null)
        {
            targetAngle += targetSpeed / targetCircleRadius * Time.deltaTime;
            target.position = new Vector3(Mathf.Cos(targetAngle), 0f, Mathf.Sin(targetAngle)) * targetCircleRadius + Vector3.up;
        }

        FrameTimingManager.CaptureFrameTimings();
        if (!measuring || sampleCount >= MaxSamples) return;

        float frame = Time.unscaledDeltaTime * 1000f;
        if (frame > stallThresholdMs)
        {
            stallCount++;
            return;
        }

        int i = sampleCount++;
        frameMs[i] = frame;
        mainMs[i] = Milliseconds(mainRecorder);
        physicsMs[i] = Milliseconds(physicsRecorder);
        float scripts = Milliseconds(scriptRecorder);
        float fixedScripts = Milliseconds(fixedScriptRecorder);
        scriptMs[i] = float.IsNaN(fixedScripts) ? scripts : scripts + fixedScripts;
        gcKb[i] = gcAllocRecorder.Valid ? gcAllocRecorder.LastValue / 1024f : float.NaN;
        renderMs[i] = Milliseconds(renderRecorder);
        float animBegin = Milliseconds(animBeginRecorder);
        float animEnd = Milliseconds(animEndRecorder);
        animMs[i] = float.IsNaN(animBegin) ? animEnd : (float.IsNaN(animEnd) ? animBegin : animBegin + animEnd);
        skinMs[i] = Milliseconds(skinRecorder);
        particleMs[i] = Milliseconds(particleRecorder);
        if (FrameTimingManager.GetLatestTimings(1, frameTimings) > 0)
        {
            gpuMs[i] = frameTimings[0].gpuFrameTime > 0 ? (float)frameTimings[0].gpuFrameTime : float.NaN;
            renderThreadMs[i] = frameTimings[0].cpuRenderThreadFrameTime > 0 ? (float)frameTimings[0].cpuRenderThreadFrameTime : float.NaN;
        }
        else
        {
            gpuMs[i] = float.NaN;
            renderThreadMs[i] = float.NaN;
        }
    }

    private void FixedUpdate()
    {
        if (ccdMode != CcdMode.InFlightOnly) return;
        for (int i = inFlight.Count - 1; i >= 0; i--)
        {
            Rigidbody rb = inFlight[i];
            if (rb == null || rb.linearVelocity.sqrMagnitude < 1f)
            {
                if (rb != null) rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                inFlight[i] = inFlight[inFlight.Count - 1];
                inFlight.RemoveAt(inFlight.Count - 1);
            }
        }
    }

    // ---------- Scenario 1: physics cost per CCD strategy ----------

    private IEnumerator RunPhysics()
    {
        foreach (CcdMode mode in Enum.GetValues(typeof(CcdMode)))
        {
            foreach (int count in propCounts)
            {
                Random.InitState(seed);
                ccdMode = mode;
                SpawnProps(count);
                Coroutine thrower = StartCoroutine(ThrowPropsLoop());
                yield return Measure("physics", mode.ToString(), count, "");
                StopCoroutine(thrower);
                ClearProps();
                yield return null;
            }
        }
        ccdMode = CcdMode.Discrete;
    }

    private void SpawnProps(int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "BenchProp";
            go.transform.position = RandomArenaPoint(Random.Range(0.5f, 3f));
            go.transform.localScale = Vector3.one * 0.6f;
            if (propMaterial != null) go.GetComponent<MeshRenderer>().sharedMaterial = propMaterial;
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = 2f;
            rb.collisionDetectionMode = ccdMode == CcdMode.AlwaysContinuous
                ? CollisionDetectionMode.ContinuousDynamic
                : CollisionDetectionMode.Discrete;
            props.Add(rb);
        }
    }

    private IEnumerator ThrowPropsLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(throwInterval);
        while (true)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(props.Count * throwFraction));
            for (int k = 0; k < n; k++)
            {
                Rigidbody rb = props[Random.Range(0, props.Count)];
                Vector2 dir = Random.insideUnitCircle.normalized;
                rb.linearVelocity = new Vector3(dir.x, 0.15f, dir.y) * Random.Range(throwSpeedRange.x, throwSpeedRange.y);

                if (ccdMode == CcdMode.InFlightOnly && rb.collisionDetectionMode != CollisionDetectionMode.ContinuousDynamic)
                {
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    inFlight.Add(rb);
                }
            }
            yield return wait;
        }
    }

    private void ClearProps()
    {
        foreach (Rigidbody rb in props)
            if (rb != null) Destroy(rb.gameObject);
        props.Clear();
        inFlight.Clear();
    }

    // ---------- Scenario 2: tunneling through a thin wall ----------

    private IEnumerator RunTunneling()
    {
        Vector3 origin = new Vector3(200f, 50f, 0f);
        float wallZ = origin.z + 10f;

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "TunnelingWall";
        wall.transform.position = new Vector3(origin.x, origin.y, wallZ);
        wall.transform.localScale = new Vector3(8f, 8f, tunnelingWallThickness);

        List<Rigidbody> shots = new List<Rigidbody>(tunnelingShots);
        int side = Mathf.CeilToInt(Mathf.Sqrt(tunnelingShots));

        foreach (CcdMode mode in Enum.GetValues(typeof(CcdMode)))
        {
            Random.InitState(seed);
            for (int i = 0; i < tunnelingShots; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.localScale = Vector3.one * 0.2f;
                float x = (i % side - side * 0.5f) * 0.3f;
                float y = (i / side - side * 0.5f) * 0.3f;
                go.transform.position = origin + new Vector3(x, y, 0f);
                Rigidbody rb = go.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.collisionDetectionMode = mode == CcdMode.Discrete
                    ? CollisionDetectionMode.Discrete
                    : CollisionDetectionMode.ContinuousDynamic;
                rb.linearVelocity = Vector3.forward * tunnelingSpeed * Random.Range(0.95f, 1.05f);
                shots.Add(rb);
            }

            yield return new WaitForSeconds(1f);

            int passed = 0;
            foreach (Rigidbody rb in shots)
            {
                if (rb.position.z > wallZ) passed++;
                Destroy(rb.gameObject);
            }
            shots.Clear();

            string extra = $"passed_through={passed}/{tunnelingShots}; speed={F(tunnelingSpeed)}m/s; wall={F(tunnelingWallThickness)}m; fixed_dt={F(Time.fixedDeltaTime)}s";
            WriteRow("tunneling", mode.ToString(), tunnelingShots, 0, 0, extra);
            Debug.Log($"[Benchmark] tunneling {mode}: {passed}/{tunnelingShots} passed through the wall");
            yield return null;
        }

        Destroy(wall);
    }

    // ---------- Scenario 3: NavMesh path + physics steering ----------

    private IEnumerator RunPathfinding()
    {
        if (enemyPrefab == null || target == null)
        {
            Debug.LogWarning("[Benchmark] pathfinding skipped: enemy prefab or target missing.");
            yield break;
        }

        List<Enemy> enemies = new List<Enemy>();
        foreach (float interval in repathIntervals)
        {
            foreach (int count in enemyCounts)
            {
                Random.InitState(seed);
                for (int i = 0; i < count; i++)
                {
                    Vector3 point = RandomArenaPoint(0f);
                    if (NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas)) point = hit.position;
                    Enemy e = Instantiate(enemyPrefab, point + Vector3.up, Quaternion.identity);
                    e.LogStateChanges = false;
                    e.SetTarget(target);
                    e.Navigator.RepathInterval = interval;
                    enemies.Add(e);
                }

                yield return Measure("pathfinding", $"repath_{F(interval)}s", count, "");

                foreach (Enemy e in enemies)
                    if (e != null) Destroy(e.gameObject);
                enemies.Clear();
                yield return null;
            }
        }
    }

    // ---------- Scenario 4: Instantiate/Destroy vs ObjectPool ----------

    private IEnumerator RunPooling()
    {
        if (churnPrefab == null)
        {
            Debug.LogWarning("[Benchmark] pooling skipped: churn prefab missing.");
            yield break;
        }

        foreach (SpawnMode mode in Enum.GetValues(typeof(SpawnMode)))
        {
            foreach (int rate in spawnsPerSecond)
            {
                Random.InitState(seed);
                churnMode = mode;
                if (mode == SpawnMode.ObjectPool)
                {
                    churnPool = new ObjectPool<GameObject>(
                        createFunc: () => Instantiate(churnPrefab),
                        actionOnGet: g => g.SetActive(true),
                        actionOnRelease: g => g.SetActive(false),
                        actionOnDestroy: g => Destroy(g),
                        collectionCheck: false,
                        defaultCapacity: 64,
                        maxSize: 2000);
                }

                Coroutine churn = StartCoroutine(ChurnLoop(rate));
                yield return Measure("pooling", mode.ToString(), rate, $"lifetime={F(churnLifetime)}s");
                StopCoroutine(churn);

                while (live.Count > 0) Despawn(live.Dequeue().go);
                churnPool?.Clear();
                churnPool = null;
                yield return null;
            }
        }
    }

    private IEnumerator ChurnLoop(int perSecond)
    {
        float accumulator = 0f;
        while (true)
        {
            accumulator += perSecond * Time.deltaTime;
            while (accumulator >= 1f)
            {
                accumulator -= 1f;
                SpawnChurn();
            }
            while (live.Count > 0 && live.Peek().despawnAt <= Time.time)
                Despawn(live.Dequeue().go);
            yield return null;
        }
    }

    private void SpawnChurn()
    {
        GameObject g = churnMode == SpawnMode.ObjectPool ? churnPool.Get() : Instantiate(churnPrefab);
        Vector3 p = RandomArenaPoint(2f);
        g.transform.position = p;
        if (g.TryGetComponent(out Rigidbody rb))
        {
            rb.position = p;
            rb.linearVelocity = Random.insideUnitSphere * 3f + Vector3.up * 4f;
        }
        live.Enqueue(new LiveObject { go = g, despawnAt = Time.time + churnLifetime });
    }

    private void Despawn(GameObject g)
    {
        if (g == null) return;
        if (churnMode == SpawnMode.ObjectPool && churnPool != null) churnPool.Release(g);
        else Destroy(g);
    }

    // ---------- Measuring ----------

    private IEnumerator Measure(string scenario, string variant, int count, string extra)
    {
        Debug.Log($"[Benchmark] {scenario} / {variant} / {count}: warming up");
        yield return new WaitForSeconds(warmupSeconds);

        sampleCount = 0;
        stallCount = 0;
        int gcBefore = GC.CollectionCount(0);
        measuring = true;
        float end = Time.realtimeSinceStartup + measureSeconds;
        while (Time.realtimeSinceStartup < end) yield return null;
        measuring = false;

        int collections = GC.CollectionCount(0) - gcBefore;
        WriteRow(scenario, variant, count, sampleCount, collections, extra);
    }

    private void WriteRow(string scenario, string variant, int count, int frames, int gcCollections, string extra)
    {
        string row = string.Join(",",
            scenario, variant, count.ToString(CultureInfo.InvariantCulture), frames.ToString(CultureInfo.InvariantCulture),
            F(Average(frameMs, frames)), F(Percentile(frameMs, frames, 0.5f)), F(Percentile(frameMs, frames, 0.95f)), F(Percentile(frameMs, frames, 0.99f)), F(Max(frameMs, frames)),
            F(Average(mainMs, frames)),
            F(Average(physicsMs, frames)), F(Percentile(physicsMs, frames, 0.95f)),
            F(Average(scriptMs, frames)),
            F(Average(gcKb, frames)), F(Max(gcKb, frames)),
            F(Average(renderMs, frames)), F(Average(animMs, frames)), F(Average(skinMs, frames)), F(Average(particleMs, frames)),
            F(Average(gpuMs, frames)), F(Average(renderThreadMs, frames)),
            gcCollections.ToString(CultureInfo.InvariantCulture),
            (frames > 0 ? stallCount : 0).ToString(CultureInfo.InvariantCulture),
            "\"" + extra + "\"");
        File.AppendAllText(csvPath, row + "\n");
        if (frames > 0)
            Debug.Log($"[Benchmark] {scenario} / {variant} / {count}: frame avg {F(Average(frameMs, frames))} ms, physics avg {F(Average(physicsMs, frames))} ms, GC {gcCollections}");
    }

    private void PrepareOutput()
    {
#if UNITY_EDITOR
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Benchmarks"));
#else
        string folder = Path.Combine(Application.persistentDataPath, "Benchmarks");
#endif
        Directory.CreateDirectory(folder);
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        csvPath = Path.Combine(folder, $"benchmark_{stamp}.csv");

        File.WriteAllText(csvPath,
            "scenario,variant,count,frames,frame_ms_avg,frame_ms_median,frame_ms_p95,frame_ms_p99,frame_ms_max," +
            "main_thread_ms_avg,physics_ms_avg,physics_ms_p95,scripts_ms_avg," +
            "gc_alloc_kb_per_frame_avg,gc_alloc_kb_per_frame_max," +
            "render_thread_ms_avg,animation_ms_avg,skinning_ms_avg,particles_ms_avg," +
            "gpu_ms_avg,ftm_render_thread_ms_avg,gc_collections,stalls,extra\n");

        infoPath = Path.Combine(folder, $"benchmark_{stamp}_info.txt");
        File.WriteAllText(infoPath,
            $"Unity {Application.unityVersion}, editor={Application.isEditor}, development={Debug.isDebugBuild}\n" +
            $"CPU {SystemInfo.processorType} ({SystemInfo.processorCount} threads), GPU {SystemInfo.graphicsDeviceName}, RAM {SystemInfo.systemMemorySize} MB\n" +
            $"fixed_dt={F(Time.fixedDeltaTime)}s, warmup={F(warmupSeconds)}s, measure={F(measureSeconds)}s, seed={seed}\n");
    }

    private void Step(string message)
    {
        string line = $"[{Time.realtimeSinceStartup:F1}s] {message}";
        Debug.Log("[Benchmark] " + line);
        if (!string.IsNullOrEmpty(infoPath)) File.AppendAllText(infoPath, line + "\n");
    }

    // ---------- Profiler recorders ----------

    private void StartRecorders()
    {
        List<ProfilerRecorderHandle> handles = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(handles);

        mainRecorder = StartFirst(handles, "main_thread", "Main Thread");
        physicsRecorder = StartFirst(handles, "physics", "FixedUpdate.PhysicsFixedUpdate", "Physics.Simulate", "Physics.Processing");
        scriptRecorder = StartFirst(handles, "scripts_update", "BehaviourUpdate", "Update.ScriptRunBehaviourUpdate");
        fixedScriptRecorder = StartFirst(handles, "scripts_fixed", "FixedBehaviourUpdate", "FixedUpdate.ScriptRunBehaviourFixedUpdate");
        gcAllocRecorder = StartFirst(handles, "gc_alloc", "GC Allocated In Frame");
        if (!recordExtraMarkers)
        {
            Step("extra markers disabled");
            return;
        }
        renderRecorder = StartFirst(handles, "render_thread", "Render Thread");
        animBeginRecorder = StartFirst(handles, "animation_begin", "PreLateUpdate.DirectorUpdateAnimationBegin", "Animators.Update");
        animEndRecorder = StartFirst(handles, "animation_end", "PreLateUpdate.DirectorUpdateAnimationEnd");
        skinRecorder = StartFirst(handles, "skinning", "PostLateUpdate.UpdateAllSkinnedMeshes", "MeshSkinning.Update");
        particleRecorder = StartFirst(handles, "particles", "PostLateUpdate.ParticleSystemEndUpdateAll", "ParticleSystem.EndUpdateAll");
    }

    private ProfilerRecorder StartFirst(List<ProfilerRecorderHandle> handles, string label, params string[] names)
    {
        foreach (string wanted in names)
        {
            foreach (ProfilerRecorderHandle h in handles)
            {
                ProfilerRecorderDescription d = ProfilerRecorderHandle.GetDescription(h);
                if (d.Name != wanted) continue;
                Step($"starting recorder {label}: '{d.Name}' ({d.Category.Name}, {d.UnitType})");
                ProfilerRecorder recorder = ProfilerRecorder.StartNew(d.Category, d.Name, 1);
                Step($"started {label}");
                return recorder;
            }
        }
        Step($"{label}: NOT FOUND (tried {string.Join(", ", names)}); column left empty");
        Debug.LogWarning($"[Benchmark] no profiler marker found for {label}");
        return default;
    }

    private static void DisposeRecorder(ref ProfilerRecorder recorder)
    {
        if (recorder.Valid) recorder.Dispose();
        recorder = default;
    }

    private static float Milliseconds(ProfilerRecorder recorder) =>
        recorder.Valid ? recorder.LastValue * 1e-6f : float.NaN;

    // ---------- Stats ----------

    private static float Average(float[] values, int n)
    {
        double sum = 0;
        int used = 0;
        for (int i = 0; i < n; i++)
        {
            if (float.IsNaN(values[i])) continue;
            sum += values[i];
            used++;
        }
        return used > 0 ? (float)(sum / used) : float.NaN;
    }

    private static float Max(float[] values, int n)
    {
        float max = float.NaN;
        for (int i = 0; i < n; i++)
            if (!float.IsNaN(values[i]) && (float.IsNaN(max) || values[i] > max)) max = values[i];
        return max;
    }

    private float Percentile(float[] values, int n, float p)
    {
        int used = 0;
        for (int i = 0; i < n; i++)
            if (!float.IsNaN(values[i])) scratch[used++] = values[i];
        if (used == 0) return float.NaN;
        Array.Sort(scratch, 0, used);
        int index = Mathf.Clamp(Mathf.CeilToInt(p * used) - 1, 0, used - 1);
        return scratch[index];
    }

    private static string F(float v) =>
        float.IsNaN(v) ? "" : v.ToString("0.###", CultureInfo.InvariantCulture);

    private Vector3 RandomArenaPoint(float height) =>
        new Vector3(Random.Range(-arenaHalfSize.x, arenaHalfSize.x), height, Random.Range(-arenaHalfSize.y, arenaHalfSize.y));
}
