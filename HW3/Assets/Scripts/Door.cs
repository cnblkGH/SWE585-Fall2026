using UnityEngine;

public class Door : MonoBehaviour
{
    public GameManager gameManager;

    void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponentInParent<KeyItem>() != null)
        {
            gameManager.Win();
        }
    }
}
