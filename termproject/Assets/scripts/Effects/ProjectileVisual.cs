using UnityEngine;

// References:
//   TrailRenderer:          https://docs.unity3d.com/ScriptReference/TrailRenderer.html
//   MaterialPropertyBlock:  https://docs.unity3d.com/ScriptReference/MaterialPropertyBlock.html
//   ParticleSystem.Emit (EmitParams): https://docs.unity3d.com/ScriptReference/ParticleSystem.Emit.html
public class ProjectileVisual : MonoBehaviour
{
    [SerializeField] private Renderer core;
    [SerializeField] private TrailRenderer trail;
    [SerializeField] private ParticleSystem aura;
    [SerializeField] private ParticleSystem impactSparks;
    [SerializeField] private Light glow;

    [SerializeField] private Color enemyColor = new Color(1f, 0.4f, 0.1f);
    [SerializeField] private Color playerColor = new Color(0.25f, 0.9f, 1f);
    [SerializeField] private float emissionStrength = 4f;
    [SerializeField] private float pulseSpeed = 12f;
    [SerializeField] private float lightIntensity = 2.5f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private Throwable throwable;
    private MaterialPropertyBlock block;
    private bool caught;
    private System.Action<Throwable, Collision, float> impactHandler;

    private void Awake()
    {
        throwable = GetComponentInParent<Throwable>();
        block = new MaterialPropertyBlock();
        impactHandler = OnImpact;
    }

    private void OnEnable()
    {
        caught = false;
        SetColor(enemyColor);
        if (trail != null) trail.Clear();
        if (aura != null) aura.Play();
        if (throwable != null) throwable.Impacted += impactHandler;
    }

    private void OnDisable()
    {
        if (throwable != null) throwable.Impacted -= impactHandler;
    }

    private void Update()
    {
        if (!caught && throwable != null && throwable.CurrentState == Throwable.State.Held)
        {
            caught = true;
            SetColor(playerColor);
        }

        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * pulseSpeed);
        if (glow != null) glow.intensity = lightIntensity * pulse;
        if (core != null)
        {
            core.GetPropertyBlock(block);
            block.SetColor(EmissionColor, (caught ? playerColor : enemyColor) * emissionStrength * pulse);
            core.SetPropertyBlock(block);
        }
    }

    private void OnImpact(Throwable t, Collision collision, float speed)
    {
        if (impactSparks == null || speed < 3f) return;
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams
        {
            position = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position,
            applyShapeToPosition = true
        };
        impactSparks.Emit(p, 12);
    }

    private void SetColor(Color c)
    {
        if (core != null)
        {
            core.GetPropertyBlock(block);
            block.SetColor(BaseColor, Color.Lerp(c, Color.white, 0.5f));
            block.SetColor(EmissionColor, c * emissionStrength);
            core.SetPropertyBlock(block);
        }
        if (trail != null)
        {
            trail.startColor = new Color(c.r, c.g, c.b, 0.9f);
            trail.endColor = new Color(c.r, c.g, c.b, 0f);
        }
        if (aura != null)
        {
            ParticleSystem.MainModule main = aura.main;
            main.startColor = c;
        }
        if (impactSparks != null)
        {
            ParticleSystem.MainModule main = impactSparks.main;
            main.startColor = Color.Lerp(c, Color.white, 0.4f);
        }
        if (glow != null) glow.color = c;
    }
}
