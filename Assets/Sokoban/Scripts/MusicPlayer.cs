using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MusicPlayer : MonoBehaviour
{
    [Header("UI Button Click SFX")]
    public AudioClip buttonClickClip;
    public AudioMixerGroup sfxMixerGroup;

    private AudioSource uiSfxSource;
    private readonly HashSet<Button> hookedButtons = new HashSet<Button>();
    private bool isMainInstance;

    private void Awake()
    {
        MusicPlayer[] players = FindObjectsByType<MusicPlayer>(FindObjectsSortMode.None);

        if (players.Length > 1)
        {
            Destroy(gameObject);
            return;
        }

        isMainInstance = true;
        DontDestroyOnLoad(gameObject);

        uiSfxSource = gameObject.AddComponent<AudioSource>();
        uiSfxSource.playOnAwake = false;
        uiSfxSource.loop = false;
        if (sfxMixerGroup != null)
            uiSfxSource.outputAudioMixerGroup = sfxMixerGroup;
    }

    private void OnEnable()
    {
        if (!isMainInstance) return;
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(HookButtonsNextFrame());
    }

    private void OnDisable()
    {
        if (!isMainInstance) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        hookedButtons.Clear();
        StartCoroutine(HookButtonsNextFrame());
    }

    private IEnumerator HookButtonsNextFrame()
    {
        yield return null;
        Button[] allButtons = FindObjectsByType<Button>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (Button btn in allButtons)
        {
            if (btn != null && hookedButtons.Add(btn))
            {
                btn.onClick.AddListener(PlayButtonClick);
            }
        }
    }

    public void PlayButtonClick()
    {
        if (uiSfxSource != null && buttonClickClip != null)
        {
            uiSfxSource.PlayOneShot(buttonClickClip);
        }
    }
}