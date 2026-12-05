using System.Collections.Generic;

namespace DigRich
{
    /// <summary>일꾼 종족 (10강 UnitRace 역할)</summary>
    public enum CrewRace
    {
        Human,   // 인간
        Dwarf,   // 드워프
        Mole,    // 두더지
        Robot    // 로봇
    }

    /// <summary>일꾼 직업 (10강 UnitJob 역할)</summary>
    public enum CrewJob
    {
        Digger,  // 곡괭이꾼
        Runner   // 운반꾼
    }

    /// <summary>시너지 계산에 넘기는 일꾼 정보 (10강 UnitSnapshot 역할)</summary>
    public readonly struct CrewSnapshot
    {
        public string Name { get; }
        public CrewRace Race { get; }
        public CrewJob Job { get; }
        public bool IsWorking { get; }

        public CrewSnapshot(string name, CrewRace race, CrewJob job, bool isWorking)
        {
            Name = name;
            Race = race;
            Job = job;
            IsWorking = isWorking;
        }
    }

    /// <summary>시너지 결과 (10강 SynergyResult 역할)</summary>
    public sealed class CrewSynergyResult
    {
        public Dictionary<CrewRace, int> RaceCounts { get; } = new Dictionary<CrewRace, int>();
        public Dictionary<CrewJob, int> JobCounts { get; } = new Dictionary<CrewJob, int>();
        public List<string> ActiveNames { get; } = new List<string>();

        public float MinePowerMultiplier = 1f;   // 일꾼 채굴력 배율
        public float MoveSpeedMultiplier = 1f;   // 일꾼 이동 속도 배율
        public float CartSpeedMultiplier = 1f;   // 광차 속도 배율
        public float WageMultiplier = 1f;        // 월급 배율
    }

    /// <summary>
    /// [10강 오토체스 시너지] 교수님 SynergyCalculator와 같은 방식.
    /// 1) 일 안 하는 일꾼 제외  2) 같은 이름은 한 번만(HashSet)  3) 종족·직업별 수를 Dictionary로 집계
    /// 4) 인원수 조건을 만족하면 보너스 적용 (강한 단계만 적용)
    /// </summary>
    public sealed class CrewSynergyCalculator
    {
        public CrewSynergyResult Calculate(IReadOnlyList<CrewSnapshot> crew)
        {
            CrewSynergyResult result = new CrewSynergyResult();
            if (crew == null || crew.Count == 0) return result;

            HashSet<string> countedNames = new HashSet<string>();
            foreach (CrewSnapshot member in crew)
            {
                if (!member.IsWorking) continue;
                if (!countedNames.Add(member.Name)) continue;

                result.RaceCounts[member.Race] = GetCount(result.RaceCounts, member.Race) + 1;
                result.JobCounts[member.Job] = GetCount(result.JobCounts, member.Job) + 1;
            }

            int dwarf = GetCount(result.RaceCounts, CrewRace.Dwarf);
            int human = GetCount(result.RaceCounts, CrewRace.Human);
            int mole = GetCount(result.RaceCounts, CrewRace.Mole);
            int robot = GetCount(result.RaceCounts, CrewRace.Robot);
            int digger = GetCount(result.JobCounts, CrewJob.Digger);
            int runner = GetCount(result.JobCounts, CrewJob.Runner);

            // 드워프: 강한 단계만 적용
            if (dwarf >= 4)
            {
                result.MinePowerMultiplier *= 1.6f;
                result.ActiveNames.Add("드워프 4 · 채굴력 ×1.6");
            }
            else if (dwarf >= 2)
            {
                result.MinePowerMultiplier *= 1.3f;
                result.ActiveNames.Add("드워프 2 · 채굴력 ×1.3");
            }

            if (human >= 3)
            {
                result.WageMultiplier *= 0.7f;
                result.ActiveNames.Add("인간 3 · 월급 ×0.7");
            }

            if (mole >= 2)
            {
                result.MoveSpeedMultiplier *= 1.5f;
                result.ActiveNames.Add("두더지 2 · 이동 ×1.5");
            }

            if (robot >= 2)
            {
                result.CartSpeedMultiplier *= 1.5f;
                result.ActiveNames.Add("로봇 2 · 광차 ×1.5");
            }

            if (digger >= 4)
            {
                result.MinePowerMultiplier *= 1.2f;
                result.ActiveNames.Add("곡괭이꾼 4 · 채굴력 ×1.2");
            }

            if (runner >= 3)
            {
                result.CartSpeedMultiplier *= 1.25f;
                result.ActiveNames.Add("운반꾼 3 · 광차 ×1.25");
            }

            return result;
        }

        /// <summary>key가 없을 때 예외 대신 0을 반환 (10강 TODO 12)</summary>
        private static int GetCount<TKey>(Dictionary<TKey, int> counts, TKey key)
        {
            return counts.TryGetValue(key, out int count) ? count : 0;
        }
    }

    /// <summary>일꾼이 고를 수 있는 목표 열 후보</summary>
    public readonly struct ColumnCandidate
    {
        public int ColumnId { get; }
        public int Value { get; }       // 맨 위 블록 가치
        public int Distance { get; }    // 일꾼과의 거리 (굴을 따라가는 대략 거리)
        public int Hp { get; }          // 남은 단단함
        public bool Available { get; }  // 다른 일꾼이 맡지 않았는지

        public ColumnCandidate(int columnId, int value, int distance, int hp, bool available)
        {
            ColumnId = columnId;
            Value = value;
            Distance = distance;
            Hp = hp;
            Available = available;
        }
    }

    /// <summary>
    /// [10강 TargetSelector] 교수님 "사거리 → 거리 → 체력 → ID" 비교를 "맡은 사람 없음 → 가치 → 거리 → 단단함 → ID" 로 바꿔 씁니다.
    /// 목록을 한 번 훑으며 더 좋은 후보로 교체하는 선형 탐색입니다.
    /// </summary>
    public sealed class WorkerTargetSelector
    {
        public int SelectTarget(IReadOnlyList<ColumnCandidate> candidates)
        {
            if (candidates == null || candidates.Count == 0) return -1;

            bool found = false;
            ColumnCandidate best = default;

            foreach (ColumnCandidate candidate in candidates)
            {
                if (!found || IsBetter(candidate, best))
                {
                    best = candidate;
                    found = true;
                }
            }

            return found ? best.ColumnId : -1;
        }

        private static bool IsBetter(ColumnCandidate a, ColumnCandidate b)
        {
            if (a.Available != b.Available) return a.Available;     // 1. 아무도 안 맡은 열
            if (a.Value != b.Value) return a.Value > b.Value;       // 2. 더 비싼 블록
            if (a.Distance != b.Distance) return a.Distance < b.Distance; // 3. 더 가까운
            if (a.Hp != b.Hp) return a.Hp < b.Hp;                   // 4. 더 무른
            return a.ColumnId < b.ColumnId;                         // 5. 번호가 작은
        }
    }
}
