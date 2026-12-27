
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState
{
    Menu,
    Playing,
    GameOver
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    static bool skipMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        skipMenu = false;
    }

    [Header("UI References")]
    public PlayerMovement player;
    public GameObject startPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject hud;

    [Header("Score UI")]
    public TMP_Text hudScoreText;
    public TMP_Text scoreValueText;
    public TMP_Text bestScoreValueText;

    public GameState State { get; private set; } = GameState.Menu;

    public float Distance { get; private set; }
    public int BestScore { get; private set; }

    public int TotalScore
    {
        get
        {
            int rewards = RewardManager.Instance != null
                ? RewardManager.Instance.Score
                : 0;

            return Mathf.FloorToInt(Distance / 10f) + rewards;
        }
    }

    float startZ;

    // ------------------------------------------------
    // AWAKE
    // ------------------------------------------------

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        Time.timeScale = 1f;

        BestScore = PlayerPrefs.GetInt("BestScore", 0);
    }

    // ------------------------------------------------
    // START
    // ------------------------------------------------

    void Start()
    {
        if (player != null)
            startZ = player.transform.position.z;

        if (skipMenu)
            StartGame();
        else
            ShowMenu();

        skipMenu = false;
    }

    // ------------------------------------------------
    // UPDATE
    // ------------------------------------------------

    void Update()
    {
        // TEST: shows in the Console that Esc or P reached this script
        if (Keyboard.current != null &&
            (Keyboard.current.escapeKey.wasPressedThisFrame ||
             Keyboard.current.pKey.wasPressedThisFrame))
        {
            Debug.Log("KEY | state=" + State +
                      " | startPanel=" + (startPanel != null && startPanel.activeInHierarchy) +
                      " | pausePanel=" + (pausePanel != null && pausePanel.activeInHierarchy));
        }

        // ESC or P to pause and resume
        if (Keyboard.current != null &&
            (Keyboard.current.escapeKey.wasPressedThisFrame ||
             Keyboard.current.pKey.wasPressedThisFrame))
        {
            if (pausePanel == null)
            {
                Debug.LogError("Pause Panel slot is empty!");
            }
            else if (pausePanel.activeSelf)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        if (State != GameState.Playing || player == null)
            return;

        // Calculate distance

        Distance = Mathf.Max(
            Distance,
            player.transform.position.z - startZ
        );

        // Update icon HUD

        if (RewardManager.Instance != null)
        {
            RewardManager.Instance.RefreshHUD(TotalScore);
        }

        // Keep old score reference working if assigned

        if (hudScoreText != null)
            hudScoreText.text = TotalScore.ToString();
    }

    // ------------------------------------------------
    // HUD
    // ------------------------------------------------

    void SetHud(bool visible)
    {
        if (hud != null)
            hud.SetActive(visible);
    }

    // ------------------------------------------------
    // MENU
    // ------------------------------------------------

    void ShowMenu()
    {
        State = GameState.Menu;

        if (startPanel != null)
            startPanel.SetActive(true);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        SetHud(false);

        Time.timeScale = 0f;
    }

    // ------------------------------------------------
    // START GAME
    // ------------------------------------------------

    public void StartGame()
    {
        State = GameState.Playing;

        if (startPanel != null)
            startPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        SetHud(true);

        Time.timeScale = 1f;

        // Start reward spawning

        if (RewardManager.Instance != null)
        {
            RewardManager.Instance.BeginGame();

            RewardManager.Instance.RefreshHUD(TotalScore);
        }

        // Start chicken clucking

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StartChickenCluck();
        }

        if (hudScoreText != null)
            hudScoreText.text = TotalScore.ToString();
    }

    // ------------------------------------------------
    // PAUSE GAME
    // ------------------------------------------------

    public void PauseGame()
    {
        if (State != GameState.Playing)
            return;

        if (pausePanel == null)
            return;

        pausePanel.SetActive(true);
        pausePanel.transform.SetAsLastSibling();

        SetHud(false);

        if (AudioManager.Instance != null)
            AudioManager.Instance.StopChickenCluck();

        Time.timeScale = 0f;
    }

    // ------------------------------------------------
    // RESUME GAME
    // ------------------------------------------------

    public void ResumeGame()
    {
        if (State != GameState.Playing)
            return;

        if (pausePanel == null)
            return;

        pausePanel.SetActive(false);

        SetHud(true);

        Time.timeScale = 1f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.StartChickenCluck();

        if (RewardManager.Instance != null)
            RewardManager.Instance.RefreshHUD(TotalScore);
    }

    // ------------------------------------------------
    // GAME OVER
    // ------------------------------------------------

    public void GameOver()
    {
        if (State == GameState.GameOver)
            return;

        State = GameState.GameOver;

        if (startPanel != null)
            startPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        SetHud(false);

        // Calculate final score

        int final = TotalScore;

        // Save best score

        if (final > BestScore)
        {
            BestScore = final;

            PlayerPrefs.SetInt("BestScore", BestScore);
            PlayerPrefs.Save();
        }

        // Update Game Over score

        if (scoreValueText != null)
            scoreValueText.text = final.ToString();

        if (bestScoreValueText != null)
            bestScoreValueText.text = BestScore.ToString();

        // Show Game Over Panel

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        if (AudioManager.Instance != null)
            AudioManager.Instance.StopChickenCluck();

        Time.timeScale = 0f;
    }

    // ------------------------------------------------
    // RESTART
    // ------------------------------------------------

    public void Restart()
    {
        skipMenu = false;

        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    // ------------------------------------------------
    // MAIN MENU
    // ------------------------------------------------

    public void GoToMenu()
    {
        skipMenu = false;

        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    // ------------------------------------------------
    // QUIT
    // ------------------------------------------------

    public void QuitGame()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
}
