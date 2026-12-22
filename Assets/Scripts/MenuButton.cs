
using UnityEngine;
using System.Collections;

public class MenuButtonSound : MonoBehaviour
{
    public AudioSource clickSound;
    public GameObject settingsPanel;

    public void OpenSettings()
    {
        StartCoroutine(PlaySoundThenOpen());
    }

    IEnumerator PlaySoundThenOpen()
    {
        clickSound.Play();

        yield return new WaitForSeconds(clickSound.clip.length);

        settingsPanel.SetActive(true);
    }
}
