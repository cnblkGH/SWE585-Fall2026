using System;
using UnityEngine;

// References:
//   ParticleSystem.Play / Clear: https://docs.unity3d.com/ScriptReference/ParticleSystem.html
//   Scaling mode (Hierarchy):    https://docs.unity3d.com/ScriptReference/ParticleSystemScalingMode.Hierarchy.html
public class ExplosionEffect : MonoBehaviour
{
    [Tooltip("The blast radius this effect is authored for; other radii scale the whole effect.")]
    [SerializeField] private float referenceRadius = 4f;
    [Tooltip("Seconds until the effect goes back to the pool (longest particle lifetime).")]
    [SerializeField] private float duration = 3f;

    [Header("Flash light")]
    [SerializeField] private Light flashLight;
    [SerializeField] private float lightIntensity = 12f;
    [SerializeField] private float lightTime = 0.4f;

    private ParticleSystem[] systems;
    private float timer;
    private bool playing;
    private Action onDone;

    private void Awake()
    {
        systems = GetComponentsInChildren<ParticleSystem>(true);
        if (flashLight != null) flashLight.intensity = 0f;
    }

    public void Play(float radius, Action done)
    {
        onDone = done;
        timer = 0f;
        playing = true;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one * (radius / referenceRadius);

        foreach (ParticleSystem ps in systems)
        {
            ps.Clear(false);
            ps.Play(false);
        }
        if (flashLight != null)
        {
            flashLight.range = radius * 3f;
            flashLight.intensity = lightIntensity;
        }
    }

    private void Update()
    {
        if (!playing) return;
        timer += Time.deltaTime;

        if (flashLight != null)
            flashLight.intensity = Mathf.Lerp(lightIntensity, 0f, timer / lightTime);

        if (timer >= duration)
        {
            playing = false;
            foreach (ParticleSystem ps in systems) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            onDone?.Invoke();
        }
    }
}
