using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Source (sound effects)")]
    public AudioSource audioSource;

    [Header("Sound Effects")]
    public AudioClip eggCollect;
    public AudioClip obstacleHit;
    public AudioClip foxBark;
    public AudioClip chickenCluck;
    public AudioClip chickenJump;
    public AudioClip chickenHurt;

    [Header("Volume")]
    [Range(0f, 1f)] public float cluckVolume = 0.3f;
    [Range(0f, 1f)] public float effectsVolume = 1f;

    AudioSource cluckSource;   // separate source for the looping cluck

    void Awake()
    {
        Instance = this;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.loop = false;
        audioSource.clip = null;
        audioSource.volume = 1f;

        cluckSource = gameObject.AddComponent<AudioSource>();
        cluckSource.playOnAwake = false;
        cluckSource.spatialBlend = 0f;
        cluckSource.loop = true;
    }

    // Start chicken clucking
    public void StartChickenCluck()
    {
        if (cluckSource == null || chickenCluck == null)
        {
            Debug.LogError("Chicken Cluck clip is missing!");
            return;
        }

        cluckSource.clip = chickenCluck;
        cluckSource.volume = cluckVolume;
        cluckSource.Play();
    }

    // Stop chicken clucking
    public void StopChickenCluck()
    {
        if (cluckSource != null)
            cluckSource.Stop();
    }

    // Play one-time sound effects
    public void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, effectsVolume);
    }

    public void PlayEggSound()
    {
        Debug.Log("EGG SOUND called, clip = " + eggCollect);
        PlaySound(eggCollect);
    }

    public void PlayObstacleSound()
    {
        PlaySound(obstacleHit);
    }

    public void PlayFoxBark()
    {
        PlaySound(foxBark);
    }

    public void PlayChickenJump()
    {
        PlaySound(chickenJump);
    }

    public void PlayChickenHurt()
    {
        PlaySound(chickenHurt);
    }
}