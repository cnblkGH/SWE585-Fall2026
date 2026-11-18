using System.Collections;
using UnityEngine;

public class TrapController : MonoBehaviour
{
    public Rigidbody leftPanel;
    public Rigidbody rightPanel;

    public float startDelay = 2f;
    public float closedTime = 3f;
    public float openTime = 2.5f;
    public float moveTime = 0.6f;
    public float openAngle = 90f;

    void Start()
    {
        StartCoroutine(TrapCycle());
    }

    IEnumerator TrapCycle()
    {
        SetAngle(0f);
        yield return new WaitForSeconds(startDelay);

        while (true)
        {
            yield return Swing(0f, openAngle);
            yield return new WaitForSeconds(openTime);
            yield return Swing(openAngle, 0f);
            yield return new WaitForSeconds(closedTime);
        }
    }

    IEnumerator Swing(float from, float to)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.fixedDeltaTime / moveTime;
            SetAngle(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
            yield return new WaitForFixedUpdate();
        }
        SetAngle(to);
    }

    void SetAngle(float angle)
    {
        leftPanel.MoveRotation(Quaternion.Euler(0f, 0f, -angle));
        rightPanel.MoveRotation(Quaternion.Euler(0f, 0f, angle));
    }
}
