using UnityEngine;
using UnityEngine.InputSystem;

public class PauseController : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject startPanel;
    public GameObject settingsPanel;

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            // Don't pause in the menu or on the Game Over screen
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            // Don't pause inside the menus
            if (startPanel.activeSelf || settingsPanel.activeSelf)
                return;

            if (pausePanel.activeSelf)
            {
                pausePanel.SetActive(false);   // Resume
                Time.timeScale = 1f;
            }
            else
            {
                pausePanel.SetActive(true);    // Pause
                Time.timeScale = 0f;
            }
        }
    }

    public void ResumeGame()
    {
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }
}