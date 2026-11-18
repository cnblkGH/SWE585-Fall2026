using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    public bool playOnStart = false;
    [Range(0f, 1f)] public float volume = 0.5f;
    public Text hint;
    public string hintMessage = "Press M to Toggle Music";

    static MusicPlayer instance;

    AudioSource source;
    bool started;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            instance.AdoptHint(hint);
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        source = GetComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = volume;
    }

    void Start()
    {
        if (instance != this) return;

        ApplyHint();
        if (playOnStart) SetPlaying(true);
    }

    void Update()
    {
        if (instance != this) return;

        if (TogglePressed())
        {
            SetPlaying(!source.isPlaying);
        }
    }

    void AdoptHint(Text newHint)
    {
        hint = newHint;
        ApplyHint();
    }

    void ApplyHint()
    {
        if (hint != null) hint.text = hintMessage;
    }

    bool TogglePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.M);
#endif
    }

    void SetPlaying(bool on)
    {
        if (source.clip == null) return;

        if (on)
        {
            if (started) source.UnPause();
            else
            {
                source.Play();
                started = true;
            }
        }
        else if (started)
        {
            source.Pause();
        }
    }
}
