using UnityEngine;
using UnityEngine.UI;

// References:
//   UI Image: https://docs.unity3d.com/Packages/com.unity.ugui@latest (Image)
[RequireComponent(typeof(Image))]
public class Crosshair : MonoBehaviour
{
    [SerializeField] private TelekinesisController telekinesis;
    [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField] private Color targetColor = new Color(0.3f, 1f, 0.9f, 1f);
    [SerializeField] private Color holdingColor = new Color(1f, 0.6f, 0.2f, 1f);

    private Image image;

    private void Awake() => image = GetComponent<Image>();

    private void Update()
    {
        if (telekinesis == null) return;

        if (telekinesis.Held != null) image.color = holdingColor;
        else if (telekinesis.FindGrabTarget() != null) image.color = targetColor;
        else image.color = idleColor;
    }
}
