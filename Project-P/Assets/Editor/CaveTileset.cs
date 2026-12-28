// 동굴 타일 + 절차적 맵 생성기 (유니티 에디터용)
//
// 이 파일 하나만 Assets 폴더 아무 곳에나 넣으면 됩니다.
//   1) 타일 그림 24장과 Rule Tile 2개가 Assets/CaveTileset 에 저절로 생깁니다.
//   2) 메뉴 Tools > 동굴 타일 > 맵 생성 창 에서 동굴 맵을 만들어 장면에 칠합니다.
//
// 에디터에서만 쓰는 코드라 빌드한 게임에는 들어가지 않습니다.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CaveTileset
{
    // ───────────────────────── 1. 맵 생성 규칙 ─────────────────────────

    public enum CaveMethod
    {
        [InspectorName("셀룰러 오토마타 (넓은 동굴)")] CellularAutomata,
        [InspectorName("랜덤 워크 (한 덩어리로 파낸 굴)")] RandomWalk
    }

    [Serializable]
    public class CaveSettings
    {
        public CaveMethod method = CaveMethod.CellularAutomata;
        public int width = 48;
        public int height = 32;
        public int seed = 1;
        public int wallPercent = 45;   // 셀룰러: 처음에 벽으로 채우는 비율
        public int floorPercent = 40;  // 랜덤 워크: 바닥이 이만큼 되면 멈춤
        public int smoothSteps = 5;    // 다듬는 횟수
        public int minRoom = 12;       // 이보다 작은 방은 벽으로 메움
        public int minPillar = 3;      // 이보다 작은 기둥은 바닥으로 지움
        public int corridorWidth = 2;  // 끊긴 방을 잇는 통로의 너비
    }

    public class CaveMap
    {
        public bool[,] wall;      // true = 벽, [x, y], y는 위로 갈수록 커짐
        public int corridors;     // 방을 잇느라 새로 판 통로 수
        public int floorCount;
        public int Width { get { return wall.GetLength(0); } }
        public int Height { get { return wall.GetLength(1); } }
    }

    /// <summary>설정과 시드로 동굴을 만든다. 같은 설정이면 늘 같은 맵이 나온다.</summary>
    public static class CaveGenerator
    {
        public const int MinSize = 12, MaxSize = 200;
        static readonly Vector2Int[] Four = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        public static CaveMap Generate(CaveSettings s)
        {
            int w = Math.Min(MaxSize, Math.Max(MinSize, s.width));
            int h = Math.Min(MaxSize, Math.Max(MinSize, s.height));
            var random = new System.Random(s.seed);

            // ① 거친 맵 만들기
            bool[,] wall = s.method == CaveMethod.RandomWalk
                ? Walk(w, h, s.floorPercent, random)
                : Fill(w, h, s.wallPercent, random);

            // ② 다듬기
            for (int i = 0; i < s.smoothSteps; i++) wall = Smooth(wall);

            // ③ 너무 작은 기둥과 방 없애기
            foreach (List<Vector2Int> pillar in Regions(wall, true))
                if (pillar.Count < s.minPillar && !TouchesBorder(pillar, w, h)) SetAll(wall, pillar, false);
            List<List<Vector2Int>> rooms = Regions(wall, false);
            List<Vector2Int> largest = Largest(rooms);
            foreach (List<Vector2Int> room in rooms)
                if (room.Count < s.minRoom && room != largest) SetAll(wall, room, true);
            if (largest == null) Dig(wall, new Vector2Int(w / 2, h / 2), 4); // 바닥이 하나도 없으면 가운데에 방 하나

            // ④ 끊긴 방을 통로로 이어 한 덩어리로 만들기
            var map = new CaveMap { wall = wall, corridors = Connect(wall, Math.Max(1, s.corridorWidth)) };
            foreach (bool isWall in wall) if (!isWall) map.floorCount++;
            return map;
        }

        // 칸마다 주사위를 굴려 벽을 놓는다. 가장자리는 늘 벽이다.
        static bool[,] Fill(int w, int h, int wallPercent, System.Random random)
        {
            var wall = new bool[w, h];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    wall[x, y] = random.Next(100) < wallPercent || IsBorder(x, y, w, h);
            return wall;
        }

        // 가운데에서 출발해 아무 방향으로나 걸으며 바닥을 판다.
        static bool[,] Walk(int w, int h, int floorPercent, System.Random random)
        {
            var wall = new bool[w, h];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++) wall[x, y] = true;

            int goal = (w - 2) * (h - 2) * Math.Min(80, Math.Max(5, floorPercent)) / 100;
            int limit = w * h * 200; // 끝없이 걷지 않도록 정한 상한
            var p = new Vector2Int(w / 2, h / 2);
            for (int step = 0, dug = 0; step < limit && dug < goal; step++)
            {
                if (wall[p.x, p.y]) { wall[p.x, p.y] = false; dug++; }
                Vector2Int next = p + Four[random.Next(4)];
                if (!IsBorder(next.x, next.y, w, h)) p = next;
            }
            return wall;
        }

        // 이웃 여덟 칸에 벽이 5개 이상이면 벽, 3개 이하면 바닥, 4개면 그대로.
        static bool[,] Smooth(bool[,] wall)
        {
            int w = wall.GetLength(0), h = wall.GetLength(1);
            var next = new bool[w, h]; // 새 배열에 써야 먼저 바뀐 칸이 이웃 계산에 섞이지 않는다
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (IsBorder(x, y, w, h)) { next[x, y] = true; continue; }
                    int count = 0;
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if ((dx != 0 || dy != 0) && wall[x + dx, y + dy]) count++;
                    next[x, y] = count > 4 || (count == 4 && wall[x, y]);
                }
            return next;
        }

        /// <summary>상하좌우로 이어진 칸끼리 묶는다.</summary>
        public static List<List<Vector2Int>> Regions(bool[,] wall, bool ofWall)
        {
            int w = wall.GetLength(0), h = wall.GetLength(1);
            var seen = new bool[w, h];
            var result = new List<List<Vector2Int>>();
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (seen[x, y] || wall[x, y] != ofWall) continue;
                    var region = new List<Vector2Int> { new Vector2Int(x, y) };
                    seen[x, y] = true;
                    for (int i = 0; i < region.Count; i++)
                        foreach (Vector2Int d in Four)
                        {
                            Vector2Int n = region[i] + d;
                            if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || seen[n.x, n.y] || wall[n.x, n.y] != ofWall) continue;
                            seen[n.x, n.y] = true;
                            region.Add(n);
                        }
                    result.Add(region);
                }
            return result;
        }

        // 가장 큰 방에서 벽을 뚫고 퍼져 나간다. 다른 방을 만나면 온 길을 따라 통로를 파고, 그 방에서도 이어서 퍼져 나간다.
        static int Connect(bool[,] wall, int corridorWidth)
        {
            int w = wall.GetLength(0), h = wall.GetLength(1), count = 0;
            List<List<Vector2Int>> rooms = Regions(wall, false);
            if (rooms.Count <= 1) return 0;

            var roomAt = new List<Vector2Int>[w, h];
            foreach (List<Vector2Int> room in rooms)
                foreach (Vector2Int c in room) roomAt[c.x, c.y] = room;

            var visited = new bool[w, h];
            var from = new Vector2Int[w, h]; // 어느 칸에서 왔는지. 방 안의 칸은 자기 자신
            var queue = new Queue<Vector2Int>();
            void Join(List<Vector2Int> room)
            {
                foreach (Vector2Int c in room) { visited[c.x, c.y] = true; from[c.x, c.y] = c; queue.Enqueue(c); }
            }

            Join(Largest(rooms));
            while (queue.Count > 0)
            {
                Vector2Int p = queue.Dequeue();
                foreach (Vector2Int d in Four)
                {
                    Vector2Int n = p + d;
                    if (IsBorder(n.x, n.y, w, h) || visited[n.x, n.y]) continue;
                    if (roomAt[n.x, n.y] == null) { visited[n.x, n.y] = true; from[n.x, n.y] = p; queue.Enqueue(n); continue; }
                    for (Vector2Int back = p; from[back.x, back.y] != back; back = from[back.x, back.y]) Dig(wall, back, corridorWidth);
                    Join(roomAt[n.x, n.y]);
                    count++;
                }
            }
            return count;
        }

        static void Dig(bool[,] wall, Vector2Int at, int size)
        {
            int w = wall.GetLength(0), h = wall.GetLength(1), start = -(size - 1) / 2;
            for (int dx = start; dx < start + size; dx++)
                for (int dy = start; dy < start + size; dy++)
                    if (!IsBorder(at.x + dx, at.y + dy, w, h)) wall[at.x + dx, at.y + dy] = false;
        }

        static bool IsBorder(int x, int y, int w, int h) { return x <= 0 || y <= 0 || x >= w - 1 || y >= h - 1; }

        static bool TouchesBorder(List<Vector2Int> cells, int w, int h)
        {
            foreach (Vector2Int c in cells) if (IsBorder(c.x, c.y, w, h)) return true;
            return false;
        }

        static void SetAll(bool[,] wall, List<Vector2Int> cells, bool value)
        {
            foreach (Vector2Int c in cells) wall[c.x, c.y] = value;
        }

        static List<Vector2Int> Largest(List<List<Vector2Int>> regions)
        {
            List<Vector2Int> best = null;
            foreach (List<Vector2Int> r in regions) if (best == null || r.Count > best.Count) best = r;
            return best;
        }
    }

    // ───────────────────────── 2. 맵 생성 창 ─────────────────────────

    public class CaveMapWindow : EditorWindow
    {
        const string MapName = "CaveMap", FloorName = "Floor", WallName = "Wall";

        [SerializeField] CaveSettings settings = new CaveSettings();
        [SerializeField] int margin = 4;
        [SerializeField] bool addCollider = true;
        [SerializeField] TileBase wallTile;
        [SerializeField] TileBase floorTile;
        [SerializeField] Grid target;

        CaveMap map;
        Texture2D preview;
        Vector2 scroll;
        bool hasTiles, hasTarget; // 한 번 그리는 동안 칸 수가 바뀌지 않도록 Layout 때만 갱신한다

        [MenuItem("Tools/동굴 타일/맵 생성 창", priority = 1)]
        public static void Open()
        {
            var window = GetWindow<CaveMapWindow>("동굴 맵 생성");
            window.minSize = new Vector2(340, 480);
            window.FindDefaults();
        }

        void OnEnable() { FindDefaults(); }
        void OnFocus() { FindDefaults(); }
        void OnDisable() { if (preview != null) DestroyImmediate(preview); }

        void FindDefaults()
        {
            if (wallTile == null) wallTile = AssetDatabase.LoadAssetAtPath<TileBase>(CaveInstaller.WallPath);
            if (floorTile == null) floorTile = AssetDatabase.LoadAssetAtPath<TileBase>(CaveInstaller.FloorPath);
            if (target == null)
            {
                GameObject found = GameObject.Find(MapName);
                if (found != null) target = found.GetComponent<Grid>();
            }
        }

        void OnGUI()
        {
            if (Event.current.type == EventType.Layout)
            {
                hasTiles = wallTile != null && floorTile != null;
                hasTarget = target != null;
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.LabelField("맵", EditorStyles.boldLabel);
            settings.method = (CaveMethod)EditorGUILayout.EnumPopup("만드는 방법", settings.method);
            settings.width = EditorGUILayout.IntSlider("가로 칸", settings.width, CaveGenerator.MinSize, CaveGenerator.MaxSize);
            settings.height = EditorGUILayout.IntSlider("세로 칸", settings.height, CaveGenerator.MinSize, CaveGenerator.MaxSize);
            using (new EditorGUILayout.HorizontalScope())
            {
                settings.seed = EditorGUILayout.IntField("시드", settings.seed);
                if (GUILayout.Button("다른 시드", GUILayout.Width(80)))
                {
                    settings.seed = UnityEngine.Random.Range(1, 1000000);
                    GUI.FocusControl(null); // 입력 칸이 옛 숫자를 붙들고 있지 않게 한다
                    GUI.changed = true;
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("규칙", EditorStyles.boldLabel);
            if (settings.method == CaveMethod.CellularAutomata)
                settings.wallPercent = EditorGUILayout.IntSlider("처음 벽 비율 (%)", settings.wallPercent, 30, 60);
            else
                settings.floorPercent = EditorGUILayout.IntSlider("파낼 바닥 비율 (%)", settings.floorPercent, 10, 70);
            settings.smoothSteps = EditorGUILayout.IntSlider("다듬는 횟수", settings.smoothSteps, 0, 10);
            settings.minRoom = EditorGUILayout.IntSlider("없앨 방 크기 (칸 미만)", settings.minRoom, 0, 100);
            settings.minPillar = EditorGUILayout.IntSlider("없앨 기둥 크기 (칸 미만)", settings.minPillar, 0, 30);
            settings.corridorWidth = EditorGUILayout.IntSlider("잇는 통로 너비", settings.corridorWidth, 1, 5);

            if (EditorGUI.EndChangeCheck() || map == null || preview == null) Rebuild();

            Rect area = GUILayoutUtility.GetAspectRect((float)map.Width / map.Height, GUILayout.MaxHeight(320));
            GUI.DrawTexture(area, preview, ScaleMode.ScaleToFit);
            EditorGUILayout.LabelField("바닥 " + map.floorCount * 100 / (map.Width * map.Height) + "% · 새로 판 통로 " + map.corridors + "개 · 바닥은 모두 이어져 있음", EditorStyles.miniLabel);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("장면에 칠하기", EditorStyles.boldLabel);
            wallTile = (TileBase)EditorGUILayout.ObjectField("벽 타일", wallTile, typeof(TileBase), false);
            floorTile = (TileBase)EditorGUILayout.ObjectField("바닥 타일", floorTile, typeof(TileBase), false);
            margin = EditorGUILayout.IntSlider("바깥 벽 두께", margin, 0, 20);
            addCollider = EditorGUILayout.Toggle("벽에 Collider 넣기", addCollider);
            target = (Grid)EditorGUILayout.ObjectField("다시 칠할 맵", target, typeof(Grid), true);

            if (!hasTiles)
            {
                EditorGUILayout.HelpBox("타일이 없습니다. 아래 버튼으로 먼저 만드세요.", MessageType.Warning);
                if (GUILayout.Button("타일 만들기", GUILayout.Height(30)))
                {
                    CaveInstaller.Install();
                    FindDefaults();
                    GUIUtility.ExitGUI();
                }
            }
            else
            {
                if (hasTarget)
                    EditorGUILayout.HelpBox("'" + (target != null ? target.name : MapName) + "'의 " + FloorName + "·" + WallName + " 타일을 지우고 다시 칠합니다. 손으로 고친 타일도 지워집니다. (Ctrl+Z로 되돌리기)", MessageType.Info);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    if (hasTarget && GUILayout.Button("이 맵 다시 칠하기", GUILayout.Height(30)) && target != null) Paint(target);
                    if (GUILayout.Button("새 맵으로 만들기", GUILayout.Height(30))) Paint(null);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        void Rebuild()
        {
            map = CaveGenerator.Generate(settings);
            if (preview != null) DestroyImmediate(preview);
            preview = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            var colors = new Color32[map.Width * map.Height];
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                    colors[y * map.Width + x] = map.wall[x, y] ? new Color32(74, 69, 100, 255) : new Color32(196, 172, 140, 255);
            preview.SetPixels32(colors);
            preview.Apply();
        }

        void Paint(Grid grid)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("동굴 맵 칠하기");
            if (grid == null)
            {
                var root = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, MapName));
                grid = root.AddComponent<Grid>();
                Undo.RegisterCreatedObjectUndo(root, "동굴 맵 만들기");
            }
            Tilemap floor = Layer(grid, FloorName, 0), wall = Layer(grid, WallName, 1);
            if (addCollider && wall.GetComponent<TilemapCollider2D>() == null) Undo.AddComponent<TilemapCollider2D>(wall.gameObject);

            // 맵의 한가운데가 Grid의 원점에 오게 놓는다. SetTilesBlock은 한 번에 칠해 큰 맵에서도 빠르다.
            int w = map.Width + margin * 2, h = map.Height + margin * 2;
            var floors = new TileBase[w * h];
            var walls = new TileBase[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int mx = x - margin, my = y - margin;
                    bool outside = mx < 0 || my < 0 || mx >= map.Width || my >= map.Height;
                    floors[y * w + x] = outside ? null : floorTile; // 벽 가장자리가 투명해서 벽 밑에도 바닥을 깐다
                    walls[y * w + x] = outside || map.wall[mx, my] ? wallTile : null;
                }
            var area = new BoundsInt(-w / 2, -h / 2, 0, w, h, 1);
            Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[] { floor, wall }, "동굴 맵 칠하기");
            floor.ClearAllTiles();
            wall.ClearAllTiles();
            floor.SetTilesBlock(area, floors);
            wall.SetTilesBlock(area, walls);
            EditorUtility.SetDirty(floor);
            EditorUtility.SetDirty(wall);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);

            target = grid;
            Selection.activeGameObject = grid.gameObject;
        }

        static Tilemap Layer(Grid grid, string layerName, int order)
        {
            Transform child = grid.transform.Find(layerName);
            if (child != null && child.TryGetComponent(out Tilemap existing)) return existing;
            var go = new GameObject(layerName);
            go.transform.SetParent(grid.transform, false);
            var tilemap = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            Undo.RegisterCreatedObjectUndo(go, "동굴 맵 만들기");
            return tilemap;
        }
    }

    // ───────────────────────── 3. 타일 만들기 ─────────────────────────

    public static class CaveInstaller
    {
        public const string Folder = "Assets/CaveTileset";
        public const string WallPath = Folder + "/CaveWall.asset";
        public const string FloorPath = Folder + "/CaveFloor.asset";
        const string SpriteFolder = Folder + "/Sprites";
        const string ExtrasPackage = "com.unity.2d.tilemap.extras";
        const string DoneKey = "CaveTileset.Installed", AskedKey = "CaveTileset.AskedPackage";
        const int Fixed = 0, Rotated = 1;            // RuleTile의 Transform
        const int Single = 0, RandomOutput = 1;      // RuleTile의 Output
        const int ColliderNone = 0, ColliderGrid = 2; // Tile.ColliderType

        static AddRequest addRequest;

        // Rule Tile은 2D Tilemap Extras 패키지에 있다. 이름으로 찾아서, 패키지가 없어도 이 파일이 오류를 내지 않게 한다.
        static Type RuleTileType { get { return Type.GetType("UnityEngine.RuleTile, Unity.2D.Tilemap.Extras"); } }

        [InitializeOnLoadMethod]
        static void AutoInstall()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (EditorUserSettings.GetConfigValue(DoneKey) == "1") return; // 한 번 만든 뒤에는 지워도 다시 만들지 않는다
                if (AssetDatabase.LoadAssetAtPath<TileBase>(WallPath) != null) return;
                if (RuleTileType == null && SessionState.GetBool(AskedKey, false)) return;
                if (Install()) CaveMapWindow.Open();
            };
        }

        [MenuItem("Tools/동굴 타일/타일 다시 만들기", priority = 20)]
        static void Reinstall()
        {
            if (AssetDatabase.IsValidFolder(Folder) &&
                !EditorUtility.DisplayDialog("동굴 타일", Folder + " 안의 그림과 Rule Tile을 처음 상태로 덮어씁니다. 직접 고친 내용은 사라집니다.", "덮어쓰기", "취소")) return;
            Install();
        }

        public static bool Install()
        {
            if (RuleTileType == null) { AskPackage(); return false; }

            Directory.CreateDirectory(SpriteFolder);
            foreach (string[] image in CaveImages.Png)
                File.WriteAllBytes(SpriteFolder + "/" + image[0] + ".png", Convert.FromBase64String(image[1]));
            AssetDatabase.Refresh();

            var sprites = new Sprite[CaveImages.Png.Length];
            for (int i = 0; i < sprites.Length; i++) sprites[i] = ImportSprite(SpriteFolder + "/" + CaveImages.Png[i][0] + ".png");

            SaveRuleTile(WallPath, sprites, 0, ColliderGrid, WallRules);
            SaveRuleTile(FloorPath, sprites, 16, ColliderNone, FloorRules);
            AssetDatabase.SaveAssets();
            EditorUserSettings.SetConfigValue(DoneKey, "1");
            Debug.Log("동굴 타일을 만들었습니다: " + Folder + " — 메뉴 Tools > 동굴 타일 > 맵 생성 창", AssetDatabase.LoadAssetAtPath<TileBase>(WallPath));
            return true;
        }

        static Sprite ImportSprite(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64; // 64픽셀 = 한 칸 = 1유닛
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            var more = new TextureImporterSettings();
            importer.ReadTextureSettings(more);
            more.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(more);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        class Rule
        {
            public string neighbors; public int transform; public int[] sprites;
            public Rule(string neighbors, int transform, params int[] sprites) { this.neighbors = neighbors; this.transform = transform; this.sprites = sprites; }
        }

        // 이웃 여덟 칸: 윗줄 셋, 왼쪽·오른쪽, 아랫줄 셋. O = 같은 타일, X = 다른 것, . = 상관없음
        // Rotated 규칙은 유니티가 90도씩 돌려 가며 맞춰 본다. 규칙끼리 겹치지 않아 순서는 상관없다.
        static readonly Rule[] WallRules =
        {
            new Rule(".X.OOOOO", Rotated, 1), // 테두리
            new Rule(".X.OXOO.", Rotated, 2), // 바깥 모서리
            new Rule(".O.XX.O.", Rotated, 3), // 얇은 벽
            new Rule(".X.XX.O.", Rotated, 4), // 끝
            new Rule(".X.XX.X.", Rotated, 5), // 외톨이
            new Rule("OOXOOOOO", Rotated, 6), // 안쪽 모서리 1
            new Rule("OOXOOOOX", Rotated, 7), // 안쪽 모서리 2 (나란히)
            new Rule("OOXOOXOO", Rotated, 8), // 안쪽 모서리 2 (대각선)
            new Rule("OOXOOXOX", Rotated, 9), // 안쪽 모서리 3
            new Rule("XOXOOXOX", Rotated, 10), // 안쪽 모서리 4
            new Rule(".X.OOOOX", Rotated, 11), // 테두리 + 오른쪽 아래
            new Rule(".X.OOXOO", Rotated, 12), // 테두리 + 왼쪽 아래
            new Rule(".X.OOXOX", Rotated, 13), // 테두리 + 양쪽 아래
            new Rule(".X.OXXO.", Rotated, 14), // 바깥 모서리 + 안쪽
            new Rule("OOOOOOOO", Fixed, 0, 15, 0, 15), // 속 (두 무늬를 섞는다)
        };

        // 바닥은 조건 없이 그림을 섞는다. Random은 노이즈 값(가운데 값이 흔함)으로 고르므로 흔한 그림을 가운데에 둔다.
        static readonly Rule[] FloorRules =
        {
            new Rule("........", Fixed, 23, 20, 18, 16, 17, 16, 17, 16, 17, 16, 17, 19, 21, 22),
        };

        // Rule Tile의 칸을 이름으로 찾아 채운다. 이미 있으면 그 파일을 고쳐 써서 장면의 연결이 끊기지 않는다.
        static void SaveRuleTile(string path, Sprite[] sprites, int defaultSprite, int collider, Rule[] rules)
        {
            ScriptableObject tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            bool isNew = tile == null;
            if (isNew) tile = ScriptableObject.CreateInstance(RuleTileType);

            var so = new SerializedObject(tile);
            so.FindProperty("m_DefaultSprite").objectReferenceValue = sprites[defaultSprite];
            so.FindProperty("m_DefaultColliderType").intValue = collider;
            SerializedProperty list = so.FindProperty("m_TilingRules");
            list.arraySize = rules.Length;
            for (int i = 0; i < rules.Length; i++)
            {
                SerializedProperty r = list.GetArrayElementAtIndex(i);
                r.FindPropertyRelative("m_Id").intValue = i + 1;
                r.FindPropertyRelative("m_GameObject").objectReferenceValue = null;
                r.FindPropertyRelative("m_MinAnimationSpeed").floatValue = 1f;
                r.FindPropertyRelative("m_MaxAnimationSpeed").floatValue = 1f;
                r.FindPropertyRelative("m_PerlinScale").floatValue = 0.73f;
                r.FindPropertyRelative("m_Output").intValue = rules[i].sprites.Length > 1 ? RandomOutput : Single;
                r.FindPropertyRelative("m_ColliderType").intValue = collider;
                r.FindPropertyRelative("m_RandomTransform").intValue = Fixed;
                r.FindPropertyRelative("m_RuleTransform").intValue = rules[i].transform;

                SerializedProperty images = r.FindPropertyRelative("m_Sprites");
                images.arraySize = rules[i].sprites.Length;
                for (int k = 0; k < rules[i].sprites.Length; k++) images.GetArrayElementAtIndex(k).objectReferenceValue = sprites[rules[i].sprites[k]];

                SerializedProperty neighbors = r.FindPropertyRelative("m_Neighbors"), positions = r.FindPropertyRelative("m_NeighborPositions");
                neighbors.arraySize = 0;
                positions.arraySize = 0;
                for (int k = 0; k < 8; k++)
                {
                    char c = rules[i].neighbors[k];
                    if (c == '.') continue;
                    int cell = k < 4 ? k : k + 1; // 가운데 칸(4번)은 건너뛴다
                    int n = neighbors.arraySize++;
                    positions.arraySize++;
                    neighbors.GetArrayElementAtIndex(n).intValue = c == 'O' ? 1 : 2; // This = 1, Not This = 2
                    positions.GetArrayElementAtIndex(n).vector3IntValue = new Vector3Int(cell % 3 - 1, 1 - cell / 3, 0);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            if (isNew) AssetDatabase.CreateAsset(tile, path); else EditorUtility.SetDirty(tile);
        }

        static void AskPackage()
        {
            SessionState.SetBool(AskedKey, true);
            if (addRequest != null && !addRequest.IsCompleted) return;
            if (!EditorUtility.DisplayDialog("동굴 타일", "Rule Tile을 쓰려면 2D Tilemap Extras 패키지가 필요합니다. 지금 설치할까요?\n설치가 끝나면 타일이 저절로 만들어집니다.", "설치", "나중에"))
            {
                Debug.LogWarning("2D Tilemap Extras 패키지가 없어 동굴 타일을 만들지 않았습니다. 메뉴 Tools > 동굴 타일 > 타일 다시 만들기 로 이어서 할 수 있습니다.");
                return;
            }
            addRequest = Client.Add(ExtrasPackage);
            EditorApplication.update += WatchPackage;
        }

        static void WatchPackage()
        {
            if (!addRequest.IsCompleted) return;
            EditorApplication.update -= WatchPackage;
            if (addRequest.Status == StatusCode.Failure)
                Debug.LogError("패키지를 설치하지 못했습니다: " + addRequest.Error.message + " — Window > Package Manager에서 2D Tilemap Extras를 직접 설치하세요.");
        }
    }

    // ───────────────────────── 4. 타일 그림 (PNG를 글자로 바꾼 것) ─────────────────────────

    public static class CaveImages
    {
        public static readonly string[][] Png =
        {
            new[] { "00-wall-full", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAABIElEQVR42u3aQQrCMBCF4bmC4E7EpRuhS7dewPsfp2JhIBSRRBudzPsXoZtu5kvy0iS102GalZsBAAAAAAAQuO13x6VJAvQuHoBRpkDL+5fzbb5O9+UplwFevLc0U0AeoHX4pwD4NPzSZEDv9B9mCkgBPIdt2TwDaofz3wG+7TEv3EOsBOiFEBbAiy9TvQdCaICyeAfYGsGiBdZ6LX+FEA5gy03LOgfkANargdwUeLcshg7BX+zdQy+D0gCjFr8pgOyp8Mi9zwjgYgQAAIYBaD0hTgkgOwLkL0dlAQhBAAAAAAAAAAAgLUCE0yTL+o0PQGSASAepptz7qVeB2vtEy1p47XV6SoCW/wksc/HyADX/E5hq+LEXAAAAAAAAAID5AU1uj5sw9KBtAAAAAElFTkSuQmCC" },
            new[] { "01-wall-edge", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACWUlEQVR42u2aPUsDQRCG9y8IdiJio42QUjsFsQnYWNkoFhIsxcpCsAi2NoKNYmEn2Iml4D+LrLDHZDOzO7O7d7mPCTwg4u2873O3MbnEmB48VlfWZximrw+qMAfxYnWGzF3v+/OXZGtzb7azffCP/ZnM8PH+M8Pghs05G1JChR8f3hawxR1UT1KAxR3MDfj6/DUHHD69e4mCzQ+VDpWHArC1KwGxQG4RvxwHGCAFe6wtIi2OCaAwnBCxorc3TyilBHC5vppWFBVAFYxBBZhc3LOQCIDlHW6+Xas1ArjlnQB4RrnFMQE+lYBQAI6As9PbOSgBkuKYgBRCAhyGEyJWmiIWYHx0GUQq4GQ8qYASsgVwC0sEcMpbYBlOcZ+oADusSQGx4piAHOwa2Poui+GEoAoe7p8vEBLALd+EAAdLAFY0BhQgKV5SAHwpLBYAD06VkCLAn5srwL0ZEglww+G7KakIv4ikuD835+zDtaICsBAQ7lXhrxOSwJ2ZU97PPifAL4WF4MiIrSP521QJnDX92YZbmBtSIi51RqpIjGICuspSBeyOjlF6JWBjbYTSewFUcSiAktCoACpYXcVjEiRXUIlMhhMwpZxUQulZ3DVMHaVyJTQ5uxUClokKUAEqQAW0Jgz8nHEQAmDRJku36gpo+oz3/jlAuo1MH8sP9goYvICUJ1MVoFtgwOU7J6COewama+XhbbPBCMBunnZOALZHuXu2UwKoou53/rdLeyUg9DXawW8BFVBQwOD+C9T52UHnXgjpDREVoAJUgApQASpABagAFaACVEAJ/gDfyc7ei3eECgAAAABJRU5ErkJggg==" },
            new[] { "02-wall-corner", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAC8UlEQVR42u3asUoEMRAG4HsFwU5EbLQRLLW0sTmw8QksRCx9AMFCbH0BwcJOsLUUfDPlDrPMjZnJP5PsbjZ3BwOed3vJfMkm2ezOZobX9tbuD49Zq69YsrXFIIkeHZ4t42D/tIv3ty816Hf5731+fEOxODaUTaM4BJoIknjsWJrU89OrGDEACUHCKAbweP/SRahIeG8F0JJOYSAIvJeZAWiyseAANPoCoCEB8N7pRkAAUt/R4EoAUASeOG0IF0KNAHe3j11QAKQ3ugFurh6iMSQATZwDaMnz09GEICVOAfj/LACxpJDEKUCq9bMQPABoSABoxM7/VCOYx4PaAfjIj/ZGGGF+fv2jxaLQ8PcQAJfzm2XE1gBaY7gRUslTADQoQEgITZwCxOZ+rTFSCIMB8ON5cqnQFj8StoSQHBRrA9CWv1JdshC0iqcKLg2Arv29CEkAuuBAC04ljyAgiSP10BBoL1gB4BVNFY5A8N+UECyJl0L41ws8hUsQEqYE4kkeaQgNIFw5ugFykspNHEWQegG9dIYA+LYY+tlQgSJQgFB3N8DeznEXi8/oezT6QOAYWs9cGQdSBQQAKZkaEJDTMrZ7tARAKhsOqBkg1gu0McAEICVqSZ5XuBSUNA7AU2EOgLfVrcdJA651EHQDlEjeE7EbNOjKNAYQvSYYIzFvr7OsSJsHQPckkleFNQPExhBv628ASgF4prImALS5uHmAkOjJ8cVKTAlAvGmCFMoT5wjNAkgtPwZA7l6AGyCV/JgAlm3y3gCG7P4IQnEACWHM5NHrfw2g2xGqfeqT6oFufkgbIhBALYufEnsAWQBjLn09yUsLIPMpUCPCWgN45v/JA6AbIRuADcBEAbR7Dk0D0B3fvnuAeyU45IanZSZYe4Cch6UmB4CuBtcKIAaBAox+LWAZ/Cw3R/lTpFUD9HEbvdfL4dquCBEA+CGpqQNID0WktsSaALDOBk0B5OwLNANQ5HHZKQIUfV64ZQDtsfkNwN/rF/qVCAb7OTg1AAAAAElFTkSuQmCC" },
            new[] { "03-wall-pipe", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAADKElEQVR42u2bPUoEQRCF9wqCmYiYaCIYamhiIph4AgMRQw8gGIipFxAMzARTQ8GbKbPYS9vb1f3qd9bdXajEYJz3TfXPq66eTH5/mxvb32+vn9N4uHv+E9eX97M4O72qxt7u8ffB/slc7GwdqqL2zOF/Ue+Rv2upI+kbtE7KHwqAgrAUACgIGgBaCBQACkL5riWApNMUQEu8B4BWFoQDSF9jJQEg4j0B1CC4AKhBQMV7AaAgqAGkh/YCEa4FgDwbfd88mgCeHl+qcXvz8CciMsACQG05NAFwcXY9OgRkCLAAfLx/sQCk8JwIewB6kyALACUeAeC1FGpXARMALfFoFkRth80BlOJXCgAq/j8BaJohSeqvASw4gJoldgHQghBZE3DNAEkWeIi3cITwRkgDQCteshMUGyIUQGsZzAFYiEf8gIkjTH8YAEizIAdgJZ5riJDaYBPA8BAJgNpWOBJAzRWKAUjDevLjDgFuPYAcAsMX1wgfYxLMszHP1JTBbABaF3h0eO6+DNbEUwCGSPPbEDCA3grQAmAFgSNeDIBaBqUuMAFIEDwA9MT3AEAbIcn6v7QAODtATwCU+DUACwClIeIAyCFYiecC4EyCk9pPCiDSCmsBkCdDPQDSgoglgNbyhw4BUrxmHvDcDlvMAVD6rwEoAXj5AekuMAxAzxR51QNHASA9Ko/yAj0A5NF4DsCiFhDZIWLSG9AC0BsK3hBCmiPKIdCrC3APRSQA0EqQ2S5QC8C6OlR6iry+oC2GkOKlADyOxmqmqrUKUOKhYkj59ZcZQNcOa84FIgBw0x8CYHUwYjkRegOYK4pq0t9zJUAAtFygGoBVh4g0C5CtcA9AdxigADQNEpEAEAgzAOX4zwFYdogsIoAphPJglALAqQl67wbzeaAmngUg9wAaAB7tsug2WDUEWgAs6gEaM4R6AS6AOVOUu0DOKrAITlACwLQ/YKzLEqUdptr5of6APAvKvrr8tkg0AK9LE2b3BiOaJDi9QUiTJHRvsJUF3FtjkX2CaJeoKQDPS5Pc+wJuAJCLk5FtsuhtkTAAY9wdRtpk2QBW/vL0Kl6f/wGMY88GfszuHgAAAABJRU5ErkJggg==" },
            new[] { "04-wall-cap", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAADhElEQVR42u2bv2sVQRDH8y8IdiLBRhshZdIpBJuATSobxUJCSrFKIaQIaW0EG8XCLmAnloL/WeQCEyZzMzs/dmbfnbwHAwkc9/b72dndmdl5Ozvbz/az8c/9ew+ve+y/EvPty69be/zo4MaePnnO2iJAcCKmwU0Dx2Ki1gIgwRguHGYKBgvizz587rYWAPy9YOUQOOFXP/7MBpIhHgBQCPh7Lj5+vbFpDGBlEODF+MuoaQBevzoTzeIFVDi2UggW8TAQANASawUx/Y+X1snb8zs2BIImng4CZikKgBq8j4q3QkgVz7meF8Dhszd3zAJAEq9B6PICr3g8oGnQVKhmPQA0CClur4mmACIQKAjq/kcv3tVD6BE/DXAyfFRFIIDBO+C92CwQygBIwrFxgYpXuCReA0EhmPcCaceXxEuDagUvGgj6rAaAgxD2Ak18FAAHoiWcPt/jBeYTwev6LfHeGJ4Tj58v9wIc3/cA0MS3QGjPZQFgIeA0FiC0dv5e8V6LeAEFAGObAcB5fCvhaM1+pXiPJ0hegMc38wIKQEo5JQAjxFshSAEZHh8LQNuYuIgsIn73wZ7JPHsHhkJFS2O7BQA0fv/8e/3p8jtr708vzDt2r3AvDO1Uwe7PeoEVALaR4r0AtLxgVjqDPyTxHIDjoxMXhBHitWMQH4UpAADCpgBwaz9ULeoFYIFQMfv0NNDENwOiKACrF1TNvjUKVEPiNQKIiKfp8SwQsgIYBSF79sHESHCtALxLgE2IPACw+KrTwBsKewGw2WBk9kcDkDJDC4BmTUBaBpkAMnMBTypsuiyxAqDilwrAXRDhloFl9tcAwHxfGAHgrQNk5gBbAFUArMWRSCVoVB1AMhVA5KVVdYGNAJgKI1xxxBsJ0hpjNgDuckVqssBNV+rFCACgEDQAmidkJkTSzVIpAArBuxlmA9Cu1RcFILsipAGgTVarBdBa/8MB9MQDIwC02u3SAXDiqwHs770cCyCzHrBpD8AQugFEkqFVA7DM/hoAAIQuANLsjwZAIVh7jlcHwFIbHOoBI0NgLwSLF6QCqL4Wi/QKaBAgGwydApE0OEO8JS22psZsf1BPPWApAKT+AK5HSAWgdYbS3pulLAFrp1izTc4KwNMgNWIT9LTKrQ5ApFtsKIBqCNmXIyYA3tb4FoAKD/D8hsB1N9j724CRALytsmkAvO3xSwfwDx1GtaQVAHB/AAAAAElFTkSuQmCC" },
            new[] { "05-wall-dot", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAADqElEQVR42u2bPYsUQRCG7y8IZiJiciaCqZmCmFxoZKIYyGEoRhcIBselJsIlioGZYCaGgv9MmYUeyrr6eKuqu/dDF95kd3Zm3qere3q6q46O/n/GfK5fu/kb0cEbP759f6OvX35uhILZO1j0Ru/eebgRN7/o/O1HURk4O2ucAvCMI2ogrUjaKePNfMW0BIBGEtVUEFL/pqKhPwvANBDt5D++/boiCUZvAG2sQEF0N/7+4vMqap5+3wPA6Yt3qxoAadBEQAwx7ykKgBqWFIXZDULGvAXAM6qZz0RTGQLt74jp16/OV7WbzhjWAPBuEYEQHhP4YOcZltQLQvQcEoTlHGEAFfMUgGTg5PFLU1brZyC080AQMq3/5OT0iqTHomecqxJFJQDaI46bl4xTAPydAAWBHo9CaPfijgXR1rfMUwASCM84/Q8SLQiABiE98mda34KgTaWl4zMQaPhPA2CZlyB4x1aigLc+BKAS/qihqLIAJMjDAIwyH+kG1LR2P2kA1qMvEs4Z3bpxzx07NOP8NxfAclAEQMT8YqQpYp7+B7meBQcCEFXUCAoiCqzdz7OnZ3/p7M2HVRCAT5ffVy1/qpjXjEeFmn/04HkNADXfAFDRE1dbf4T5aQDaxWZEQcT8VgB4EEa3PjU/HQASBTNbX4KQBsDNawA8CP80gNn9fygAelIEAN2o2CUAKoQqAP7auasRIAJoPyDhLwGgUUD3C2fMATwAFMLiLQWAn9ACsM1JUHociABAzc8AgEZBCUC29WcC8CZEBw0AmRJvBcCMt0BpDSANAH0EolPhmQCQFWdzUYSvBaAAtJehmX0/ukZhAmjS5gHoBWeZtxZGwwCioWTB6B3eyDK5tyQOA+AQpOQGZFtr5h4BsisUjgArw8Pa2BzVd639AWR73AVAxwEvl8fb2a2M0j3NS1vkLgA0mSkCgBr0Nla1DQ409LVUmRIAafs5A8Ayr+029TAPpcpEAViDYcW8FA1V81CyVDsgk8tnDYQZ8xzCcPMUQgYAhcAzPLLmKQQvC8TLIg0BkCBEU9t6A5CSpbqb7w1BMm+l1kUADDOPjAdIF1luGMkntGDwvEPrOT8kdb4CoQpAS7yMtHrXbHGk9IWHf2/zSN3AsIIJFEQFgJd9zuuQppfN0ItYIKIAkPR7rRhraKujILQKr4xZXo3SynGkqfXWS+i0Aio6/Y0UWki1SBKAvakdjEDQzC/amypSfpMNgmT44EpnM4XTB1tAvU+fP8xxIJi9lpNGAAAAAElFTkSuQmCC" },
            new[] { "06-wall-inner", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAB3UlEQVR42u3ZO07EMBAG4LkCEh1CiAYapJRQ0tCsxB0oEKdAouAYdHQcgrMFGcmRMX7Enpl17PwrjbTFRvF8mcw4Wbo4m+Ytx831/b+4urybDw/PwXh5elvi/fXjT3x9fv/G6cn5TPazV4AFYWQAH8Ekb441sSBsHSCEYJMoBbDHmbDV0CVAqgpiAKHkhwQIIbjJ+32hCwBOFaSSPyqAbTomJAFSCG7yoanQpAJqEUIAKQQ/+VhvoGMnJA3gQ/gRSt4N4pZqDYDULZADiTXFJEDpQksT0qqA3K1RDLA2uVqA0uNKAXKj0gatXWxs0bVXtBSiFiCHQDULl0bQAlhTBSIAXISWtwJxStdNWrsCJKcCC0ByvHEAJCZDcwCtLXLJhqmbhyHp5mijewAuwhAAHIRhAGohSOJEPVcB1Z7odnpcogWCPz3cNYUuTGzKEDf5FgBuMuZ7bE0mciNWHYC72ald09oLwwJwSy31kJR7otRCUAFwm02rZEsAcgi0pRefUlNAvQJ62Qus+e2QACUBAAAAYGq+jd0VgL+NbQ3T/BaQesE6XA9I7SglK2XTTTD1H8TupoBWf+hqDGr0BuwDAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAYE/xAzxAOXCL7DU0AAAAAElFTkSuQmCC" },
            new[] { "07-wall-inner2-side", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACIUlEQVR42u2bMU4EMQxFcwUkOoQQDTRIW0JJQ4PEHSgQp0Ci4Bh0dByCsw3KSh6ZkEwSx87a2az0u52Z9duxncS2uzjbLZp1c33/T1eXd8vjw0tUr8/vqz7ePv/o++tnr9OT88XBZ2QAIQQMYIVwTAC8/LVeKwSrACgQ4DoveBvUA+B6C7Dx2B1MAyiFEBqPZQIABUKJ8aYApCBsgcDGp4LiEAAwBAARMz4WGE0ByEEIQQCMGADQQQD4/CsFIJUl1AEIJQEgFhdUAEgBwQa2AsitFUBOm3/f7p722oLQ4gpmAHhxZgcTALDxXAByEJzWfz/nArXukIJgNgZQg2IIwmld5HAbnwLhJHI7NxRuAFhOMqdLu4NKAK1L3VhGkHADEQBw09oovgWg5D7dAGz5eZjG4MdLxYYchNLvOS7fjgHgdgsJOS6/zgWt4QHUboFNAND6ow/yBoyqCWACmAAmgAlgApgAJoCue32zAEZcEjtLxpfu+VXuBqXK4q33MAcgdurUclQm4gJc54K5Eyd4Bn6O2JlgDQBqjY8CAEMQPRSlvAGUOl+tC3QBUOv/EgBK3KC2LFZUGqOmP+50lQuElMJocXFU0+IHG1VrvPoGCYmKsKkOkd7GmwJA7QMw1SXW2/ijBKCyUbIHAFWtspIATDRLSzZID9cu35LuhhiYaMn1Q4zMUFPdMENTrcabH5trHZmLTY2aGpyco7NzeFp2fP4Xl5z1ktyBTA0AAAAASUVORK5CYII=" },
            new[] { "08-wall-inner2-cross", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACPElEQVR42u3bvU4DMQwAYL8CEhtCiAUWpI4wsrBU4h0YEE+BxMBjsLHxEDzboTvJlQlx4vw2dkDywNDr+avjpNcELs52y8hxc33/J64u75b9w7M3Xp7eDvH++vErvj6/tzg9OV8A/2YFOCBYBnAR1uTX1yLAhqAVgEMIAeDr1sBqUAkQqgIOwJe8egApAk3e7QvDA5RWQSh59QAxBJo8NzOoB/ANB5o4Td7XG1QApCBIkqehBmCdsyUQvqowBSBF8M0SagFo8rl9gQtofaMtrytBMAOQgyCpAuh1o62uXToUoNWN1sbIBYghQO/m1eJaqVMjxVABEKsmKYAPQg1A6UqRCzULoRrLZfMAORAmAVIgTANIINR9Hb7dPW6B/5deFzQmTxGmAXCTNwdAx6UEwNwQcMd3rJHVel8Ytcx7ve+wADU/5aEAYl9qeibfHaDlAxM1AKNNsXCsT3+UajhqBUwHQJOesgLch6bTNcERZ4L/CmixvpY0QQ6gNwz4npL0KGPuGkMAhBBqlW8IoNWvS0kAXKw3VDpkUhKLDZtSqCKAXIjcm6WJ1lpZgrunRgJQitCqf2RVALezSoLR6ilN1ybI/W4+CwKEdk/kIJgCQATLVRAFyEGYHkATAnA7KKcHcLecTwtQsjZQAUD3zoeSx2GRAqEOgDtgxPWFGIRagNB++xQElQDuGZsQgAUEoEfIfAeMYgCxaVINAHe6SgrAIQwPQJ+o4KHCqQDWPwTAanD7QgwgNAxUACDCjAA/IELpYsVYkhQAAAAASUVORK5CYII=" },
            new[] { "09-wall-inner3", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACiUlEQVR42u2bsU4DMQyG8wpIbAghFliQOsLIwlKJd2BAPAUSA4/BxsZD8GyH7iRXvtRO7OTSs3OcZKm99tr+X2xfmtjh6mI3WLa728cju7l+GPZPr6S9vXwc7PP9a2Y/37+TnZ9dDgGOrQI4QOgZQAxhFD9eCwAmCF4BcBBSAOC60cAbzAPQegEHgBLvGoAGAhYf5wX3AHIQUuLdA8hBwOKpu4IbAFIInMUhgWG4AZCDwIGgcgI2VwCkIKjQ6AqAxhtSdwfXAGqSIzbXAErnCZsCkIPQBYAaCF17gATCJgDEc4SuAEjEpyZLmwMQ2z+AXgFIIQXrYkqu04AKloTf755nVgJBCytYFV8CocRMAODEYwhmAcD6eisA5j2gRnwuBFqLrwZQO/qS21TrEAxrjr4FCzUjvJQHmAUghdA1AIlIzxCCJtlh6yUMij0Azm0iBCihlDdYMspjqd8aSj/QEgDqd1BhWgXA4m1wiUFZfSq89ne7XRFaCnyQrJtZTmy1/zmCdPHQykhrAWQXRTUrqFZcPQZQtSqsvcBSpo/tJADWzgmc6FIIId4q8pAUObESCEdbY1RZmQcANXuCs83RVH2dRQgw0iXiye1xrnAgB8HLPmC2QCJVPqLJC6eAE38PXjkuLpHJFRFZgaAVLy6S8gpA6v5ZALhocCkAluI/VSY7FUpSJzkA0vmCpVKYIgAYQqoK2yqAXKX4DMBYMs69yE0ecqHhqlweNw9w4rkcwUFYsxAypYFsmKBOcvQ0SXKt7jFNvxAJIOc6HISWoaCZ5FCunmyagvYx7o2WASzSNgcPOEpSAC0hNG2cxIsL8IIWQEsvaN46Ox7wBIcDB8ETAFHzNBxbAwC6/wCRapRcsQ0gqwAAAABJRU5ErkJggg==" },
            new[] { "10-wall-inner4", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAC4klEQVR42u2bsU4DMQyG/QpIbAghFliQOsLIwoLEOzAgngKJgcdgY+MheDZQKnJKUzuxHTu5a6+SB9qSy/+dL+fm/AP8v05Pzn+/v3628fH2uROvz+9TPD68oHF1efd7c32/Fxdnm6bAxgzHouaRzjXXEfUFrZC+whtcABSEpQGYIMQ/wqAhDglADiFoizonCJFK/CBESTwGgBLvCYCCUAKQaoy6JwAUBI54TwDSLKAAYOK3APJ0T79YO/s18Z4AqEzA5kxld4g9ADUIEvGelwEXQkk8CgD7R2pAjnjvLMBAUBpIAFja5ANohPcEkELIA9M2AaDE5xCkomOEW00P8RSMmj5XAPFeOwoAtSgWAUju8RzxFpdEC4DaHQKoisoawO3maRsaCNr0r2kLATXxLQBS4WksCoD2zI8EIIEA1qmfBiZeAgAbxxoCWKd+OnkLAKUxLCAAJpwjXjt5ye3RAgBWIO0AkFZ50usWm3T4nAugBLJlbYgBXuVsaRxJgURBiGO1rlPgWctTZbGmQiytNW4ALH7EpJGKtiqTWyFAD+EYAA8QGlDgLboknvOZNwjoddDSme4NIA3oeTAKwtEA0GTHUQAYGSuAFcAKYAWwAlgBrABWALOKnlUhzElwuqXeC8Ksfgu0iNaOcRBrQAs81z3BfGLWaS05602bohYQPK7t0nimu8KW22Y9FjfzbfFem6YjdohBu528dOETgDk0QI3qH9o+GtM+HJ0DCIuegeLj8TmDsOoTcGmRmRMAUX+AZaeId2Xn2iFiAWG0+JqvwB2AFkJLWasCQHVQjgBQO/stjZKqVtmeACzqegqASa+w9NY4arXndIrvACh5g7DOKi6IES3yVC1TbJfnGiY0NUIvALU6pmqY4FpmehumWsSrLTMcvxAXQm/DFLXoFU1TqVs0/yLHM+hpmqwBkJgnc217vkGucbJ3FkgBiI2TuXVWY5tdtHVWap4+FPc46iA/Rvv8H1AIZNo4DqqrAAAAAElFTkSuQmCC" },
            new[] { "11-wall-edge-right", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACm0lEQVR42u2bu0oEMRSG8wqCnYjYaCNsqZ2C2CzYWNkoFrJYitUWgsViayPYKBZ2gp1YCr7ZSBbOkMmck5xcZnaSzMLf7O65/N9k55JNhBhf8V/ra5sVR0k0G5rn7eW7oZB6XLAuEp8fvxWmne0Dr4Q/X39LyXgpHQCmGEaeHt9bgh4oj1JGAFJgiCOs+PzuGZUNClYfM2kSC8Di/rXCBMEyEccwVZwCYJNa31eQg/IoxQIQUrxPALc3i4YGAeDifN5SbAC6cS8As6uHlmSwntSlGQoAR9A8ZY4jyIF5qwFgH5oAuDYwVACg7ACcTWe1igKgGncCMD25rijJYCyxKhuA48PLlqRB7H1V0LytvkmQw+RRmMzHaMBmNHsAvhBC68vYvd2j1QGAeF8IaqyveZAJgjCZD2lAbcIFhCnWtS4HgqCM68FcEFQTOlRKWPPceCoWy1ED8E1gGu4ueTjfjy21tghNsEojMeQEYH9y2lCKhoMA6BBCCstZnCQB6NramFiVDQCOWY5gHs8FWGcAbE3ENm0z3wcMNb+IZZADICS+q59qbwD6Fnf0ZguAqxHACGAEMAIYAaRyWYt5Y5YUAPVBLDaIZABgj+IjgJIBxIKQ1EmweAAqhFgnQ5HiU16oedaESK6PyOwZoRLMFwPAa06wBPPZA+D8oyVKMK+bbvw77Hsz0sWTWZfmyfUBIXdiqZsPAjDEEeBq3usnMNShz10REgQglcsc9+gnC4C7gIMy3VgomYtp2+VON54UAN8lOwDBuFQ21+GuQqDML5fL5wDAtthThdDaMJGreXXFu2nnSLIjwHSmx5b9UxCSBsC5zMGw1yHU2+Zyu9Gh9gbpEJIH4HL0MQj11tmSAMBRb+xTzhmAfvRVALAh+x8/BXDSrKLAQAAAAABJRU5ErkJggg==" },
            new[] { "12-wall-edge-left", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAChUlEQVR42u2bsUoEMRCG5xUEOxGx0UawtbSxudInsBCx9AEEi8PWFxAs7ARbS8E3O4kQGWNmMjO5ZJPsHvzdZeb/P3K37O4EYPls97O7s7+RqjvDWn28f22ODs9+9fb6OQkYtpczRcmZlgalhMNzyoUtCRvrCyljzjwXkNPT48s/AOv753/iesfgSaFIwEPMEDZlAeCCe/kQVB8OgnT3cABTfSH1BVcEB/JKBdcCoOBbgmPvxQBIZQFABUgFTq2vCuDudv0jD+Dm6iEqDQALQNwn1hMoY16uiA/jJA0uBcABsQAIvaf6qQFopQUQC6ANPhwAqyS9YXVxvaFUEkDYpyQALiMLwMkXuVzdmIQBpHqFMCwAYt7NANzik+PzLAgSE1x/y7qYdzUAv9AVsULAN0KWMDngQu8qAGEBDEAKgQKoDaGFEPPOQQCqaVhACoKrIQkVrpcCSHmnekO4TangVLGYtr2WgrYN7yBZlCqYWyMHem5dEwB8z10jfElB7wGKAjjYO2VVy2TJnqAJPAUMay+pX8gJXQNOaW9VALSsSQC4q8esAbQEYbIdMFsALYWvDqCl4AuAqQC0BgHmfAlcdkBNAC2Grwag1fBVASz3AguARgHUvv9uHsDcIIDlScxIkED6SGrUnQIlHlp2BSD3TUv3AHLes40AATSvmGcDAE9YjA4BtIMGo4EAy7TFSBBAOmw0LABqxKxHAJbnDiCdtWsdAA6PBzhMAGLTltrxlBphQ5l+AtSgcRhe+wfZy7NG4EbNwzlfDYRu/gSpgwaSIWcOQrcAuPDaK0UXAPC5GxyeOogwLIBYeA2AXiEAPmQYO6MjAdDzLvhz3JQ6hjY8AA9hjgC+AUSspuugfs2wAAAAAElFTkSuQmCC" },
            new[] { "13-wall-edge-both", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAC7UlEQVR42u2bsWtUQRDG918Q7ETEJjaBlNopiE3AxspGsZBgKVYphBTB1iZgo6RIJ9gFS8H/7GSFDXtz883O7s6+t3vZg49weZm5+X7Z997e21nn5gu/7t65v2mpJetZzWQr/f71d0tfv1xu6eDhk83ho2dpMD+v/mw4+QRe55+/s0JxXA6vH9+us+XjqFFO1DyF4H+iGosBcCDoMWT+9NMFKw4AMqdR7AECkMxpAKTivZDhlEK8BQCkIQB8/HAu6tYDQDCyAZy8OzMD4HNxAN68PlWrBECsEO9roboBwB0MCsE5pmm8V45pBODV8QmrUgBBKgClsgKAzKcgDAXg+dO3O9ICQCBUAI5fvN9Q1QLwOeJJSAyBM4qUC4AqxHMeg5x0UJNAivMAYgg55ocFQM3HEPYeADJfOgri7xKLAog/WAtAMl8KoRRAXEvKh0OmuXOYS8T9fS0EmlMLQqoFeXDItFS8BEsLIKXS2NwanLZwa1lDLK1jNQC9aAKwTPb46OV/0d8/uHe0pSEA0KJThQfzsVAeKxgW+VyqQI0QgFYQtDVp4hYBoC1aA8Oi3iYAakeBJj96vzoAaRS0+M9ZgTUFgEZCSwBeXQHIufjsLYAlZAl3SADd3QUmgAlgApgAJoAJYAIYE8DSXz/XmjGaPBLbJ+MmzwRHN2/2UHRU82oA6CFHLxCqngprV1dSANaCULsq5UoXOXsAUGMcLo/XQOjVvLRE7qT1/l4BlJgv7hDpEUIugOoWmZ4gWJpPAugRgjkA2t93GwCoOkWlpqk1IdQAyG6VjdtdS9tSegAgtspyXd6ceTQqlgRQ2j+E/LEbJpB57hqhgbAUAHq/Rx5o+7+TdnrQwJK5Qmvz3ERHGsXJLTPS0Cm5S7QEgGZ50qm8AwDt80PXhtxRsLZ5BGFn3yCiVDsKWgCQ5vfS/qDY4w2AsIU0PtATgNwZHjJPIWztKQ5vuB2gGgDSadATgOCP3VCNAFAIIwFA23xj8/8A+SeC5TmCxAEAAAAASUVORK5CYII=" },
            new[] { "14-wall-corner-inner", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAADgUlEQVR42u3bv4vVQBAH8PsXBLtDxMZrhCu1UxCbg2usbBQLOSzF6grB4rC1EWw8LOwEO7EU/M8iK8xjM5kf39ndbPLyPBjwnpfdzCebfUl2cnT0/wf7uXnj1qDFZhNrHasE+P7t95BC2+m7dx4Mv378gaMnaBNYApAiJZ/i44evk0AwaHurD6vfeyePRsHbawJx9e7LoIUFgEC0AkDaKYaoBbCiFCDvmwDSZ8i2YYQeALxdKWGtb2l73gb/LIRAG1+8fD8J2oE3r6+aAqBRun0IQUpcAuBhJU5/U5oA7z/9ezaEUgAkIslb/eefNUeYG8Bq3wsJoDnC2ZNXgxa0A0/PLroD5JNgZDsJILWhIqAAPFoBWH3TV2D6vQaB8igG0BCskI6e1ZfUb34RVINAbYmjAN2JUgDa+UhIV4H5/0cA8jxgAOlaPIKQJx9BsO4B+N+iCLw9EyDfYb4T+dFAEpe2k0D451q/Fpw1kfK2JgDIDnjJ1G6PbhNB0NqenAZe52sJ5DTyjn5TAGqoJwAyCrxR1QSgd/La6aPNIx7AaA5AO799fDqK1BD/bEmMFM+fXe5Cw4ABeHIIwBwYVlspuccPX+wiB7h8+2kXOcYEwEu0FKAFhJc8CpDi+vPPf9EEgOaAkm0jpxv9fv/03D363QBqko9CpcTzWBygZ/IWgDT8OQBH2DsAnjwH4Ml3AYhMfmsCoOQJYIQwdzKthv/BAJSOAJ78pgCiX4GbAPAug0sBJhPhGgE8COsKcFMAGgK/DrCS1wB2CPsIwEfBQQIQgjf8+d3gZJFkX5NHnk9qsRkADUFbxeZ1TPATobWPAGvZrgnAEhDo0ffWLZsC9ESYA4AQqp4Kr+kbQFuhsqpZqgHWglAKMLkXiC5TrQEBWbKHAZDV2SUR6AFMS4Ci5fGlAXKEUoDJ+Y8WSCyFwJ9BdgVYAkGqBJfmgm4A0Xmh5XC3JkOkdmkRgFqEyHqjhwADICVsEYAIgjfka74OoYsgD8CrtqhBiC6ylN4QVQOU1gJ5CNEFFvSWOAyAFCtTwWPLibHF0S95MKIC8MptqVZ3ia/Iktohq2ASArAKlaMIc98RelWk0tskJoBXpW2VtfYE0KrGwgDS21r5iw5IdbeFMCeAVysovWOkAmgvKa0RwKoZRABGCPwtUf4WV7S+vxcAUi0KAeQI2mtsWwAwTwNCOESAv+Fk8T2zfnVfAAAAAElFTkSuQmCC" },
            new[] { "15-wall-full-b", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAABIUlEQVR42u3aPQoCMRCG4bmCYCeS0kbY0tYLeP/jKC4IkkIySXadn7eYA8zDJpn5VMppeWYuAQAAAAAAAAAAALBWx8MZgLpSH4H0AFtBhQTQIIR8BTQIYZ/BVoTQc4BpgL3e+WkA18t9rVnvuqtJ8N34bXms1YtgqWkVwHfz6QDq5gFQAlg9990APc27X4c/t//IC0AeAAAAAAAAgM2FSjzv+jNmDSnBgo+UkVj9NRCJVQi/QJrzAI8jccs9oQ5ERlZiiwtU8zI0KxewlhmoE6F0ALOTIQCMBSiqV2CPi9D87wLREiL1IBQtHmMd9ji98SepTH+S2vqrEG9rrnuA0SZmI0j5Y3pj4ZJ0B5D+CADgGYAjwCgMAAAAAAAAAAAYqheZ7YZ84w85FgAAAABJRU5ErkJggg==" },
            new[] { "16-floor-0", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACKklEQVR42u2bTWrDQAyFdZmuug4UCoVCIRQK7QV6/2OkJODiBI89kt6T5J+FNkHRaD7PaGRpLF/vL5erfH+83snwe698vp3+Rfvflg8tQdgZdAUFACVpAFpG1ghBs5KkZYyxGnonEwXgKtLrBPvJpgMYG7bsO1SAQwRCFwDNgOPIv3QKRAHQ2jEDaE1+CkCVyU/p7RLAWBe+BSov/y4Aj0qRZ3vP0egZYxZARnITnUDtGkBLVzLT28g0uqUvjEEZAdDj05yeZGd0SAC/P+ebaALnpgCcnp9ukgqACdHqKxSAJdCwIrklJsGCIDOiW1aCdQVtHsDSWJJV+2NsBcvDkIhJsHMNj0jUE0TbLA+A4TAj3qxmC7BEKjvnlZ5ijexl8i0QUtFphL4ZgKbUzXxqCF31Fpij9mgADWhpbE0V2hwEewdjOHIAWAsAljNRE+46BjMgRE666xjUOuN1dqjnMYDCAKDP8al6HmNLuVLhqByAlVeUfRfwFlNX/zIU3SgpBSCjU1QCQEazZMoHCgB0fxDdh1BflMxsk6GbMbMXJatNXgMA0V8oCaBnC8CuyjIuPGR0iq12xFLVZTrFvCF+AGBugczEx2MPdgxmpL4IG+llce/FydUDsF5uOACAYohUaGYyAKjfBi0Goj6Ts7xg9R7rqQC0EKgALFsAWbIuASD6S1HPhOAxYAsALLWDMgC8EKxX7EpdkEAta40dQdbdI04EGoA9fT4/1v0DRcpkXL/ha2sAAAAASUVORK5CYII=" },
            new[] { "17-floor-1", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACPklEQVR42u2b3UrEQAyF8zJeeb0gCIIgiCDoC/j+j7GyC5Vadrr5OSdJt3uRG53NJF87SWYmlc/Xp+NJvt6e/8n0d618vBz+xPrbkQ0jQeiZxgoKAErKAIyUbBGC5U2SkTLG26B1JgvASURrBPvJlgOYK/asO1SAQwTCEADLhPPIfy0LZAGw6nEDGDl/CUAX5y+N2yWA+Vj4Euj8+qsALAdl5nZNaozMsQqgorjJLqB2DWA0VirL28wyejReGJMyAmDEprVxUl3RsQBoA2cLAD/f72e5CQAeHYfHh7OwlgEUgCfQsCK5JybBgiAzonveBG8cuXkA1+aSqrM/xlLwPAzJcIJda0REsp4gWmd7AAyDGfFmM0uAJdLZuKhoDmtkL86PQLQCMO0JrE5CAViOutEy7Qk082lsMy+BNWpLBWhA1+a2nEK7g6B2MoYhdwBbAcAyJsthVRpEQNBE9PmYTKdVadBqzPL/U0TXRH1GBtL+3gQgkpe9ywChK1QKZ9UArGqw7V4gepi6+c1QxT1BGwBVFyVQANaNS3af0JoNEADLFIa+H0TfQ5gbJSvvCdGXMauNkt2ctwBA3C+0BKBZArBWWUbDQ8VVuVePeE51mUYxO8TvAJhLoLLwieiDpcGK0heho/xYPNo4uXkA3uaGOwBQDJEOl5kMAObdoEdB1mdyng2WNq2XArBCoALwLAHkkXULANlfikYcgseAWwDgOTtoAyAKwdti16pBAvVaW/QI8tw9IyPQAOzp8/n52F9Y7WPkJZMU1QAAAABJRU5ErkJggg==" },
            new[] { "18-floor-pebble", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACjElEQVR42u2bwUoEMQyG+zKePC8IgiAIIgh68SSCD+HNi+/gTXxXZRZGam06TfKnyThzyGW3mybfTpM07aTby7OvSe6uzn/J/Hmv3FwcfoT7W8oGShB65rEJBQAlbgAoJWuEwHmSEqXM4mnodWYUgElSrxHW/6w7gFyxZN2hAhwiEKoAcCbMI/9SFhgFgKtHDIByvgYgivO1cZsEkI+FL4HIj38XgHLQyNzekxo1czQBeBQ3owuoTQOgxibP8nZkGU2NTxaTWgRAjU2tccm7orMC0Bs4dwCWkRYNMQQASaCxiuSSmAQLguUkH++fLvlcu4VWA5gcLyUSgKW5VGmw5rwWwtP99VE0ewHOfGIAry9viyIx6HB6cpQRHSoVgMnIlvPT95YBMgSASR4fnv/I/J0VAGTprAaQgyg/yw1GZokQACgQtfWLzBDS0yqqWWO+G6zFBw/nKRDmAMo4UXtCSqO5TkIBcFrd3GBJLRHJAWvPWPYSaFErFXAAteJD79ycLrQ4CPZOZmHIDmAtAKyMGeVwVxr0gNCjc94oDSmEuA5aPgVLGyWNPSwAmrwsBYDQpSqF0WtudClsvhewOEtYxXbY+8bIqgF4nRO4A4hyWGICAH0+uNSC5wJgX5T0PCaj5pJ2n5sXJaM5TwFoNWA15wshAdSWQKsBq7oqa3HhwQJIqwGriTNJ0oZGntdxjG01YDcBAL0koUvAs/DR6IOlQY/SF6Ejee/YtBcnVw9AerlhBwCKISnCe0IWANi7wR4FZVNy1Gtykg1Wb1pfBJA7XRYfiDZ1GADUgFYnFtmnDwFg9JuiGofgMeA/AJBcmQsDQAtBets0Rerjox5rjp6E7LuPyAhmALb0+nw+9hvCWoetmqkpFwAAAABJRU5ErkJggg==" },
            new[] { "19-floor-crack", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACc0lEQVR42u2bS2rEMAyGfZmuuh4oFAqFQikU2gv0/seYkoEUN/ihx//LziQLbRLFjy+yLMt2+nx9ui7y9fb8T9bnUvl4ufyJ9ttaG2qCKGfVTSgAKBkGoFbIHiFoLCnVCmNYg7QzUQAWSdJGsP/scAB5wZZxh3JwCEfoAqCpMPf8vVkgCoC2HDOAWudLAGbpfEnvkAByXfgQmNn8RQC2SpFzu2Rq9NTRBDAiuIkOoA4NoKabRoa3kWF0TT8xKmU4QE+bWnppdETHAiB1nCcApqdFQ5wCgMXRsDy5xSfBnCDTo1sswWpBagCXx4eb7AVAry41gJ/v95usIEakxZBpPPMQ2IIowWD6BhRodyCUg4hMqU0DIAdRg7BCQgFADjXoWqAGgO0vpgUwWiTJmrsFIE3ZTQVAu7fY0jcD0KS6WQAk9Ul01UOgRW1bQOmdB0Cvbk0W2uwEpZXV3h0aQC0gujsArb/fCouRAOhxgAeE1RIiOy2aBrWNKTlErUUgOy/9XgVAMy+vlqBZPiP/vBtAXhAiKPI6SSuE0LWAJChan0uWy9tV5NTLYSmAfDj0Ul8tvd0CyCFE7xOEA2hlibwAPJslFADbxuVOr9T4nhWg9yHUByVROzx5LFB6x057975NzM7nlrBI6Z0HAGJ/gQ4AMb6pR2UZBx5G7BRby0mWNDSzUcwT4icA5hBg+wtG56HTINtpMs4eUiNB9jUZFMQ0wybGCSAAgGgxNOqeEAOAejVoKSDqmpzlAKZ0Wh8KQAuBCsAyBJAp6ykARN8U9XQI7gPuAYAldzANAC8E6xG7KeIAtFlryknIY2gRMwINwJGuz+e6v3UoXRt75A4KAAAAAElFTkSuQmCC" },
            new[] { "20-floor-rocks", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACl0lEQVR42u2bwUoEMQyG+zKePC8IgiAIIgh68SSCD+HNi+/gTXxXZRYq3aFpk/RPmnH3EFh2u2nyTZumaSfdX1/8LPJwc3kg+Xuu3F3t/kT6X8oGShB6ctuEAoCSaQAoJVuEIBlJiVJmMRq4zngBWCRxjbB+stMBlIo18w4V4BCBcAiApMMy8vdWAS8AUj1qAJTzNQBRnK+1O0oAZVvoFHh5vN0LGkDW6wJg3UgS6HbnZ3tBzM2a3tHg1wQwI7nxTqCOGgDVNiENoGKAFwBJttndC2g6rcUAj8RnJJVPszO6nnx9fqtHy2YBLE5TEh7AqI6W81IIJgA0gYYrHOc5ECR2JVS0RQTT97cPtqBqCGEASJyvQdCOyjSr9ldLoyXO11JuzcNIHtkfF8Dz0ytbqD2HVJJX6tsKfOWGh+t8eAC9bIwa1j0ISOenToHS2dKp/Ln2O+W8NEEKEQTXTpWO1X6rOd/LDzi1yjCrAHLZlJTsQgGQnC1SsSKPEjUASanbCgCnv1acUE+BFrW1AjSgXt816cUIcRDkdGo1SjQAEP2eAKCMGDXGy2HWMjgDgqfTrGVQaozlKLBcUUQAkOs4qk8zAKWirWaLHNunZYKjxdRN7AYty+ubBjDjpCgEAM97Qi0bTACM3vrS/B9hX0I/0XyWh36yFidR0HOBWnXGGgDiGC8kAM4UgF2VRQBolacsTo9RAbYLgHuNljrVyRebPCL+dABUfW7TALgd9upzke4Gmy2DvfpchHkf8lxAazwKYohzgRMABwCszdCs94QsAIh3gxoFXq/JaTZY3GV9KgApBFMAmimALFmHAOD9puiIQ/AY8B8AaGoHYQCMQtC+NxDqggRqWEv0JGTd3WNFMANwTK/Pl21/ATFMs5sdJ7AmAAAAAElFTkSuQmCC" },
            new[] { "21-floor-cracks", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACfUlEQVR42u2bTWrEMAyFdZmuuh4oFAqFQikU2gv0/seYkoWLJ8SJft6T7WYW2gRHtr7YsiUr8vn6dF3k6+35RspzrXy8XP7E+m5rDC1B6CltBQUAJd0AtJTMCMEyk6SljDEbtMZkAVhEtINgf9nuAGrFnnWHcnAIRxgCYOmw9vxHu0AWAKseN4CW8VsARjF+q90pAdRt4Utg5OmvArBulLm3a7bG+tnl8QEHoMfhJqrz1AAW43++313njBsAPY+3SOOtp83DWCBiHMMB7k39yFFeep/oWAC0Ad0dABoAE2IEQOsdYYa1rIhxcYCLQS2j6ndKu5bTFIbjYx+aCoQaxLpNbfgirTFOC2BrNtRSDD/qS3rl/lDJk3o21KLtRzKMYJ81IiJZXxCtc3gAjAEz/M00S4AlMvLgoqJJ1shZjG+BkBEHjWjvBmBJdTO/GqKteQnsUVsrQAM66tuShXY7QW1njIGcBkArgpsGgHcwxfDWOT3LYNU2yIBQDPcCsBoWjgatg9EA2EtMRJfW2uASFh+9bwLg3Ze18Xnky68zRFodojEKcYFhjdNR54q0WGArK2O5wJguHG6loLSZGWaFSAoAbwoKdbcwZTicWSe0NwYKAPT9IPoewlwo2fOaDH0Zs1soOZrxFgCI+4UhAWiWAKxUllHwkAkn6mfEk9VlDopZIU4D0DoLTA9A2+HeVXXGwSeiD7YNsp0mo/ZwiLR4tHByegDe/wPuAEA+REa4zGQAMEeDHgVZv8l5Aiztti7WvR0JwAqBCmCrru6oHg+Zpx8CQPafohGD4D7gPwDw5A6GARCF4C2xG6pAAjWtLXoEmXfP2BFoAM70+3zd9hd7vGEcvWBqLwAAAABJRU5ErkJggg==" },
            new[] { "22-floor-puddle", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACnElEQVR42u2bMU4EMQxFfZmtEOVKSEgIJBokJAq6rTkAN6DhRNyCU4GmGJQNcWI7/k5mdws3q2wm/43jJI6Hnh9ufhZ7ebw9svV3qT3d7f9M+19uDJx59LO2JS8AXjYMANfJFiFoPIm4zhDeIBUTBWAxkg4C/WaHA0g7tsw7rwDnEQi7AGgemEb+1ioQBUDbjxkAJ74EYBbxpXZnCSBt6z4FZnZ/EYC8UeTaLlkae55RBTBicxO9gTprAFxbGrm9jdxGc+0J8VBEAOwZU60djd7RoQBIA+cFADLSekOcAoAl0KAiuSUmuQVBZES3eILVg04eQOtZNCr3h5gKlpdBESLy3/dXO9aiPY6i3mAqfHd/YK0GYlMA0gHnwq9f34uWg4jIVMMApG6dClvF7t8+j6wEQjI1pgLAic7fei6+BcIKRJKsIU/hNdEt4VYYUvEcCPIQXxNtES6FUYNgBiBNdLYCm4foGggLhOYUqFFLO6iJLw364+v7n0VBUAXBFoDFtOIjPQEOQLOsRUOwekEXgFFvHwagBWImD/CKA6RdRzkv6BFjCZKtGCAt2VEBKK39I6aBJAB2A0g7am2AIiFoor+kYIu8tr+jNkFDD0NRELht8BSnwd4tca0dly/wPB7DToNc0sNi+Smw97IEkg8oZX40GaBSu9IR2JoWUxdK9mRua4kRi619ed9Eud4LSGD0GKJkNgSAxz0gtFQWUfAw4qbY2g9ZLjaQg0JWiF8AIKcAOl4gxLsug+igiag9nOJ2uLdwcvMArMUNFwBOMYRm+E4IAUB9GrR0EPWZnKUAU7qsDwWghQAFYJkCHgCs0wACIPpL0R5B7jHgFABYSuamAdALwVpiN1WdoJdba/ohzzK0iBUBBuCcPp9P2/4C4FbY0mvrEloAAAAASUVORK5CYII=" },
            new[] { "23-floor-mushroom", "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAACjklEQVR42u2bQUpEMQyGcxNXrlwPCIIgCCIM6AU8g1sv5B10507cunMvXsADjMzAG97U1zZJ/6SZebPIRjtt8732T1+aR8ur89Xa7q4vdmz4O9duLxdbk/42N4ecIfoZ2hIKAMq6Ach1so8QJCuJcp1ZrAauM14A1kbcSVg/2e4Axh1r9h1K4BBC2ARAMuBY+WtRwAuAtB81gJzzUwCiOD/VbpYAxm3hWyDy8mcBSBt5xnZOaGwZowigx+HG+wA1awC5ttTzeOt5jM61J4tBLQSwZU6ldtT7RGcFgCucRwCWSouGGAKARmislFyjSTARtFR0zUrQrqCDB1Abi3rl/rQQHu5vNoZK45GHE8i+FmenG0PNkbyeILrP8AAsJmyhN2YAnn+/t7Z8f1tF1RqydHwHwGCOznGSNWTt/D8AThC4KTscgNTJmhUmLXUSCkCS6rYCwBmP01a8BUrU0g7S/508PolM8sQk82oSQe5g3Im8frysvn4+m/fswQNIBTM0AMlkagBqEcPCYVYYREFAAnA/CEmXnBgAM1ponefCEwGQxuUSAG20cAMw7og76PCqWrOp30oihgRC2IRI+rrMAbB3r8OlUJcDYJkm7wYgp/TzAFBReS2AlssSEwC5ydVUniOWCADiQkmLGx7uU0ZfxhQLJT3L3tAAEPcLIQFwrthhpbIWBQ8IABZXY2IAklpezmVGakjFDw3Aoz7ABADq5idSbbBZGLSuLLGoPQxxO9xaOLn3ALTFDUcAIA2hCN8JWQAQvw3mOihVZHh9JqcpwOSG9SqAUhoLkbENA0CzBZAp6xAAvL8UbXEIrgGHAECTOwgDoBWCtto0VJ0gallL+iFk3t0jIpgBmNPn8+O2f7kzD9a4/XXdAAAAAElFTkSuQmCC" },
        };
    }
}
#endif
