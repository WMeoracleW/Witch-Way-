using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(TMP_Text))]
[ExecuteAlways]
public class LevelTitleDisplay : MonoBehaviour
{
    private void OnEnable()
    {
        TMP_Text label = GetComponent<TMP_Text>();
        string sceneName = SceneManager.GetActiveScene().name;
        label.text = sceneName.Replace("Level_", "Level ");
    }
}