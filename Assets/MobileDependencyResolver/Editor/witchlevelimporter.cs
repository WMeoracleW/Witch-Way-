#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace WitchWay.EditorTools
{
    [Serializable]
    public class WitchLevelPackJson
    {
        public string version;
        public string game;
        public int totalLevels;
        public List<WitchLevelEntryJson> levels = new List<WitchLevelEntryJson>();
    }

    [Serializable]
    public class WitchLevelEntryJson
    {
        public int level;
        public int cluster;
        public string tier;
        public string name;
        public string silhouette;
        public string intent;
        public int width;
        public int height;
        public string[] grid;
    }

    public class WitchLevelImporter : EditorWindow
    {
        private TextAsset jsonFile;
        private SceneAsset templateScene;
        private string outputFolder = "Assets/Scenes";
        private bool updateBuildSettings = true;
        private bool autoFitCamera = true;

        private TileBase floorTile;
        private TileBase wallTile;

        private GameObject playerPrefab;
        private GameObject boxOrangePrefab;
        private GameObject boxPurplePrefab;
        private GameObject boxBluePrefab;
        private GameObject boxGrayPrefab;
        private GameObject goalOrangePrefab;
        private GameObject goalPurplePrefab;
        private GameObject goalBluePrefab;
        private GameObject holePrefab;

        private Vector2 scrollPos;

        [MenuItem("Witch Way/Import Levels from JSON")]
        public static void ShowWindow()
        {
            var win = GetWindow<WitchLevelImporter>("Witch Way Importer");
            win.minSize = new Vector2(420, 560);
        }

        private void OnEnable()
        {
            AutoAssignProjectAssets();
        }

        private void AutoAssignProjectAssets()
        {
            if (templateScene == null)
                templateScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Level_1.unity");

            if (floorTile == null)
                floorTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/PlaceholderArt/Fllor.asset");
            if (wallTile == null)
                wallTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/PlaceholderArt/Wall.asset");

            if (playerPrefab == null)
                playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sokoban/Prefabs/Player.prefab");
            if (boxOrangePrefab == null)
                boxOrangePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sokoban/Prefabs/Box.prefab");
            if (boxPurplePrefab == null)
                boxPurplePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sokoban/Prefabs/Box (purple).prefab");
            if (boxBluePrefab == null)
                boxBluePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sokoban/Prefabs/Box (blue).prefab");
            if (boxGrayPrefab == null)
                boxGrayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sokoban/Prefabs/Box (gray).prefab");

            if (goalOrangePrefab == null)
                goalOrangePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sokoban/Prefabs/Goal.prefab");
            if (goalPurplePrefab == null)
                goalPurplePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sokoban/Prefabs/Goal (purple).prefab");
            if (goalBluePrefab == null)
                goalBluePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sokoban/Prefabs/Goal (blue).prefab");
            if (holePrefab == null)
                holePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sokoban/Prefabs/Hole.prefab");
        }

        private void OnGUI()
        {
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            EditorGUILayout.LabelField("Witch Way? — Auto Level Importer", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Kéo file JSON xuất từ Witch Way Level Studio vào ô bên dưới rồi bấm Generate. " +
                "Tool sẽ nhân bản Template Scene, xóa map cũ, vẽ lại Floor_Titlemap/Wall_Titlemap và đặt đúng Prefab vào từng ô.",
                MessageType.Info);

            EditorGUILayout.Space(6);
            jsonFile = (TextAsset)EditorGUILayout.ObjectField("1. File JSON Level Pack", jsonFile, typeof(TextAsset), false);
            templateScene = (SceneAsset)EditorGUILayout.ObjectField("2. Template Scene", templateScene, typeof(SceneAsset), false);
            outputFolder = EditorGUILayout.TextField("3. Thư mục lưu Scene", outputFolder);
            autoFitCamera = EditorGUILayout.Toggle("Tự căn chỉnh Camera", autoFitCamera);
            updateBuildSettings = EditorGUILayout.Toggle("Tự thêm vào Build Settings", updateBuildSettings);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Tilemap Assets (Tự động nạp)", EditorStyles.boldLabel);
            floorTile = (TileBase)EditorGUILayout.ObjectField("Floor Tile (.)", floorTile, typeof(TileBase), false);
            wallTile = (TileBase)EditorGUILayout.ObjectField("Wall Tile (#)", wallTile, typeof(TileBase), false);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Gameplay Prefabs (Tự động nạp)", EditorStyles.boldLabel);
            playerPrefab = (GameObject)EditorGUILayout.ObjectField("Player (@)", playerPrefab, typeof(GameObject), false);
            boxOrangePrefab = (GameObject)EditorGUILayout.ObjectField("Box Cam (O)", boxOrangePrefab, typeof(GameObject), false);
            boxPurplePrefab = (GameObject)EditorGUILayout.ObjectField("Box Tím (P)", boxPurplePrefab, typeof(GameObject), false);
            boxBluePrefab = (GameObject)EditorGUILayout.ObjectField("Box Xanh (B)", boxBluePrefab, typeof(GameObject), false);
            boxGrayPrefab = (GameObject)EditorGUILayout.ObjectField("Box Xám lấp hố (G)", boxGrayPrefab, typeof(GameObject), false);
            goalOrangePrefab = (GameObject)EditorGUILayout.ObjectField("Goal Vàng (o)", goalOrangePrefab, typeof(GameObject), false);
            goalPurplePrefab = (GameObject)EditorGUILayout.ObjectField("Goal Tím (p)", goalPurplePrefab, typeof(GameObject), false);
            goalBluePrefab = (GameObject)EditorGUILayout.ObjectField("Goal Xanh (b)", goalBluePrefab, typeof(GameObject), false);
            holePrefab = (GameObject)EditorGUILayout.ObjectField("Hole (H)", holePrefab, typeof(GameObject), false);

            EditorGUILayout.Space(12);
            if (GUILayout.Button("Nạp lại tài nguyên mặc định", GUILayout.Height(24)))
            {
                AutoAssignProjectAssets();
            }

            EditorGUILayout.Space(6);
            GUI.backgroundColor = new Color(0.35f, 0.85f, 0.55f);
            if (GUILayout.Button("Generate Scenes từ JSON", GUILayout.Height(36)))
            {
                GenerateAllLevels();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndScrollView();
        }

        private void GenerateAllLevels()
        {
            if (jsonFile == null)
            {
                EditorUtility.DisplayDialog("Thiếu file JSON", "Hãy kéo file witchway_50_levels_unity.json vào ô File JSON trước.", "OK");
                return;
            }
            if (templateScene == null)
            {
                EditorUtility.DisplayDialog("Thiếu Template Scene", "Hãy chọn một scene mẫu (ví dụ Assets/Scenes/Level_1.unity).", "OK");
                return;
            }
            if (floorTile == null || wallTile == null || playerPrefab == null || boxOrangePrefab == null || goalOrangePrefab == null)
            {
                EditorUtility.DisplayDialog("Thiếu Prefab/Tile", "Kiểm tra lại các ô Floor Tile, Wall Tile, Player, Box và Goal.", "OK");
                return;
            }

            WitchLevelPackJson pack = JsonUtility.FromJson<WitchLevelPackJson>(jsonFile.text);
            if (pack == null || pack.levels == null || pack.levels.Count == 0)
            {
                EditorUtility.DisplayDialog("Lỗi đọc JSON", "Không đọc được danh sách levels từ file JSON.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string templatePath = AssetDatabase.GetAssetPath(templateScene);
            if (!Directory.Exists(outputFolder))
                Directory.CreateDirectory(outputFolder);

            List<string> generatedScenePaths = new List<string>();
            int holeLayer = LayerMask.NameToLayer("Hole");

            try
            {
                for (int i = 0; i < pack.levels.Count; i++)
                {
                    WitchLevelEntryJson lv = pack.levels[i];
                    EditorUtility.DisplayProgressBar(
                        "Witch Way? Level Importer",
                        $"Đang sinh Level_{lv.level}: {lv.name} ({i + 1}/{pack.levels.Count})",
                        (float)(i + 1) / pack.levels.Count);

                    Scene scene = EditorSceneManager.OpenScene(templatePath, OpenSceneMode.Single);
                    BuildLevelInActiveScene(lv, holeLayer);

                    string savePath = $"{outputFolder.TrimEnd('/')}/Level_{lv.level}.unity";
                    EditorSceneManager.SaveScene(scene, savePath);
                    generatedScenePaths.Add(savePath);
                }

                if (updateBuildSettings)
                {
                    UpdateEditorBuildSettings(generatedScenePaths);
                }

                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog(
                    "Hoàn tất!",
                    $"Đã sinh thành công {generatedScenePaths.Count} scene vào thư mục {outputFolder}.",
                    "Tuyệt vời");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void BuildLevelInActiveScene(WitchLevelEntryJson lv, int holeLayer)
        {
            Grid grid = FindFirstObjectByType<Grid>();
            if (grid == null)
                throw new Exception("Template scene không có Grid!");

            Tilemap floorMap = null;
            Tilemap wallMap = null;
            foreach (Tilemap tm in grid.GetComponentsInChildren<Tilemap>(true))
            {
                if (tm.name == "Floor_Titlemap" || tm.name == "Floor_Tilemap") floorMap = tm;
                if (tm.name == "Wall_Titlemap" || tm.name == "Wall_Tilemap") wallMap = tm;
            }
            if (floorMap == null || wallMap == null)
                throw new Exception("Không tìm thấy Floor_Titlemap hoặc Wall_Titlemap trong Grid!");

            // 1. Xóa map & object gameplay cũ trong Template Scene
            floorMap.ClearAllTiles();
            wallMap.ClearAllTiles();

            foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                DestroyImmediate(p.gameObject);
            foreach (var b in FindObjectsByType<BoxController>(FindObjectsSortMode.None))
                DestroyImmediate(b.gameObject);
            foreach (var g in FindObjectsByType<Goal>(FindObjectsSortMode.None))
                DestroyImmediate(g.gameObject);

            if (holeLayer >= 0)
            {
                foreach (var col in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
                {
                    if (col != null && col.gameObject.layer == holeLayer)
                        DestroyImmediate(col.gameObject);
                }
            }

            // Tạo parent gọn gàng cho các object sinh ra
            GameObject levelRoot = GameObject.Find("LevelObjects");
            if (levelRoot != null) DestroyImmediate(levelRoot);
            levelRoot = new GameObject("LevelObjects");

            int h = lv.grid.Length;
            int w = 0;
            foreach (string row in lv.grid)
                if (row != null && row.Length > w) w = row.Length;

            int offsetX = w / 2;
            int offsetY = h / 2;

            Bounds mapBounds = new Bounds();
            bool hasBounds = false;

            // 2. Vẽ Tilemap & Spawn Prefab
            for (int r = 0; r < h; r++)
            {
                string row = lv.grid[r] ?? "";
                for (int c = 0; c < row.Length; c++)
                {
                    char ch = row[c];
                    if (ch == ' ') continue;

                    // Đảo trục Y vì hàng 0 của JSON nằm ở trên cùng, còn +Y của Unity hướng lên
                    Vector3Int cell = new Vector3Int(c - offsetX, (h - 1 - r) - offsetY, 0);
                    Vector3 worldCenter = grid.GetCellCenterWorld(cell);
                    worldCenter.z = 0f;

                    if (!hasBounds)
                    {
                        mapBounds = new Bounds(worldCenter, Vector3.one);
                        hasBounds = true;
                    }
                    else
                    {
                        mapBounds.Encapsulate(worldCenter);
                    }

                    if (ch == '#')
                    {
                        wallMap.SetTile(cell, wallTile);
                        continue;
                    }

                    // Mọi ô không phải tường/khoảng trống đều có sàn bên dưới
                    floorMap.SetTile(cell, floorTile);

                    GameObject prefabToSpawn = ch switch
                    {
                        '@' => playerPrefab,
                        'O' => boxOrangePrefab,
                        'P' => boxPurplePrefab,
                        'B' => boxBluePrefab,
                        'G' => boxGrayPrefab,
                        'o' => goalOrangePrefab,
                        'p' => goalPurplePrefab,
                        'b' => goalBluePrefab,
                        'H' => holePrefab,
                        _ => null
                    };

                    if (prefabToSpawn != null)
                    {
                        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabToSpawn);
                        instance.transform.SetParent(levelRoot.transform, true);
                        instance.transform.position = worldCenter;
                    }
                }
            }

            floorMap.CompressBounds();
            wallMap.CompressBounds();

            // 3. Tự động căn giữa và chỉnh zoom Camera cho vừa khít map
            if (autoFitCamera && hasBounds)
            {
                Camera cam = Camera.main;
                if (cam != null && cam.orthographic)
                {
                    Vector3 camPos = cam.transform.position;
                    cam.transform.position = new Vector3(mapBounds.center.x, mapBounds.center.y, camPos.z);
                    float sizeByHeight = (mapBounds.size.y * 0.5f) + 1.4f;
                    float sizeByWidth = ((mapBounds.size.x * 0.5f) + 1.2f) / Mathf.Max(0.5f, cam.aspect);
                    cam.orthographicSize = Mathf.Max(sizeByHeight, sizeByWidth, 3.6f);
                }
            }
        }

        private void UpdateEditorBuildSettings(List<string> levelPaths)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            string mainMenuPath = "Assets/Scenes/MainMenu.unity";
            if (File.Exists(mainMenuPath))
            {
                scenes.Add(new EditorBuildSettingsScene(mainMenuPath, true));
            }
            foreach (string path in levelPaths)
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif