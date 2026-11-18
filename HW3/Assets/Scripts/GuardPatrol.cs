using System.Collections;
using UnityEngine;

public class GuardPatrol : MonoBehaviour
{
    public GameManager gameManager;
    public Vector3 pointA;
    public Vector3 pointB;
    public bool startAtB;
    public float speed = 2.5f;
    public float waitTime = 0.5f;
    public float startDelay;
    public float turnSpeed = 360f;

    Rigidbody body;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    void Start()
    {
        StartCoroutine(Patrol());
    }

    IEnumerator Patrol()
    {
        yield return new WaitForFixedUpdate();

        bool toB = !startAtB;
        yield return Pause(startDelay, toB ? pointB : pointA);

        while (true)
        {
            yield return WalkTo(toB ? pointB : pointA);
            toB = !toB;
            yield return Pause(waitTime, toB ? pointB : pointA);
        }
    }

    IEnumerator WalkTo(Vector3 target)
    {
        Vector3 position = body.position;
        while ((target - position).sqrMagnitude > 0.0001f)
        {
            position = Vector3.MoveTowards(position, target, speed * Time.fixedDeltaTime);
            body.MovePosition(position);
            TurnTowards(target);
            yield return new WaitForFixedUpdate();
        }
    }

    IEnumerator Pause(float duration, Vector3 lookAt)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            TurnTowards(lookAt);
            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }
    }

    void TurnTowards(Vector3 target)
    {
        Vector3 direction = target - body.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        Quaternion wanted = Quaternion.LookRotation(direction);
        body.MoveRotation(Quaternion.RotateTowards(body.rotation, wanted, turnSpeed * Time.fixedDeltaTime));
    }

    void OnCollisionEnter(Collision collision)
    {
        if (gameManager == null) return;

        if (collision.collider.GetComponentInParent<PlayerController>() != null)
        {
            gameManager.Lose("You were caught by a guard!");
        }
        else if (collision.collider.GetComponentInParent<KeyItem>() != null)
        {
            gameManager.Lose("A guard hit the key!");
        }
    }
}
