using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class WitchLoadingScreen : MonoBehaviour
{
    [SerializeField, Min(0f)] private float minimumSeconds = 2.25f;
    [SerializeField] private RectTransform cauldron;
    [SerializeField] private Image[] bubbles, steam, loadingDots;

    private const string PrefabPath = "WitchLoadingScreen";
    private const double ActivationLeadSeconds = .30;
    private static WitchLoadingScreen active;
    private double shownAt;
    private Vector2 cauldronStart;
    private Vector2[] bubbleStart, steamStart;

    internal static bool IsLoading => active != null;

    internal static void Load(string sceneName) => Load(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + sceneName + ".unity"));

    internal static void Load(int buildIndex)
    {
        if (IsLoading)
            return;
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError($"Cannot load scene at build index {buildIndex}.");
            return;
        }

        var prefab = Resources.Load<WitchLoadingScreen>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("WitchLoadingScreen prefab is missing from Resources.");
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(buildIndex);
            return;
        }

        active = Instantiate(prefab);
        DontDestroyOnLoad(active.gameObject);
        active.StartCoroutine(active.Transition(buildIndex));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ShowOnAppStart()
    {
        if (IsLoading || SceneManager.GetActiveScene().name != "MainMenu")
            return;

        var prefab = Resources.Load<WitchLoadingScreen>(PrefabPath);
        if (prefab == null)
            return;

        active = Instantiate(prefab);
        DontDestroyOnLoad(active.gameObject);
        active.StartCoroutine(active.StartupHold());
    }

    private IEnumerator StartupHold()
    {
        Time.timeScale = 0f;
        shownAt = Time.realtimeSinceStartupAsDouble;
        while (Time.realtimeSinceStartupAsDouble - shownAt < minimumSeconds)
            yield return null;

        Time.timeScale = 1f;
        Destroy(gameObject);
    }

    private void Awake()
    {
        cauldronStart = cauldron.anchoredPosition;
        bubbleStart = ReadPositions(bubbles);
        steamStart = ReadPositions(steam);
    }

    private static Vector2[] ReadPositions(Image[] images)
    {
        var positions = new Vector2[images.Length];
        for (int i = 0; i < images.Length; i++)
            positions[i] = images[i].rectTransform.anchoredPosition;
        return positions;
    }

    private IEnumerator Transition(int buildIndex)
    {
        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        shownAt = Time.realtimeSinceStartupAsDouble;
        yield return null;

        AsyncOperation operation;
        try
        {
            operation = SceneManager.LoadSceneAsync(buildIndex);
            if (operation == null)
                throw new InvalidOperationException($"Unity could not start loading scene {buildIndex}.");
            operation.allowSceneActivation = false;
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Time.timeScale = previousTimeScale;
            Destroy(gameObject);
            yield break;
        }

    
        double activateAt = shownAt + Math.Max(0, minimumSeconds - ActivationLeadSeconds);
        while (operation.progress < .9f || Time.realtimeSinceStartupAsDouble < activateAt)
            yield return null;

        operation.allowSceneActivation = true;
        yield return operation;
        yield return null;
        while (Time.realtimeSinceStartupAsDouble - shownAt < minimumSeconds)
            yield return null;
        Time.timeScale = 1f;
        Destroy(gameObject);
    }

    private void Update()
    {
        float elapsed = (float)(Time.realtimeSinceStartupAsDouble - shownAt);
        cauldron.anchoredPosition = cauldronStart + Vector2.up * (2.5f * Mathf.Sin(elapsed * 6f));
        for (int i = 0; i < steam.Length; i++)
        {
            float sway = Mathf.Sin(elapsed * 3.1f + i * 1.7f);
            steam[i].rectTransform.anchoredPosition = steamStart[i] + new Vector2(sway * 15f, sway * 8f);
            steam[i].rectTransform.localRotation = Quaternion.Euler(0, 0, sway * 5f);
        }
        for (int i = 0; i < bubbles.Length; i++)
        {
            float progress = Mathf.Repeat(elapsed / (1.25f + i * .13f) + i * .227f, 1f);
            var bubble = bubbles[i];
            bubble.rectTransform.anchoredPosition = bubbleStart[i] +
                new Vector2(10f * Mathf.Sin(progress * Mathf.PI + i), progress * (112f + i * 9f));
            bubble.rectTransform.localScale = Vector3.one * Mathf.Lerp(.7f, 1.16f, progress);
            Color tint = bubble.color;
            tint.a = Mathf.SmoothStep(0f, 1f, progress * 10f) * (1f - Mathf.SmoothStep(.0f, 1f, (progress - .57f) / .43f));
            bubble.color = tint;
        }
        int lit = Mathf.FloorToInt(elapsed * 4f) % loadingDots.Length;
        for (int i = 0; i < loadingDots.Length; i++)
        {
            Color tint = loadingDots[i].color;
            tint.a = i == lit ? 1f : .34f;
            loadingDots[i].color = tint;
        }
    }

    private void OnDestroy()
    {
        if (active == this)
            active = null;
    }
}
