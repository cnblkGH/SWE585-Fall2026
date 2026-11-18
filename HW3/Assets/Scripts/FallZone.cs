using UnityEngine;

public class FallZone : MonoBehaviour
{
    public GameManager gameManager;

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerController>() != null)
        {
            gameManager.Lose("You fell into the trap!");
        }
        else if (other.GetComponentInParent<KeyItem>() != null)
        {
            gameManager.Lose("The key fell into the trap!");
        }
    }
}
