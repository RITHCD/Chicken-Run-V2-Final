using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Menu, Playing, GameOver }

// One GameManager in Main Scene. Controls: start, speed growth, score, best score, game over.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Restart = start running right away. Menu = show the Start Panel first.
    static bool skipMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { skipMenu = false; }

    [Header("Drag from the Hierarchy")]
    public PlayerMovement player;
    public GameObject startPanel;
    public GameObject gameOverPanel;
    public TMP_Text scoreValueText;       // "Score Value" inside GameOver Panel
    public TMP_Text bestScoreValueText;   // "Best Score Value" inside GameOver Panel

    [Header("Speed")]
    public float startSpeed = 12f;
    public float maxSpeed = 32f;
    public float timeToMaxSpeed = 180f;   // seconds until max speed

    public GameState State { get; private set; } = GameState.Menu;
    public float Distance { get; private set; }
    public int BestScore { get; private set; }

    // Score = distance / 10 + eggs x 10 + bonus  (eggs and bonus are inside RewardManager.Score)
    public int TotalScore
    {
        get
        {
            int rewards = RewardManager.Instance != null ? RewardManager.Instance.Score : 0;
            return Mathf.FloorToInt(Distance / 10f) + rewards;
        }
    }

    float startZ, playTime;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        BestScore = PlayerPrefs.GetInt("BestScore", 0);
    }

    void Start()
    {
        if (player != null) startZ = player.transform.position.z;

        if (skipMenu) StartGame();
        else ShowMenu();
        skipMenu = false;
    }

    void Update()
    {
        if (State != GameState.Playing || player == null) return;

        playTime += Time.deltaTime;   // stops while paused (timeScale 0)
        player.playerSpeed = Mathf.Lerp(startSpeed, maxSpeed, Mathf.Clamp01(playTime / timeToMaxSpeed));
        Distance = Mathf.Max(Distance, player.transform.position.z - startZ);
    }

    // ---------------- states ----------------
    void ShowMenu()
    {
        State = GameState.Menu;
        if (startPanel != null) startPanel.SetActive(true);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        Time.timeScale = 0f;
    }

    public void StartGame()   // Play button
    {
        State = GameState.Playing;
        if (startPanel != null) startPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void GameOver()    // called by FoxChase (and later: missed turn)
    {
        if (State == GameState.GameOver) return;
        State = GameState.GameOver;

        int final = TotalScore;
        if (final > BestScore)
        {
            BestScore = final;
            PlayerPrefs.SetInt("BestScore", BestScore);
            PlayerPrefs.Save();
        }

        if (scoreValueText != null) scoreValueText.text = final.ToString();
        if (bestScoreValueText != null) bestScoreValueText.text = BestScore.ToString();
        if (gameOverPanel != null) gameOverPanel.SetActive(true);

        Time.timeScale = 0f;
    }

    // ---------------- buttons ----------------
    public void Restart()     // Try again / Restart buttons
    {
        skipMenu = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()    // for a Menu button later
    {
        skipMenu = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()    // Exit button
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}