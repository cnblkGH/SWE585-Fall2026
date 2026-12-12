using System.Collections.Generic;
using UnityEngine;

// References:
//   Object.FindObjectsByType: https://docs.unity3d.com/ScriptReference/Object.FindObjectsByType.html
public class PropRespawner : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [Tooltip("Props that fall below this height count as lost and are respawned too.")]
    [SerializeField] private float fallLimitY = -10f;

    private struct Prop
    {
        public Throwable item;
        public Vector3 position;
        public Quaternion rotation;
    }

    private readonly List<Prop> props = new();

    private void Awake()
    {
        if (game == null) game = FindAnyObjectByType<GameManager>();
    }

    private void OnEnable() => game.StateChanged += OnStateChanged;
    private void OnDisable() => game.StateChanged -= OnStateChanged;

    private void Start()
    {
        foreach (Throwable t in FindObjectsByType<Throwable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (t.GetComponent<EnemyProjectile>() != null) continue;
            props.Add(new Prop { item = t, position = t.transform.position, rotation = t.transform.rotation });
        }
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.WaveBreak) RespawnMissing();
    }

    public void RespawnMissing()
    {
        foreach (Prop p in props)
        {
            if (p.item == null) continue;
            bool missing = !p.item.gameObject.activeSelf || p.item.transform.position.y < fallLimitY;
            if (!missing) continue;

            p.item.transform.SetPositionAndRotation(p.position, p.rotation);
            p.item.gameObject.SetActive(true);
            p.item.Body.linearVelocity = Vector3.zero;
            p.item.Body.angularVelocity = Vector3.zero;
            p.item.ResetToIdle();
        }
    }
}
