using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class CaveRuntimeGenerator : MonoBehaviour
{
    public enum CaveMethod
    {
        CellularAutomata, // 셀룰러 오토마타 (넓은 동굴)
        RandomWalk        // 랜덤 워크 (한 덩어리로 파낸 굴)
    }

    [Header("타일맵 연결")]
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private Tilemap wallTilemap;
    [SerializeField] private TileBase floorTile;
    [SerializeField] private TileBase wallTile;

    [Header("시드 설정")]
    [Tooltip("체크하면 시작할 때마다 무작위 시드를 사용합니다.")]
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int seed = 1;

    [Header("맵 크기 및 외곽")]
    [Range(12, 200)] [SerializeField] private int width = 48;
    [Range(12, 200)] [SerializeField] private int height = 32;
    [Range(0, 20)]   [SerializeField] private int margin = 4;

    [Header("생성 규칙")]
    [SerializeField] private CaveMethod method = CaveMethod.CellularAutomata;
    [Range(30, 60)]  [SerializeField] private int wallPercent = 45;   // 셀룰러: 초기 벽 비율
    [Range(10, 70)]  [SerializeField] private int floorPercent = 40;  // 랜덤 워크: 목표 바닥 비율
    [Range(0, 10)]   [SerializeField] private int smoothSteps = 5;    // 다듬기 횟수
    [Range(0, 100)]  [SerializeField] private int minRoom = 12;       // 제거할 최소 방 크기
    [Range(0, 30)]   [SerializeField] private int minPillar = 3;      // 제거할 최소 기둥 크기
    [Range(1, 5)]    [SerializeField] private int corridorWidth = 2;  // 방 연결 통로 너비

    private static readonly Vector2Int[] FourDirections =
    {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1)
    };

    private void Start()
    {
        GenerateAndPaint();
    }

    /// <summary>설정에 따라 맵을 생성하고 타일맵에 배치합니다.</summary>
    public void GenerateAndPaint()
    {
        if (floorTilemap == null || wallTilemap == null || floorTile == null || wallTile == null)
        {
            Debug.LogError("[CaveRuntimeGenerator] Tilemap 또는 Tile 에셋이 연결되지 않았습니다.", this);
            return;
        }

        if (useRandomSeed)
        {
            // 현재 시간 틱과 Unity 랜덤을 조합해 매 시작마다 다른 시드 생성
            seed = UnityEngine.Random.Range(1, 1000000) ^ Environment.TickCount;
        }

        bool[,] wallMap = GenerateMapData();
        PaintToTilemap(wallMap);
    }

    private void PaintToTilemap(bool[,] wallMap)
    {
        int mapW = wallMap.GetLength(0);
        int mapH = wallMap.GetLength(1);
        int totalW = mapW + margin * 2;
        int totalH = mapH + margin * 2;

        var floors = new TileBase[totalW * totalH];
        var walls = new TileBase[totalW * totalH];

        for (int y = 0; y < totalH; y++)
        {
            for (int x = 0; x < totalW; x++)
            {
                int mx = x - margin;
                int my = y - margin;
                bool outside = mx < 0 || my < 0 || mx >= mapW || my >= mapH;

                floors[y * totalW + x] = outside ? null : floorTile;
                walls[y * totalW + x] = (outside || wallMap[mx, my]) ? wallTile : null;
            }
        }

        var area = new BoundsInt(-totalW / 2, -totalH / 2, 0, totalW, totalH, 1);

        floorTilemap.ClearAllTiles();
        wallTilemap.ClearAllTiles();

        floorTilemap.SetTilesBlock(area, floors);
        wallTilemap.SetTilesBlock(area, walls);
    }

    // ───────────────────────── 맵 생성 알고리즘 ─────────────────────────

    private bool[,] GenerateMapData()
    {
        var random = new System.Random(seed);

        bool[,] wall = method == CaveMethod.RandomWalk
            ? Walk(width, height, floorPercent, random)
            : Fill(width, height, wallPercent, random);

        for (int i = 0; i < smoothSteps; i++)
            wall = Smooth(wall);

        foreach (List<Vector2Int> pillar in Regions(wall, true))
            if (pillar.Count < minPillar && !TouchesBorder(pillar, width, height))
                SetAll(wall, pillar, false);

        List<List<Vector2Int>> rooms = Regions(wall, false);
        List<Vector2Int> largest = Largest(rooms);

        foreach (List<Vector2Int> room in rooms)
            if (room.Count < minRoom && room != largest)
                SetAll(wall, room, true);

        if (largest == null)
            Dig(wall, new Vector2Int(width / 2, height / 2), 4);

        Connect(wall, Math.Max(1, corridorWidth));
        return wall;
    }

    private static bool[,] Fill(int w, int h, int wallPct, System.Random random)
    {
        var wall = new bool[w, h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                wall[x, y] = random.Next(100) < wallPct || IsBorder(x, y, w, h);
        return wall;
    }

    private static bool[,] Walk(int w, int h, int floorPct, System.Random random)
    {
        var wall = new bool[w, h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                wall[x, y] = true;

        int goal = (w - 2) * (h - 2) * Math.Min(80, Math.Max(5, floorPct)) / 100;
        int limit = w * h * 200;
        var p = new Vector2Int(w / 2, h / 2);

        for (int step = 0, dug = 0; step < limit && dug < goal; step++)
        {
            if (wall[p.x, p.y])
            {
                wall[p.x, p.y] = false;
                dug++;
            }
            Vector2Int next = p + FourDirections[random.Next(4)];
            if (!IsBorder(next.x, next.y, w, h))
                p = next;
        }
        return wall;
    }

    private static bool[,] Smooth(bool[,] wall)
    {
        int w = wall.GetLength(0), h = wall.GetLength(1);
        var next = new bool[w, h];
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                if (IsBorder(x, y, w, h))
                {
                    next[x, y] = true;
                    continue;
                }
                int count = 0;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if ((dx != 0 || dy != 0) && wall[x + dx, y + dy])
                            count++;
                next[x, y] = count > 4 || (count == 4 && wall[x, y]);
            }
        }
        return next;
    }

    private static List<List<Vector2Int>> Regions(bool[,] wall, bool ofWall)
    {
        int w = wall.GetLength(0), h = wall.GetLength(1);
        var seen = new bool[w, h];
        var result = new List<List<Vector2Int>>();

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                if (seen[x, y] || wall[x, y] != ofWall) continue;
                var region = new List<Vector2Int> { new Vector2Int(x, y) };
                seen[x, y] = true;

                for (int i = 0; i < region.Count; i++)
                {
                    foreach (Vector2Int d in FourDirections)
                    {
                        Vector2Int n = region[i] + d;
                        if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || seen[n.x, n.y] || wall[n.x, n.y] != ofWall)
                            continue;
                        seen[n.x, n.y] = true;
                        region.Add(n);
                    }
                }
                result.Add(region);
            }
        }
        return result;
    }

    private static void Connect(bool[,] wall, int corridorW)
    {
        int w = wall.GetLength(0), h = wall.GetLength(1);
        List<List<Vector2Int>> rooms = Regions(wall, false);
        if (rooms.Count <= 1) return;

        var roomAt = new List<Vector2Int>[w, h];
        foreach (List<Vector2Int> room in rooms)
            foreach (Vector2Int c in room)
                roomAt[c.x, c.y] = room;

        var visited = new bool[w, h];
        var from = new Vector2Int[w, h];
        var queue = new Queue<Vector2Int>();

        void Join(List<Vector2Int> room)
        {
            foreach (Vector2Int c in room)
            {
                visited[c.x, c.y] = true;
                from[c.x, c.y] = c;
                queue.Enqueue(c);
            }
        }

        Join(Largest(rooms));
        while (queue.Count > 0)
        {
            Vector2Int p = queue.Dequeue();
            foreach (Vector2Int d in FourDirections)
            {
                Vector2Int n = p + d;
                if (IsBorder(n.x, n.y, w, h) || visited[n.x, n.y]) continue;
                if (roomAt[n.x, n.y] == null)
                {
                    visited[n.x, n.y] = true;
                    from[n.x, n.y] = p;
                    queue.Enqueue(n);
                    continue;
                }
                for (Vector2Int back = p; from[back.x, back.y] != back; back = from[back.x, back.y])
                    Dig(wall, back, corridorW);
                Join(roomAt[n.x, n.y]);
            }
        }
    }

    private static void Dig(bool[,] wall, Vector2Int at, int size)
    {
        int w = wall.GetLength(0), h = wall.GetLength(1), start = -(size - 1) / 2;
        for (int dx = start; dx < start + size; dx++)
            for (int dy = start; dy < start + size; dy++)
                if (!IsBorder(at.x + dx, at.y + dy, w, h))
                    wall[at.x + dx, at.y + dy] = false;
    }

    private static bool IsBorder(int x, int y, int w, int h) => x <= 0 || y <= 0 || x >= w - 1 || y >= h - 1;

    private static bool TouchesBorder(List<Vector2Int> cells, int w, int h)
    {
        foreach (Vector2Int c in cells)
            if (IsBorder(c.x, c.y, w, h)) return true;
        return false;
    }

    private static void SetAll(bool[,] wall, List<Vector2Int> cells, bool value)
    {
        foreach (Vector2Int c in cells)
            wall[c.x, c.y] = value;
    }

    private static List<Vector2Int> Largest(List<List<Vector2Int>> regions)
    {
        List<Vector2Int> best = null;
        foreach (List<Vector2Int> r in regions)
            if (best == null || r.Count > best.Count) best = r;
        return best;
    }
}
