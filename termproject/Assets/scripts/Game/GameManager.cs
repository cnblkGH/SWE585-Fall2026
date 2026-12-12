using System.Collections.Generic;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// References:
//   Time.timeScale:         https://docs.unity3d.com/ScriptReference/Time-timeScale.html
//   SceneManager.LoadScene: https://docs.unity3d.com/ScriptReference/SceneManagement.SceneManager.LoadScene.html
//   Coroutines:             https://docs.unity3d.com/Manual/Coroutines.html
//   Keyboard.current:       https://docs.unity3d.com/Packages/com.unity.inputsystem@latest (Keyboard)
//   Cursor.lockState:       https://docs.unity3d.com/ScriptReference/Cursor-lockState.html
public class GameManager : MonoBehaviour
{
    public enum GameState { WaveBreak, Playing, Paused, GameOver, Victory }

    [SerializeField] private WaveData[] waves;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private Health playerHealth;
    [Tooltip("Switched off while paused or after the game ends.")]
    [SerializeField] private PlayerMovement playerMovement;
    [Tooltip("Switched off while paused or after the game ends.")]
    [SerializeField] private TelekinesisController telekinesis;
    [SerializeField] private float firstWaveDelay = 3f;
    [SerializeField] private float waveBreakDuration = 5f;

    public GameState State { get; private set; } = GameState.WaveBreak;
    public int WaveNumber { get; private set; }
    public int WaveCount => waves.Length;
    public int Score { get; private set; }
    public int EnemiesRemaining { get; private set; }
    public float BreakTimeLeft { get; private set; }

    public event Action<GameState> StateChanged;
    public event Action<int> WaveStarted;
    public event Action<int> ScoreChanged;
    public event Action<int> EnemiesRemainingChanged;

    private GameState stateBeforePause;
    private Coroutine spawnRoutine;

    private void Awake()
    {
        if (spawner == null) spawner = GetComponent<EnemySpawner>();
    }

    private void OnEnable()
    {
        spawner.EnemyKilled += OnEnemyKilled;
        if (playerHealth != null) playerHealth.Died += OnPlayerDied;
    }

    private void OnDisable()
    {
        spawner.EnemyKilled -= OnEnemyKilled;
        if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        PrewarmEnemies();
        BreakTimeLeft = firstWaveDelay;
        SetState(GameState.WaveBreak);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) TogglePause();
            if (keyboard.rKey.wasPressedThisFrame && State is GameState.Paused or GameState.GameOver or GameState.Victory)
                Restart();
        }

        if (State == GameState.WaveBreak)
        {
            BreakTimeLeft -= Time.deltaTime;
            if (BreakTimeLeft <= 0f) StartNextWave();
        }
    }

    private void PrewarmEnemies()
    {
        var needed = new Dictionary<Enemy, int>();
        foreach (WaveData wave in waves)
        {
            if (wave == null) continue;
            var inWave = new Dictionary<Enemy, int>();
            foreach (WaveData.SpawnGroup group in wave.groups)
            {
                if (group.enemyPrefab == null) continue;
                inWave.TryGetValue(group.enemyPrefab, out int n);
                inWave[group.enemyPrefab] = n + group.count;
            }
            foreach (var pair in inWave)
                if (!needed.TryGetValue(pair.Key, out int max) || pair.Value > max) needed[pair.Key] = pair.Value;
        }
        foreach (var pair in needed) spawner.Prewarm(pair.Key, pair.Value);
    }

    private void StartNextWave()
    {
        WaveData wave = waves[WaveNumber];
        WaveNumber++;
        EnemiesRemaining = wave.TotalCount;

        SetState(GameState.Playing);
        WaveStarted?.Invoke(WaveNumber);
        EnemiesRemainingChanged?.Invoke(EnemiesRemaining);

        spawnRoutine = StartCoroutine(SpawnWave(wave));
    }

    private IEnumerator SpawnWave(WaveData wave)
    {
        foreach (WaveData.SpawnGroup group in wave.groups)
        {
            if (group.enemyPrefab == null) continue;
            for (int i = 0; i < group.count; i++)
            {
                spawner.Spawn(group.enemyPrefab);
                yield return new WaitForSeconds(wave.spawnInterval);
            }
        }
        spawnRoutine = null;
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        Score += enemy.Data.scoreValue;
        ScoreChanged?.Invoke(Score);

        EnemiesRemaining = Mathf.Max(0, EnemiesRemaining - 1);
        EnemiesRemainingChanged?.Invoke(EnemiesRemaining);

        if (EnemiesRemaining == 0 && State == GameState.Playing) OnWaveCleared();
    }

    private void OnWaveCleared()
    {
        if (WaveNumber >= waves.Length)
        {
            SetState(GameState.Victory);
            return;
        }
        BreakTimeLeft = waveBreakDuration;
        SetState(GameState.WaveBreak);
    }

    private void OnPlayerDied()
    {
        if (spawnRoutine != null) StopCoroutine(spawnRoutine);
        spawnRoutine = null;
        SetState(GameState.GameOver);
    }

    private void TogglePause()
    {
        if (State == GameState.Paused) SetState(stateBeforePause);
        else if (State is GameState.Playing or GameState.WaveBreak)
        {
            stateBeforePause = State;
            SetState(GameState.Paused);
        }
    }

    private void SetState(GameState next)
    {
        State = next;

        bool frozen = next is GameState.Paused or GameState.GameOver or GameState.Victory;
        Time.timeScale = frozen ? 0f : 1f;
        if (playerMovement != null) playerMovement.enabled = !frozen;
        if (telekinesis != null) telekinesis.enabled = !frozen;
        Cursor.lockState = frozen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = frozen;

        StateChanged?.Invoke(next);
    }

    private void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
