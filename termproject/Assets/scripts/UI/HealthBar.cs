using TMPro;
using UnityEngine;
using UnityEngine.UI;

// References:
//   Image.fillAmount: https://docs.unity3d.com/Packages/com.unity.ugui@latest (Image, Filled)
//   RectTransform.anchorMax: https://docs.unity3d.com/ScriptReference/RectTransform-anchorMax.html
//   CanvasGroup:      https://docs.unity3d.com/Packages/com.unity.ugui@latest (Canvas Group)
[RequireComponent(typeof(Image))]
public class HealthBar : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private Color fullColor = new Color(0.3f, 0.9f, 0.3f);
    [SerializeField] private Color lowColor = new Color(0.9f, 0.2f, 0.2f);
    [Tooltip("Optional: shows 'current / max'.")]
    [SerializeField] private TMP_Text label;

    [Header("Visibility")]
    [Tooltip("Shows/hides the whole bar. Leave empty to always show it.")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private bool hideWhenFull = false;
    [SerializeField] private bool hideWhenDead = false;

    private Image bar;

    private void Awake() => bar = GetComponent<Image>();

    private void OnEnable()
    {
        if (health == null) return;
        health.Damaged += OnDamaged;
        health.Died += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (health == null) return;
        health.Damaged -= OnDamaged;
        health.Died -= Refresh;
    }

    private void Start() => Refresh();

    private void OnDamaged(float amount, float remaining) => Refresh();

    private void Refresh()
    {
        if (health == null || health.Max <= 0f) return;

        float t = Mathf.Clamp01(health.Current / health.Max);
        if (bar.type == Image.Type.Filled && bar.sprite != null)
        {
            bar.fillAmount = t;
        }
        else
        {
            Vector2 max = bar.rectTransform.anchorMax;
            max.x = t;
            bar.rectTransform.anchorMax = max;
        }
        bar.color = Color.Lerp(lowColor, fullColor, t);
        if (label != null) label.text = $"{Mathf.CeilToInt(health.Current)} / {Mathf.CeilToInt(health.Max)}";

        if (group != null)
        {
            bool hidden = (hideWhenFull && t >= 1f) || (hideWhenDead && !health.IsAlive);
            group.alpha = hidden ? 0f : 1f;
        }
    }
}
