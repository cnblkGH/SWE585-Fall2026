using System.Collections.Generic;
using UnityEngine;

// References:
//   AudioSource:          https://docs.unity3d.com/ScriptReference/AudioSource.html
//   AudioListener.pause:  https://docs.unity3d.com/ScriptReference/AudioListener-pause.html
//   3D sound settings:    https://docs.unity3d.com/Manual/class-AudioSource.html
public class AudioManager : MonoBehaviour
{
    [SerializeField] private SoundLibrary library;
    [SerializeField] private TelekinesisController playerTelekinesis;
    [SerializeField] private Health playerHealth;
    [SerializeField] private GameManager game;

    [Header("Voices")]
    [SerializeField] private int voiceCount = 24;
    [SerializeField] private float minDistance = 3f;
    [SerializeField] private float maxDistance = 45f;

    [Header("Impacts")]
    [Tooltip("Impacts slower than this (m/s) make no sound.")]
    [SerializeField] private float impactMinSpeed = 2.5f;
    [Tooltip("Impact speed (m/s) that plays at full volume.")]
    [SerializeField] private float impactFullSpeed = 18f;
    [Tooltip("Props at least this heavy use the heavy impact sound.")]
    [SerializeField] private float heavyMass = 4f;
    [Tooltip("Minimum seconds between two impact sounds from the same prop (stops bounce spam).")]
    [SerializeField] private float impactCooldown = 0.08f;

    private readonly List<AudioSource> voices = new();
    private int nextVoice;
    private AudioSource holdSource;
    private readonly Dictionary<Throwable, float> lastImpact = new();

    private void Awake()
    {
        for (int i = 0; i < voiceCount; i++)
            voices.Add(CreateSource($"Voice {i}"));
        holdSource = CreateSource("HoldLoop");
        holdSource.loop = true;
    }

    private AudioSource CreateSource(string sourceName)
    {
        GameObject go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = minDistance;
        s.maxDistance = maxDistance;
        s.dopplerLevel = 0f;
        return s;
    }

    private void OnEnable()
    {
        Throwable.AnyImpacted += OnImpact;
        Health.AnyDamaged += OnDamaged;
        Health.AnyDied += OnDied;
        ExplosiveBarrel.AnyExploded += OnExploded;
        Enemy.AnyAttacked += OnEnemyAttacked;
        if (playerTelekinesis != null)
        {
            playerTelekinesis.Grabbed += OnGrabbed;
            playerTelekinesis.Thrown += OnThrown;
            playerTelekinesis.Dropped += OnDropped;
        }
        if (game != null)
        {
            game.WaveStarted += OnWaveStarted;
            game.StateChanged += OnStateChanged;
        }
    }

    private void OnDisable()
    {
        Throwable.AnyImpacted -= OnImpact;
        Health.AnyDamaged -= OnDamaged;
        Health.AnyDied -= OnDied;
        ExplosiveBarrel.AnyExploded -= OnExploded;
        Enemy.AnyAttacked -= OnEnemyAttacked;
        if (playerTelekinesis != null)
        {
            playerTelekinesis.Grabbed -= OnGrabbed;
            playerTelekinesis.Thrown -= OnThrown;
            playerTelekinesis.Dropped -= OnDropped;
        }
        if (game != null)
        {
            game.WaveStarted -= OnWaveStarted;
            game.StateChanged -= OnStateChanged;
        }
        AudioListener.pause = false;
    }

    private void Update()
    {
        if (holdSource.isPlaying && playerTelekinesis != null && playerTelekinesis.Held != null)
            holdSource.transform.position = playerTelekinesis.Held.transform.position;
    }

    public void Play(Sfx id, Vector3 position, float volumeScale = 1f)
    {
        SoundLibrary.Entry entry = library != null ? library.Get(id) : null;
        if (entry == null || entry.clips == null || entry.clips.Length == 0) return;
        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
        if (clip == null) return;

        AudioSource source = NextVoice();
        source.transform.position = position;
        source.clip = clip;
        source.volume = entry.volume * Mathf.Clamp01(volumeScale);
        source.pitch = Random.Range(entry.pitchRange.x, entry.pitchRange.y);
        source.spatialBlend = entry.spatialBlend;
        source.Play();
    }

    private AudioSource NextVoice()
    {
        for (int i = 0; i < voices.Count; i++)
        {
            AudioSource candidate = voices[(nextVoice + i) % voices.Count];
            if (!candidate.isPlaying)
            {
                nextVoice = (nextVoice + i + 1) % voices.Count;
                return candidate;
            }
        }
        AudioSource oldest = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Count;
        return oldest;
    }

    // ---- Gameplay events ----

    private void OnImpact(Throwable t, Collision c, float speed)
    {
        if (speed < impactMinSpeed) return;
        float now = Time.time;
        if (lastImpact.TryGetValue(t, out float last) && now - last < impactCooldown) return;
        lastImpact[t] = now;

        float loudness = Mathf.InverseLerp(impactMinSpeed, impactFullSpeed, speed);
        Sfx sound = t.Body.mass >= heavyMass ? Sfx.ImpactHeavy : Sfx.ImpactLight;
        Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : t.transform.position;
        Play(sound, point, 0.3f + 0.7f * loudness);
    }

    private void OnDamaged(Health h, float amount)
    {
        if (h == playerHealth) Play(Sfx.PlayerHurt, h.transform.position);
        else if (h.IsAlive) Play(Sfx.EnemyHit, h.transform.position);
    }

    private void OnDied(Health h)
    {
        Play(h == playerHealth ? Sfx.PlayerDeath : Sfx.EnemyDeath, h.transform.position);
    }

    private void OnExploded(ExplosiveBarrel barrel) => Play(Sfx.Explosion, barrel.transform.position);

    private void OnEnemyAttacked(Enemy enemy) =>
        Play(enemy is Thrower ? Sfx.ThrowerThrow : Sfx.RusherAttack, enemy.transform.position);

    private void OnGrabbed(Throwable t)
    {
        Play(Sfx.Grab, t.transform.position);
        SoundLibrary.Entry loop = library != null ? library.Get(Sfx.HoldLoop) : null;
        if (loop == null || loop.clips == null || loop.clips.Length == 0 || loop.clips[0] == null) return;
        holdSource.clip = loop.clips[0];
        holdSource.volume = loop.volume;
        holdSource.pitch = 1f;
        holdSource.spatialBlend = loop.spatialBlend;
        holdSource.transform.position = t.transform.position;
        holdSource.Play();
    }

    private void OnThrown(Throwable t)
    {
        holdSource.Stop();
        Play(Sfx.Throw, t.transform.position);
    }

    private void OnDropped(Throwable t)
    {
        holdSource.Stop();
        Play(Sfx.Drop, t.transform.position);
    }

    private void OnWaveStarted(int wave) => Play(Sfx.WaveStart, transform.position);

    private void OnStateChanged(GameManager.GameState state)
    {
        AudioListener.pause = state == GameManager.GameState.Paused;
        if (state == GameManager.GameState.GameOver) Play(Sfx.GameOver, transform.position);
        else if (state == GameManager.GameState.Victory) Play(Sfx.Victory, transform.position);
    }
}
