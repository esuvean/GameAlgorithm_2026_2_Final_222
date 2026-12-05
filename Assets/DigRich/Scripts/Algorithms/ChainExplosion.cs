using System.Collections.Generic;

namespace DigRich
{
    /// <summary>폭발 처리 한 단계의 결과 (4강 CityInfectionStep 역할)</summary>
    public readonly struct BlastStep
    {
        public int ColumnId { get; }
        public bool Valid { get; }

        public BlastStep(int columnId, bool valid)
        {
            ColumnId = columnId;
            Valid = valid;
        }
    }

    /// <summary>
    /// [4강 Queue &amp; Graph] 교수님 PandemicInfectionAlgorithm 구조 그대로 만든 TNT 연쇄 폭발.
    /// - 그래프: 열 번호 → 이웃 열 번호들 (왼쪽, 자기 자신, 오른쪽)
    /// - 폭발 대기 큐: 폭발이 닿을 열을 순서대로 처리
    /// - HashSet: 이번 연쇄에서 이미 터진 TNT는 다시 터지지 않게 (아웃브레이크 중복 방지와 같음)
    /// TNT가 터지면 이웃 열의 맨 위 블록이 부서지고, 그 블록이 또 TNT면 연쇄가 이어집니다.
    /// </summary>
    public sealed class ChainExplosion
    {
        public const int MaxHitsPerChain = 60;    // 무한 연쇄 방지

        private readonly Dictionary<int, int[]> graph = new Dictionary<int, int[]>();
        private readonly Queue<int> blastQueue = new Queue<int>();
        private readonly HashSet<int> explodedTnt = new HashSet<int>();

        public int PendingCount => blastQueue.Count;
        public int ExplosionCount { get; private set; }     // 이번 연쇄에서 터진 TNT 수
        public int HitCount { get; private set; }           // 이번 연쇄에서 부순 블록 수

        public void Initialize(int columnCount)
        {
            graph.Clear();
            blastQueue.Clear();
            explodedTnt.Clear();

            for (int c = 0; c < columnCount; c++)
            {
                List<int> neighbors = new List<int>();
                if (c - 1 >= 0) neighbors.Add(c - 1);
                neighbors.Add(c);
                if (c + 1 < columnCount) neighbors.Add(c + 1);
                graph.Add(c, neighbors.ToArray());
            }
        }

        /// <summary>
        /// 메인 갱도용: 노드가 하나(0번)인 그래프.
        /// 폭발 한 번이 "아래 blastSize칸"을 큐에 넣고, 그중 TNT가 또 있으면 연쇄됩니다.
        /// </summary>
        public void InitializeShaft(int blastSize)
        {
            graph.Clear();
            blastQueue.Clear();
            explodedTnt.Clear();
            graph.Add(0, new int[blastSize]);   // 0번 노드 → 0번 노드 × blastSize (맨 위 블록을 blastSize번 부숨)
        }

        /// <summary>
        /// columnId 열에서 TNT(고유 키 tntKey)가 터졌습니다.
        /// 이미 터진 TNT면 false, 처음이면 이웃 열들을 폭발 대기 큐에 넣고 true.
        /// </summary>
        public bool Explode(int columnId, int tntKey)
        {
            if (!graph.ContainsKey(columnId)) return false;

            if (blastQueue.Count == 0 && HitCount == 0)
            {
                // 새로운 연쇄 시작 (교수님 코드: 큐가 비었으면 아웃브레이크 기록 초기화)
                explodedTnt.Clear();
                ExplosionCount = 0;
            }

            if (!explodedTnt.Add(tntKey)) return false;     // 이미 터진 TNT

            ExplosionCount++;
            foreach (int neighborId in graph[columnId])
            {
                blastQueue.Enqueue(neighborId);
            }
            return true;
        }

        /// <summary>큐에서 다음으로 폭발이 닿을 열을 꺼냅니다.</summary>
        public BlastStep ProcessNext()
        {
            if (blastQueue.Count == 0 || HitCount >= MaxHitsPerChain)
            {
                blastQueue.Clear();
                return new BlastStep(-1, false);
            }

            HitCount++;
            return new BlastStep(blastQueue.Dequeue(), true);
        }

        /// <summary>연쇄가 끝나면 호출 → 다음 연쇄를 위해 카운터 초기화</summary>
        public void EndChain()
        {
            blastQueue.Clear();
            HitCount = 0;
        }
    }
}
