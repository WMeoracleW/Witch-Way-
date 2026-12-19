using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelSelectUI : MonoBehaviour
{
    [Header("UI References")]
    public Transform gridContent;
    public Button mainMenuButton;
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;

    [Header("Figma Card Sprites (Kéo 3 file PNG từ Figma vào đây)")]
    public Sprite doneCardSprite;
    public Sprite activeCardSprite;
    public Sprite lockedCardSprite;
    [Tooltip("Bật nếu ảnh Card_Done/Active/Locked xuất từ Figma ĐÃ có sẵn chữ trạng thái hoặc icon ổ khóa.")]
    public bool spritesAlreadyHaveStatusLabel = true;

    [Header("Config")]
    public int totalLevels = 50;

   
    private static readonly Color DoneBg = new Color(0.05f, 0.31f, 0.25f, 0.96f);
    private static readonly Color DoneBorder = new Color(0.20f, 0.83f, 0.60f, 1f);
    private static readonly Color DoneLabel = new Color(0.43f, 0.91f, 0.72f, 1f);

    private static readonly Color ActiveBg = new Color(0.76f, 0.40f, 0.04f, 0.98f);
    private static readonly Color ActiveBorder = new Color(0.99f, 0.90f, 0.54f, 1f);
    private static readonly Color ActiveLabel = new Color(1.00f, 0.95f, 0.78f, 1f);

    private static readonly Color LockedBg = new Color(0.08f, 0.05f, 0.14f, 0.92f);
    private static readonly Color LockedBorder = new Color(0.22f, 0.27f, 0.36f, 0.9f);
    private static readonly Color LockedText = new Color(0.42f, 0.48f, 0.58f, 1f);

    private void Start()
    {
        Time.timeScale = 1f;

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(GoToMainMenu);
        }

        BuildLevelButtons();
    }

    public void BuildLevelButtons()
    {
        if (gridContent == null) return;

        for (int i = gridContent.childCount - 1; i >= 0; i--)
        {
            Destroy(gridContent.GetChild(i).gameObject);
        }

        int highest = LevelProgressManager.HighestUnlockedLevel;

        for (int lvl = 1; lvl <= totalLevels; lvl++)
        {
            bool isDone = lvl < highest;
            bool isCurrent = lvl == highest;
            bool isLocked = lvl > highest;

            CreateLevelCard(lvl, isDone, isCurrent, isLocked);
        }
    }

    private void CreateLevelCard(int levelNumber, bool isDone, bool isCurrent, bool isLocked)
    {
        GameObject cardObj = new GameObject($"LevelBtn_{levelNumber}", typeof(RectTransform), typeof(Image), typeof(Button));
        cardObj.transform.SetParent(gridContent, false);

        Image bg = cardObj.GetComponent<Image>();
        Button btn = cardObj.GetComponent<Button>();

        Sprite chosenSprite = isDone ? doneCardSprite : (isCurrent ? activeCardSprite : lockedCardSprite);
        bool hasCustomSprite = chosenSprite != null;

        if (hasCustomSprite)
        {
            bg.sprite = chosenSprite;
            bg.color = Color.white;
            bg.preserveAspect = false;
        }
        else
        {
            bg.color = isDone ? DoneBg : (isCurrent ? ActiveBg : LockedBg);
            Outline outline = cardObj.AddComponent<Outline>();
            outline.effectColor = isDone ? DoneBorder : (isCurrent ? ActiveBorder : LockedBorder);
            outline.effectDistance = isCurrent ? new Vector2(3f, -3f) : new Vector2(2f, -2f);
        }


        if (!hasCustomSprite || !spritesAlreadyHaveStatusLabel)
        {
            GameObject statusObj = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusObj.transform.SetParent(cardObj.transform, false);
            RectTransform stRt = statusObj.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0f, 0.65f);
            stRt.anchorMax = new Vector2(1f, 0.95f);
            stRt.offsetMin = Vector2.zero;
            stRt.offsetMax = Vector2.zero;

            TextMeshProUGUI stTxt = statusObj.GetComponent<TextMeshProUGUI>();
            stTxt.alignment = TextAlignmentOptions.Center;
            stTxt.fontSize = 18f;
            stTxt.fontStyle = FontStyles.Bold;
            if (bodyFont != null) stTxt.font = bodyFont;

            if (isDone)
            {
                stTxt.text = "COMPLETED";
                stTxt.color = DoneLabel;
            }
            else if (isCurrent)
            {
                stTxt.text = "PLAY";
                stTxt.color = ActiveLabel;
            }
            else
            {
                stTxt.text = "LOCKED";
                stTxt.color = LockedText;
            }
        }

   
        GameObject numObj = new GameObject("NumberText", typeof(RectTransform), typeof(TextMeshProUGUI));
        numObj.transform.SetParent(cardObj.transform, false);
        RectTransform numRt = numObj.GetComponent<RectTransform>();
        numRt.anchorMin = new Vector2(0f, 0.12f);
        numRt.anchorMax = new Vector2(1f, 0.72f);
        numRt.offsetMin = Vector2.zero;
        numRt.offsetMax = Vector2.zero;

        TextMeshProUGUI numTxt = numObj.GetComponent<TextMeshProUGUI>();
        numTxt.text = levelNumber.ToString();
        numTxt.alignment = TextAlignmentOptions.Center;
        numTxt.fontSize = 54f;
        numTxt.fontStyle = FontStyles.Bold;
        numTxt.color = isLocked ? LockedText : Color.white;
        if (titleFont != null) numTxt.font = titleFont;

        btn.interactable = !isLocked;
        if (!isLocked)
        {
            int capturedLevel = levelNumber;
            btn.onClick.AddListener(() => WitchLoadingScreen.Load($"Level_{capturedLevel}"));
        }
    }

    public void GoToMainMenu()
    {
        WitchLoadingScreen.Load("MainMenu");
    }
}