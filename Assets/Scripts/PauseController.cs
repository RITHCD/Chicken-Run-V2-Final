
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
            // Don't pause inside the menus
            if (startPanel.activeSelf || settingsPanel.activeSelf)
                return;

            if (pausePanel.activeSelf)
            {
                // Resume game
                pausePanel.SetActive(false);
                Time.timeScale = 1f;
            }
            else
            {
                // Pause game
                pausePanel.SetActive(true);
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
