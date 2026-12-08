using UnityEngine;
using UnityEngine.SceneManagement; 
public class GameManager : MonoBehaviour
{
    private BoxController[] allBoxes; 

    [Header("SFX")] 
    public AudioSource sfxSource;
    public AudioClip moveSound;
    public AudioClip pushSound;
    public AudioClip goalSound;
    public AudioClip winSound;
    public AudioClip filledHoleSound;

    [Header("UI")]

    public GameObject pausePanel;

    public GameObject winPanel;

    public GameObject nextLevelButton;

private bool hasWon;

    void Start()
    {
        if (!WitchLoadingScreen.IsLoading)
            Time.timeScale = 1f;
        
        allBoxes = FindObjectsByType<BoxController>(FindObjectsSortMode.None);

        if(pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if(winPanel != null)
        {
            winPanel.SetActive(false);
        }

        bool hasNextLevel = SceneManager.GetActiveScene().buildIndex + 1 < SceneManager.sceneCountInBuildSettings;

        if (nextLevelButton != null)
        {
            nextLevelButton.SetActive(hasNextLevel);
        }
    }

    void Update()
    {
        
        if (!WitchLoadingScreen.IsLoading && Input.GetKeyDown(KeyCode.R) && (GameBoosters.Current == null || !GameBoosters.Current.ShopOpen))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

        public void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void CheckWinCondition()
{
    if (hasWon || allBoxes == null || allBoxes.Length == 0)
        return;

    foreach (BoxController box in allBoxes)
    {
        if (box == null)
            continue;

        if (box.isHoleFiller)
        {
            if (!box.HasFilledHole)
                return;
        }
        else
        {
            if (box.mustReachGoal && !box.IsOnGoal)
                return;
        }
    }

    hasWon = true;
    LevelProgressManager.CompleteLevelBySceneName(SceneManager.GetActiveScene().name);
    int runesEarned = BoosterInventory.RewardFirstClear(SceneManager.GetActiveScene().name);
    if (GameBoosters.Current != null)
        GameBoosters.Current.ShowReward(runesEarned);

    Debug.Log("Level Completed!");
    PlaySFX(winSound);

    if (winPanel != null)
        winPanel.SetActive(true);

    Time.timeScale = 0f;
}

    public void PauseGame()
{
    if (hasWon || pausePanel == null)
        return;

    pausePanel.SetActive(true);
    Time.timeScale = 0f;
}

public void ResumeGame()
{
    if (pausePanel != null)
        pausePanel.SetActive(false);

    Time.timeScale = 1f;
}

    public void ReplayLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadNextLevel()
    {
        int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;

        if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            WitchLoadingScreen.Load(nextSceneIndex);
        }
    }

    public void GoToMainMenu()
    {
        WitchLoadingScreen.Load("MainMenu");
    }
}
