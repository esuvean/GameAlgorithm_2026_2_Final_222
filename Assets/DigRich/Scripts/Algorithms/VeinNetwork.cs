using System.Collections.Generic;

namespace DigRich
{
    /// <summary>
    /// [이벤트 「광맥 러시」] 갱도 양쪽 벽의 칸들을 그래프로 보고 광석이 번지는 이벤트.
    ///
    /// 1) 확산 — 4강 PandemicInfectionAlgorithm 구조
    ///    · 그래프: 칸 번호 → 이웃 칸 번호들 (같은 벽 안에서 상하좌우)
    ///    · 확산 큐(Queue): 광석이 있는 칸을 순서대로 꺼내서 빈 이웃 하나로 번지게 함
    ///
    /// 2) 채굴 — 6강 BFS 구조
    ///    · 클릭한 칸에서 시작해 같은 광석으로 이어진 칸을 Queue + visited(HashSet)로 전부 모음
    ///    · 한 번에 이어진 칸 수가 많을수록 보너스
    /// </summary>
    public sealed class VeinNetwork
    {
        private readonly Dictionary<int, int[]> graph = new Dictionary<int, int[]>();
        private readonly Queue<int> spreadQueue = new Queue<int>();
        private int[] ore;     // 칸마다 광석 ID (0 = 비어 있음)

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int CellCount => Width * Height;
        public int OreCellCount { get; private set; }

        /// <summary>
        /// width × height 격자. splitColumn 을 기준으로 왼쪽 벽 / 오른쪽 벽이 나뉘어 서로 이어지지 않습니다.
        /// </summary>
        public void Initialize(int width, int height, int splitColumn)
        {
            Width = width;
            Height = height;
            ore = new int[width * height];
            graph.Clear();
            spreadQueue.Clear();
            OreCellCount = 0;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    List<int> neighbors = new List<int>();
                    bool leftWall = x < splitColumn;
                    if (x - 1 >= 0 && (x - 1 < splitColumn) == leftWall) neighbors.Add(Index(x - 1, y));
                    if (x + 1 < width && (x + 1 < splitColumn) == leftWall) neighbors.Add(Index(x + 1, y));
                    if (y - 1 >= 0) neighbors.Add(Index(x, y - 1));
                    if (y + 1 < height) neighbors.Add(Index(x, y + 1));
                    graph.Add(Index(x, y), neighbors.ToArray());
                }
            }
        }

        public int Index(int x, int y) => y * Width + x;

        public int OreAt(int cell) => cell >= 0 && cell < ore.Length ? ore[cell] : 0;

        public void Clear()
        {
            for (int i = 0; i < ore.Length; i++) ore[i] = 0;
            spreadQueue.Clear();
            OreCellCount = 0;
        }

        /// <summary>광석 씨앗 심기 (확산 큐에 넣음)</summary>
        public bool Seed(int cell, int oreId)
        {
            if (OreAt(cell) != 0) return false;
            ore[cell] = oreId;
            OreCellCount++;
            spreadQueue.Enqueue(cell);
            return true;
        }

        /// <summary>
        /// [4강] 확산 한 단계: 큐에서 칸을 꺼내 빈 이웃 하나에 같은 광석을 번지게 합니다.
        /// 번진 칸 번호를 돌려주고, 못 번졌으면 -1.
        /// </summary>
        public int SpreadStep(System.Random random, int maxCells)
        {
            int tries = spreadQueue.Count;
            while (tries-- > 0 && OreCellCount < maxCells)
            {
                int cell = spreadQueue.Dequeue();
                int oreId = OreAt(cell);
                if (oreId == 0) continue;               // 이미 캐진 칸

                List<int> empty = new List<int>();
                foreach (int neighbor in graph[cell])
                {
                    if (OreAt(neighbor) == 0) empty.Add(neighbor);
                }

                if (empty.Count == 0) continue;         // 더 번질 곳이 없음

                int target = empty[random.Next(empty.Count)];
                ore[target] = oreId;
                OreCellCount++;
                spreadQueue.Enqueue(cell);              // 다음에도 또 번질 수 있게 다시 넣음
                spreadQueue.Enqueue(target);
                return target;
            }
            return -1;
        }

        /// <summary>
        /// [6강 BFS] start 칸과 같은 광석으로 이어진 칸을 전부 모읍니다. (Queue + visited)
        /// </summary>
        public List<int> CollectCluster(int start)
        {
            List<int> cluster = new List<int>();
            int oreId = OreAt(start);
            if (oreId == 0) return cluster;

            Queue<int> frontier = new Queue<int>();
            HashSet<int> visited = new HashSet<int>();
            frontier.Enqueue(start);
            visited.Add(start);

            while (frontier.Count > 0)
            {
                int current = frontier.Dequeue();
                cluster.Add(current);

                foreach (int next in graph[current])
                {
                    if (visited.Contains(next) || OreAt(next) != oreId) continue;
                    visited.Add(next);
                    frontier.Enqueue(next);
                }
            }
            return cluster;
        }

        /// <summary>칸의 광석을 캐서 비웁니다.</summary>
        public void Remove(int cell)
        {
            if (OreAt(cell) == 0) return;
            ore[cell] = 0;
            OreCellCount--;
        }
    }
}
