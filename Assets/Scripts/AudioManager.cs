using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Source (sound effects)")]
    public AudioSource audioSource;

    [Header("Setting Sliders")]
    public Slider musicSlider;
    public Slider soundSlider;

    [Header("Music")]
    public AudioClip backgroundMusic;

    [Header("Sound Effects")]
    public AudioClip eggCollect;
    public AudioClip mysteryBoxCollect;
    public AudioClip obstacleHit;
    public AudioClip foxBark;
    public AudioClip chickenCluck;
    public AudioClip chickenJump;
    public AudioClip chickenHurt;
    public AudioClip buttonClick;
    public AudioClip chickenMove;

    [Header("Volume")]
    [Range(0f, 1f)] public float cluckVolume = 0.3f;
    [Range(0f, 1f)] public float effectsVolume = 1f;

    AudioSource cluckSource;
    AudioSource musicSource;
    float musicLevel;
    float soundLevel;

    void Awake()
    {
        Instance = this;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.loop = false;
        audioSource.clip = null;

        cluckSource = gameObject.AddComponent<AudioSource>();
        cluckSource.playOnAwake = false;
        cluckSource.spatialBlend = 0f;
        cluckSource.loop = true;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.loop = true;
        musicSource.clip = backgroundMusic;

        musicLevel = PlayerPrefs.GetFloat("MusicVolume", 0.7f);
        soundLevel = PlayerPrefs.GetFloat("SoundVolume", 0.7f);
        musicSource.volume = musicLevel;
        audioSource.volume = soundLevel;
        cluckSource.volume = cluckVolume * soundLevel;
    }

    void Start()
    {
        if (musicSlider != null)
        {
            musicSlider.value = musicLevel;
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
        }

        if (soundSlider != null)
        {
            soundSlider.value = soundLevel;
            soundSlider.onValueChanged.AddListener(SetSoundVolume);
        }

        PlayMusic();
    }

    // music plays on the menu and stops during the game (when HUD is showing)
        // music plays only on the menu screens
    void Update()
    {
        bool inMenu = GameObject.Find("Start Panel") != null
                   || GameObject.Find("Setting Panel") != null
                   || GameObject.Find("Instruction Panel") != null;

        if (inMenu)
            PlayMusic();
        else
            StopMusic();

        // silence the chicken cluck while paused
        if (Time.timeScale == 0f)
            cluckSource.Pause();
        else
            cluckSource.UnPause();
    }

    public void SetMusicVolume(float value)
    {
        musicLevel = value;
        musicSource.volume = value;
        PlayerPrefs.SetFloat("MusicVolume", value);
    }

    public void SetSoundVolume(float value)
    {
        soundLevel = value;
        audioSource.volume = value;
        cluckSource.volume = cluckVolume * value;
        PlayerPrefs.SetFloat("SoundVolume", value);
    }

    public void PlayMusic()
    {
        if (backgroundMusic != null && !musicSource.isPlaying)
            musicSource.Play();
    }

    public void StopMusic() => musicSource.Stop();

    public void StartChickenCluck()
    {
        if (cluckSource == null || chickenCluck == null)
        {
            Debug.LogError("Chicken Cluck clip is missing!");
            return;
        }

        cluckSource.clip = chickenCluck;
        cluckSource.volume = cluckVolume * soundLevel;
        cluckSource.Play();
    }

    public void StopChickenCluck()
    {
        if (cluckSource != null)
            cluckSource.Stop();
    }

    public void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, effectsVolume);
    }

    public void PlayEggSound() => PlaySound(eggCollect);
    public void PlayMysteryBoxSound() => PlaySound(mysteryBoxCollect != null ? mysteryBoxCollect : eggCollect);
    public void PlayObstacleSound() => PlaySound(obstacleHit);
    public void PlayFoxBark() => PlaySound(foxBark);
    public void PlayChickenJump() => PlaySound(chickenJump);
    public void PlayChickenHurt() => PlaySound(chickenHurt);
    public void PlayClick() => PlaySound(buttonClick);
    public void PlayMove() => PlaySound(chickenMove);
}