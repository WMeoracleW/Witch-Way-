#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WitchWay.EditorTools
{
   
    public static class WitchLevelSelectBuilder
    {
        [MenuItem("Witch Way/Create LevelSelect Scene")]
        public static void CreateLevelSelectScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

      
            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camObj.tag = "MainCamera";
            Camera cam = camObj.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.backgroundColor = new Color(0.08f, 0.05f, 0.16f, 1f);
            camObj.transform.position = new Vector3(0f, 0f, -10f);

          
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

         
            TMP_FontAsset cinzelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/CinzelDecorative-Bold SDF.asset");
            TMP_FontAsset sansFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

     
            GameObject canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(LevelSelectUI));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

           
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(canvasObj.transform, false);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bgObj.GetComponent<Image>().color = new Color(0.09f, 0.05f, 0.17f, 1f);

          
            GameObject backObj = new GameObject("MainMenuButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            backObj.transform.SetParent(canvasObj.transform, false);
            RectTransform backRt = backObj.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 1f);
            backRt.anchorMax = new Vector2(0f, 1f);
            backRt.pivot = new Vector2(0f, 1f);
            backRt.anchoredPosition = new Vector2(72f, -52f);
            backRt.sizeDelta = new Vector2(248f, 68f);
            backObj.GetComponent<Image>().color = new Color(0.18f, 0.12f, 0.31f, 1f);
            Outline backOut = backObj.GetComponent<Outline>();
            backOut.effectColor = new Color(0.77f, 0.61f, 0.29f, 1f);
            backOut.effectDistance = new Vector2(2f, -2f);

            GameObject backTxtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            backTxtObj.transform.SetParent(backObj.transform, false);
            RectTransform backTxtRt = backTxtObj.GetComponent<RectTransform>();
            backTxtRt.anchorMin = Vector2.zero;
            backTxtRt.anchorMax = Vector2.one;
            backTxtRt.offsetMin = Vector2.zero;
            backTxtRt.offsetMax = Vector2.zero;
            TextMeshProUGUI backTxt = backTxtObj.GetComponent<TextMeshProUGUI>();
            backTxt.text = "<  MAIN MENU";
            backTxt.alignment = TextAlignmentOptions.Center;
            backTxt.fontSize = 22f;
            backTxt.fontStyle = FontStyles.Bold;
            backTxt.color = new Color(1f, 0.95f, 0.78f, 1f);
            if (sansFont != null) backTxt.font = sansFont;

          
            GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(canvasObj.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -48f);
            titleRt.sizeDelta = new Vector2(700f, 80f);
            TextMeshProUGUI titleTxt = titleObj.GetComponent<TextMeshProUGUI>();
            titleTxt.text = "SELECT LEVEL";
            titleTxt.alignment = TextAlignmentOptions.Center;
            titleTxt.fontSize = 54f;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = new Color(0.99f, 0.83f, 0.30f, 1f);
            if (cinzelFont != null) titleTxt.font = cinzelFont;

     
            GameObject scrollObj = new GameObject("LevelScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(Outline));
            scrollObj.transform.SetParent(canvasObj.transform, false);
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(72f, 60f);
            scrollRt.offsetMax = new Vector2(-72f, -156f);
            scrollObj.GetComponent<Image>().color = new Color(0.13f, 0.09f, 0.24f, 0.96f);
            Outline scrollOut = scrollObj.GetComponent<Outline>();
            scrollOut.effectColor = new Color(0.72f, 0.57f, 0.29f, 1f);
            scrollOut.effectDistance = new Vector2(2.5f, -2.5f);


            GameObject vpObj = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            vpObj.transform.SetParent(scrollObj.transform, false);
            RectTransform vpRt = vpObj.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(36f, 28f);
            vpRt.offsetMax = new Vector2(-56f, -28f);


            GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentObj.transform.SetParent(vpObj.transform, false);
            RectTransform contentRt = contentObj.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            GridLayoutGroup grid = contentObj.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(304f, 168f);
            grid.spacing = new Vector2(28f, 24f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.padding = new RectOffset(8, 8, 8, 24);

            ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;


            GameObject sbObj = new GameObject("Scrollbar Vertical", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            sbObj.transform.SetParent(scrollObj.transform, false);
            RectTransform sbRt = sbObj.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.anchoredPosition = new Vector2(-18f, 0f);
            sbRt.sizeDelta = new Vector2(18f, -64f);
            sbObj.GetComponent<Image>().color = new Color(0.05f, 0.03f, 0.11f, 1f);

            GameObject slideArea = new GameObject("Sliding Area", typeof(RectTransform));
            slideArea.transform.SetParent(sbObj.transform, false);
            RectTransform saRt = slideArea.GetComponent<RectTransform>();
            saRt.anchorMin = Vector2.zero;
            saRt.anchorMax = Vector2.one;
            saRt.offsetMin = new Vector2(3f, 3f);
            saRt.offsetMax = new Vector2(-3f, -3f);

            GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleObj.transform.SetParent(slideArea.transform, false);
            RectTransform hRt = handleObj.GetComponent<RectTransform>();
            hRt.anchorMin = Vector2.zero;
            hRt.anchorMax = Vector2.one;
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;
            Image handleImg = handleObj.GetComponent<Image>();
            handleImg.color = new Color(0.95f, 0.62f, 0.05f, 1f);

            Scrollbar sb = sbObj.GetComponent<Scrollbar>();
            sb.handleRect = hRt;
            sb.targetGraphic = handleImg;
            sb.direction = Scrollbar.Direction.BottomToTop;


            ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
            sr.content = contentRt;
            sr.viewport = vpRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 35f;
            sr.verticalScrollbar = sb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

   
            LevelSelectUI ui = canvasObj.GetComponent<LevelSelectUI>();
            ui.gridContent = contentObj.transform;
            ui.mainMenuButton = backObj.GetComponent<Button>();
            ui.titleFont = cinzelFont;
            ui.bodyFont = sansFont;
            ui.totalLevels = 50;


            string savePath = "Assets/Scenes/LevelSelect.unity";
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, savePath);

            
            InsertIntoBuildSettings(savePath);
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Đã tạo Scene LevelSelect!",
                "Đã dựng xong Assets/Scenes/LevelSelect.unity với ScrollView 50 level và thêm vào Build Settings.",
                "OK");
        }

        [MenuItem("Witch Way/Reset Level Progress (Test)")]
        public static void ResetProgressMenu()
        {
            LevelProgressManager.ResetProgress();
            EditorUtility.DisplayDialog("Đã Reset", "Tiến trình đã đặt lại về chỉ mở Level 1.", "OK");
        }

        private static void InsertIntoBuildSettings(string levelSelectPath)
        {
            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path != levelSelectPath) list.Add(s);
            }
            int insertIdx = (list.Count > 0 && list[0].path.Contains("MainMenu")) ? 1 : 0;
            list.Insert(insertIdx, new EditorBuildSettingsScene(levelSelectPath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif