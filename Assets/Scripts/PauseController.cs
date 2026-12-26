using UnityEngine;

public class PauseController : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject startPanel;
    public GameObject settingsPanel;

    public void ResumeGame()
    {
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }
}