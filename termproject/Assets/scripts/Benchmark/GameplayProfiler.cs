using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

// References:
//   Physics.OverlapSphereNonAlloc: https://docs.unity3d.com/ScriptReference/Physics.OverlapSphereNonAlloc.html
//   Application.persistentDataPath: https://docs.unity3d.com/ScriptReference/Application-persistentDataPath.html
public class GameplayProfiler : MonoBehaviour
{
    [Tooltip("Untick (or remove this component) for normal play and for the final game build.")]
    [SerializeField] private bool autoplay = true;
    [SerializeField] private GameManager game;
    [SerializeField] private TelekinesisController player;

    [Header("Autopilot")]
    [SerializeField] private float throwInterval = 0.6f;
    [SerializeField] private float throwSpeed = 22f;
    [SerializeField] private float searchRadius = 40f;
    [SerializeField] private bool quitWhenDone = true;

    private readonly Collider[] hits = new Collider[128];
    private readonly List<Throwable> props = new();
    private MetricsRecorder metrics;
    private string csvPath;
    private float throwTimer;
    private int explosions;
    private int kills;
    private int throws;
    private int totalKills, totalExplosions, totalThrows;
    private int currentWave;
    private bool measuringWave;
    private MetricsRecorder runMetrics;
    private int savedVSync = -1;
    private int savedTargetFrameRate = -1;

    private void Awake()
    {
        if (!autoplay) { enabled = false; return; }
        if (game == null) game = FindAnyObjectByType<GameManager>();
        if (player == null) player = FindAnyObjectByType<TelekinesisController>();
    }

    private void OnEnable()
    {
        if (!autoplay) return;
        game.StateChanged += OnStateChanged;
        ExplosiveBarrel.AnyExploded += OnExploded;
        Health.AnyDied += OnDied;
    }

    private void OnDisable()
    {
        if (!autoplay) return;
        if (savedVSync >= 0)
        {
            QualitySettings.vSyncCount = savedVSync;
            Application.targetFrameRate = savedTargetFrameRate;
        }
        game.StateChanged -= OnStateChanged;
        ExplosiveBarrel.AnyExploded -= OnExploded;
        Health.AnyDied -= OnDied;
        metrics?.Dispose();
        runMetrics?.Dispose();
    }

    private void Start()
    {
        savedVSync = QualitySettings.vSyncCount;
        savedTargetFrameRate = Application.targetFrameRate;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        Health playerHealth = player.GetComponent<Health>();
        if (playerHealth != null) playerHealth.Invulnerable = true;

        foreach (Throwable t in FindObjectsByType<Throwable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.GetComponent<EnemyProjectile>() == null) props.Add(t);

        metrics = new MetricsRecorder();
        runMetrics = new MetricsRecorder();
        PrepareOutput();
        runMetrics.Begin();
    }

    private void Update()
    {
        metrics.Sample();
        runMetrics.Sample();

        if (game.State != GameManager.GameState.Playing) return;
        throwTimer -= Time.deltaTime;
        if (throwTimer > 0f) return;
        throwTimer = throwInterval;
        ThrowAtNearestEnemy();
    }

    private void ThrowAtNearestEnemy()
    {
        Vector3 origin = player.transform.position;
        int count = Physics.OverlapSphereNonAlloc(origin, searchRadius, hits, ~0, QueryTriggerInteraction.Ignore);
        Enemy target = null;
        float best = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Rigidbody rb = hits[i].attachedRigidbody;
            if (rb == null || !rb.TryGetComponent(out Enemy e) || !e.Health.IsAlive) continue;
            float d = (rb.position - origin).sqrMagnitude;
            if (d < best) { best = d; target = e; }
        }
        if (target == null) return;

        Throwable prop = null;
        float propBest = float.MaxValue;
        foreach (Throwable t in props)
        {
            if (t == null || !t.gameObject.activeInHierarchy || t.CurrentState != Throwable.State.Idle) continue;
            float d = (t.transform.position - origin).sqrMagnitude;
            if (d < propBest) { propBest = d; prop = t; }
        }
        if (prop == null) return;

        Vector3 toTarget = target.Body.position - origin;
        toTarget.y = 0f;
        Vector3 start = origin + Vector3.up * 2f + toTarget.normalized * 1.5f;
        prop.Body.position = start;
        prop.transform.position = start;
        Vector3 aim = target.Body.position + Vector3.up * 0.5f;
        prop.OnThrown((aim - start).normalized * throwSpeed, player.gameObject);
        throws++;
        totalThrows++;
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Playing && !measuringWave)
        {
            currentWave = game.WaveNumber;
            explosions = kills = throws = 0;
            metrics.Begin();
            measuringWave = true;
        }
        else if (state != GameManager.GameState.Playing && state != GameManager.GameState.Paused && measuringWave)
        {
            measuringWave = false;
            WriteRow($"wave {currentWave}", metrics.End());
        }

        if (state == GameManager.GameState.Victory || state == GameManager.GameState.GameOver)
        {
            kills = totalKills;
            explosions = totalExplosions;
            throws = totalThrows;
            WriteRow("whole run", runMetrics.End());
            Debug.Log($"[GameplayProfiler] finished. Results: {csvPath}");
            if (quitWhenDone)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }

    private void OnExploded(ExplosiveBarrel b) { explosions++; totalExplosions++; }

    private void OnDied(Health h)
    {
        if (h.GetComponent<Enemy>() != null) { kills++; totalKills++; }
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
        csvPath = Path.Combine(folder, $"gameplay_{stamp}.csv");
        File.WriteAllText(csvPath, "segment," + MetricsRecorder.Header + ",enemy_kills,explosions,auto_throws\n");
        File.WriteAllText(Path.Combine(folder, $"gameplay_{stamp}_info.txt"),
            $"Unity {Application.unityVersion}, editor={Application.isEditor}, development={Debug.isDebugBuild}\n" +
            $"CPU {SystemInfo.processorType} ({SystemInfo.processorCount} threads), GPU {SystemInfo.graphicsDeviceName}, RAM {SystemInfo.systemMemorySize} MB\n" +
            $"Resolution {Screen.width}x{Screen.height}, quality '{QualitySettings.names[QualitySettings.GetQualityLevel()]}'\n" +
            $"FrameTimingManager enabled: {metrics.FrameTimingEnabled}\n" +
            $"Markers: {metrics.Markers}\n" +
            $"Autopilot: throw every {throwInterval.ToString(CultureInfo.InvariantCulture)} s at {throwSpeed.ToString(CultureInfo.InvariantCulture)} m/s, player invulnerable\n");
    }

    private void WriteRow(string segment, string metricsRow)
    {
        File.AppendAllText(csvPath, $"{segment},{metricsRow},{kills},{explosions},{throws}\n");
        Debug.Log($"[GameplayProfiler] {segment}: {metricsRow}");
    }
}
