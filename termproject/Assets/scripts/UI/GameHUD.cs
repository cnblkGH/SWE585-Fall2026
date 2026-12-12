using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// References:
//   TextMeshPro rich text tags: https://docs.unity3d.com/Packages/com.unity.ugui@latest (TextMeshPro, Rich Text)
//   Time.unscaledDeltaTime:      https://docs.unity3d.com/ScriptReference/Time-unscaledDeltaTime.html
public class GameHUD : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text enemiesText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Graphic messageBackdrop;

    [Header("Animation")]
    [SerializeField] private float scoreCountSpeed = 6f;
    [SerializeField] private float popScale = 1.2f;
    [SerializeField] private float popTime = 0.25f;
    [SerializeField] private float bannerTime = 1.5f;
    [SerializeField] private float bannerFadeTime = 0.4f;
    [SerializeField] private float backdropAlpha = 0.45f;

    [Header("Colours")]
    [SerializeField] private Color accent = new Color(1f, 0.8f, 0.35f);
    [SerializeField] private Color danger = new Color(1f, 0.38f, 0.32f);
    [SerializeField] private Color good = new Color(0.5f, 1f, 0.62f);
    [SerializeField] private int lowEnemyCount = 3;

    private const string Label = "<size=55%><color=#FFFFFFB0>";
    private const string LabelEnd = "</color></size>";

    private float shownScore;
    private int displayedScore = -1;
    private float bannerTimer;
    private int lastCountdown = -1;
    private float messagePop;
    private float wavePop;
    private float scorePop;
    private bool messageVisible;
    private float messageAlpha;

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        game.WaveStarted += OnWaveStarted;
        game.EnemiesRemainingChanged += OnEnemiesChanged;
    }

    private void OnDisable()
    {
        game.StateChanged -= OnStateChanged;
        game.WaveStarted -= OnWaveStarted;
        game.EnemiesRemainingChanged -= OnEnemiesChanged;
    }

    private void Start()
    {
        shownScore = game.Score;
        SetWave(Mathf.Max(1, game.WaveNumber), false);
        OnEnemiesChanged(game.EnemiesRemaining);
        OnStateChanged(game.State);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        UpdateScore(dt);
        UpdateMessage(dt);

        wavePop = Mathf.Max(0f, wavePop - dt);
        scorePop = Mathf.Max(0f, scorePop - dt);
        messagePop = Mathf.Max(0f, messagePop - dt);
        ApplyPop(waveText, wavePop);
        ApplyPop(scoreText, scorePop);
        ApplyPop(messageText, messagePop);
    }

    private void UpdateScore(float dt)
    {
        int target = game.Score;
        if (Mathf.Abs(target - shownScore) > 0.5f)
        {
            float step = Mathf.Max(20f, Mathf.Abs(target - shownScore) * scoreCountSpeed) * dt;
            shownScore = Mathf.MoveTowards(shownScore, target, step);
        }
        else shownScore = target;

        int rounded = Mathf.RoundToInt(shownScore);
        if (rounded == displayedScore) return;
        if (rounded > displayedScore && displayedScore >= 0) scorePop = popTime * 0.6f;
        displayedScore = rounded;
        scoreText.text = $"{Label}SCORE{LabelEnd}  {rounded.ToString("N0", CultureInfo.InvariantCulture)}";
    }

    private void UpdateMessage(float dt)
    {
        GameManager.GameState state = game.State;

        if (state == GameManager.GameState.WaveBreak)
        {
            int countdown = Mathf.CeilToInt(game.BreakTimeLeft);
            if (countdown != lastCountdown)
            {
                lastCountdown = countdown;
                string title = game.WaveNumber == 0 ? "GET READY" : $"WAVE {game.WaveNumber} CLEARED";
                string sub = $"next wave in <color=#{Hex(accent)}>{Mathf.Max(countdown, 1)}</color>";
                ShowMessage(title, sub, Color.white);
                messagePop = popTime;
            }
        }
        else if (state == GameManager.GameState.Playing && messageVisible)
        {
            bannerTimer -= dt;
            if (bannerTimer <= 0f) messageVisible = false;
        }

        float targetAlpha = messageVisible ? 1f : 0f;
        messageAlpha = Mathf.MoveTowards(messageAlpha, targetAlpha, dt / Mathf.Max(0.01f, bannerFadeTime));
        Color c = messageText.color;
        c.a = messageAlpha;
        messageText.color = c;
        if (messageBackdrop != null)
        {
            Color b = messageBackdrop.color;
            b.a = messageAlpha * backdropAlpha;
            messageBackdrop.color = b;
        }
    }

    private void OnWaveStarted(int wave)
    {
        SetWave(wave, true);
        bool last = wave >= game.WaveCount;
        ShowMessage(last ? "FINAL WAVE" : $"WAVE {wave}", last ? "survive it" : "fight!", last ? danger : accent);
        bannerTimer = bannerTime;
        messagePop = popTime;
        lastCountdown = -1;
    }

    private void OnEnemiesChanged(int remaining)
    {
        string value;
        if (game.State == GameManager.GameState.Playing && remaining == 0) value = $"<color=#{Hex(good)}>CLEAR</color>";
        else if (remaining > 0 && remaining <= lowEnemyCount) value = $"<color=#{Hex(danger)}>{remaining}</color>";
        else value = remaining.ToString(CultureInfo.InvariantCulture);
        enemiesText.text = $"{Label}ENEMIES{LabelEnd}  {value}";
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        string stats = $"wave {Mathf.Max(1, game.WaveNumber)}   ·   score {game.Score.ToString("N0", CultureInfo.InvariantCulture)}";
        switch (state)
        {
            case GameManager.GameState.Paused:
                ShowMessage("PAUSED", "<b>Esc</b>  resume        <b>R</b>  restart", Color.white);
                break;
            case GameManager.GameState.GameOver:
                ShowMessage("YOU FELL", $"{stats}\n<size=80%><b>R</b>  try again</size>", danger);
                messagePop = popTime;
                break;
            case GameManager.GameState.Victory:
                ShowMessage("ARENA CLEARED", $"{stats}\n<size=80%><b>R</b>  play again</size>", good);
                messagePop = popTime;
                break;
            case GameManager.GameState.WaveBreak:
                lastCountdown = -1;
                break;
            case GameManager.GameState.Playing:
                if (bannerTimer <= 0f) messageVisible = false;
                break;
        }
    }

    private void SetWave(int wave, bool pop)
    {
        waveText.text = $"{Label}WAVE{LabelEnd}  {wave}{Label} / {game.WaveCount}{LabelEnd}";
        if (pop) wavePop = popTime;
    }

    private void ShowMessage(string title, string subtitle, Color titleColor)
    {
        messageText.text = $"<color=#{Hex(titleColor)}>{title}</color>\n<size=42%>{subtitle}</size>";
        messageVisible = true;
    }

    private void ApplyPop(TMP_Text text, float remaining)
    {
        if (text == null) return;
        float t = popTime > 0f ? Mathf.Clamp01(remaining / popTime) : 0f;
        text.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, popScale, t * t);
    }

    private static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
}
