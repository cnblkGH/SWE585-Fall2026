using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public GameObject startPanel;
    public GameObject winPanel;
    public GameObject losePanel;
    public Text loseMessage;
    public PlayerController player;

    static bool skipStartScreen;

    bool finished;

    void Awake()
    {
        bool skip = skipStartScreen;
        skipStartScreen = false;

        bool showStart = startPanel != null && !skip;
        if (startPanel != null) startPanel.SetActive(showStart);
        if (showStart && player != null) player.canMove = false;
        Time.timeScale = showStart ? 0f : 1f;
    }

    public void StartGame()
    {
        if (startPanel != null) startPanel.SetActive(false);
        if (player != null) player.canMove = true;
        Time.timeScale = 1f;
    }

    public void Win()
    {
        if (!BeginEnd()) return;
        if (winPanel != null) winPanel.SetActive(true);
    }

    public void Lose(string message)
    {
        if (!BeginEnd()) return;
        if (loseMessage != null) loseMessage.text = message;
        if (losePanel != null) losePanel.SetActive(true);
    }

    public void Replay()
    {
        skipStartScreen = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    bool BeginEnd()
    {
        if (finished) return false;
        finished = true;

        if (player != null) player.canMove = false;
        Time.timeScale = 0f;
        return true;
    }
}
