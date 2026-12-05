using System.Collections.Generic;

namespace DigRich
{
    // ───────────────────────── 11강 데이터 (FactoryData 그대로) ─────────────────────────

    /// <summary>제작법: 결과물 ← 재료들 (11강 RecipeDefinition)</summary>
    public sealed class RecipeDefinition
    {
        public RecipeDefinition(string output, params string[] inputs)
        {
            Output = output;
            Inputs = new List<string>(inputs);
        }

        public string Output { get; }
        public IReadOnlyList<string> Inputs { get; }
    }

    /// <summary>제작 순서 (11강 ProductionPlan)</summary>
    public sealed class ProductionPlan
    {
        public List<string> Steps { get; } = new List<string>();
        public bool HasCycle { get; set; }
    }

    /// <summary>공정 하나의 처리 속도 (11강 MachineSnapshot)</summary>
    public sealed class MachineSnapshot
    {
        public MachineSnapshot(string id, string displayName, float secondsPerItem, bool enabled)
        {
            Id = id;
            DisplayName = displayName;
            SecondsPerItem = secondsPerItem;
            Enabled = enabled;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public float SecondsPerItem { get; }
        public bool Enabled { get; }
        public float ItemsPerMinute => Enabled && SecondsPerItem > 0f ? 60f / SecondsPerItem : 0f;
    }

    /// <summary>고지서 (11강 WorkOrder 역할: 우선순위·마감·금액)</summary>
    public sealed class Bill
    {
        public Bill(int id, string title, int priority, float deadline, long amount)
        {
            Id = id;
            Title = title;
            Priority = priority;
            Deadline = deadline;
            Amount = amount;
        }

        public int Id { get; }
        public string Title { get; }
        public int Priority { get; }
        public float Deadline { get; }
        public long Amount { get; }
    }

    // ───────────────────────── 11강 알고리즘 ─────────────────────────

    /// <summary>
    /// [11강 ProductionPlanner] 곡괭이 제작법 그래프를 DFS + 후위 순회로 탐색해
    /// "재료 → 중간재 → 완성품" 제작 순서를 만듭니다. (교수님 코드 그대로)
    /// 예) 철 곡괭이 ← 철괴 + 구리괴,  철괴 ← 철 + 석탄
    /// 시간 O(V+E), 공간 O(V)
    /// </summary>
    public sealed class SmeltingPlanner
    {
        public ProductionPlan BuildPlan(string targetProduct, IReadOnlyList<RecipeDefinition> recipes)
        {
            ProductionPlan result = new ProductionPlan();

            Dictionary<string, RecipeDefinition> recipeMap = BuildRecipeMap(recipes);
            HashSet<string> visited = new HashSet<string>();
            HashSet<string> visiting = new HashSet<string>();

            Visit(targetProduct, recipeMap, visited, visiting, result);
            return result;
        }

        private static void Visit(string product, Dictionary<string, RecipeDefinition> recipeMap,
            HashSet<string> visited, HashSet<string> visiting, ProductionPlan result)
        {
            if (result.HasCycle || visited.Contains(product)) return;

            if (!visiting.Add(product))
            {
                result.HasCycle = true;     // 탐색 중인 제품을 다시 만남 = 순환
                return;
            }

            if (recipeMap.TryGetValue(product, out RecipeDefinition recipe))
            {
                foreach (string input in recipe.Inputs)
                    Visit(input, recipeMap, visited, visiting, result);   // 재료 먼저
            }

            visiting.Remove(product);
            visited.Add(product);
            result.Steps.Add(product);      // 재료가 모두 들어간 뒤 자기 자신 추가
        }

        /// <summary>
        /// 완성품 1개에 필요한 "원재료(광석)" 개수를 DFS로 셉니다.
        /// 제작법이 없는 것 = 원재료. 같은 재료가 여러 번 나오면 그만큼 더합니다.
        /// </summary>
        public Dictionary<string, int> CountRawNeeds(string targetProduct, IReadOnlyList<RecipeDefinition> recipes)
        {
            Dictionary<string, RecipeDefinition> recipeMap = BuildRecipeMap(recipes);
            Dictionary<string, int> needs = new Dictionary<string, int>();
            CountRaw(targetProduct, recipeMap, needs, 0);
            return needs;
        }

        private static void CountRaw(string product, Dictionary<string, RecipeDefinition> recipeMap,
            Dictionary<string, int> needs, int depth)
        {
            if (depth > 16) return;     // 순환 방지용 안전장치

            if (!recipeMap.TryGetValue(product, out RecipeDefinition recipe))
            {
                needs[product] = (needs.TryGetValue(product, out int count) ? count : 0) + 1;
                return;
            }

            foreach (string input in recipe.Inputs)
                CountRaw(input, recipeMap, needs, depth + 1);
        }

        private static Dictionary<string, RecipeDefinition> BuildRecipeMap(IReadOnlyList<RecipeDefinition> recipes)
        {
            Dictionary<string, RecipeDefinition> recipeMap = new Dictionary<string, RecipeDefinition>();
            foreach (RecipeDefinition recipe in recipes)
                recipeMap[recipe.Output] = recipe;
            return recipeMap;
        }
    }

    /// <summary>
    /// [11강 BottleneckAnalyzer] 가동 중인 공정 중 분당 처리량이 가장 낮은 공정을 찾습니다.
    /// "채굴"보다 "광차"가 느리면 광석이 줄을 서서 쌓이므로 광차가 병목입니다. 선형 탐색 O(n)
    /// </summary>
    public sealed class BottleneckAnalyzer
    {
        public string FindBottleneck(IReadOnlyList<MachineSnapshot> machines)
        {
            if (machines == null || machines.Count == 0) return string.Empty;

            MachineSnapshot best = null;
            foreach (MachineSnapshot machine in machines)
            {
                if (!machine.Enabled) continue;

                if (best == null ||
                    machine.ItemsPerMinute < best.ItemsPerMinute ||
                    (machine.ItemsPerMinute == best.ItemsPerMinute && string.CompareOrdinal(machine.Id, best.Id) < 0))
                {
                    best = machine;
                }
            }

            return best == null ? string.Empty : best.DisplayName;
        }
    }

    /// <summary>
    /// [11강 OrderScheduler] 쌓인 고지서 중 "다음에 낼 고지서"를 고릅니다.
    /// 1. 우선순위 높은 것  2. 마감이 빠른 것  3. 금액이 큰 것  4. ID가 작은 것
    /// 첫 고지서를 임시 최선으로 두고 나머지와 하나씩 비교하는 선형 탐색 O(n)
    /// </summary>
    public sealed class BillScheduler
    {
        public int SelectNextBill(IReadOnlyList<Bill> bills)
        {
            if (bills == null || bills.Count == 0) return -1;

            Bill best = bills[0];
            for (int i = 1; i < bills.Count; i++)
            {
                Bill candidate = bills[i];
                bool better =
                    candidate.Priority > best.Priority ||
                    (candidate.Priority == best.Priority && candidate.Deadline < best.Deadline) ||
                    (candidate.Priority == best.Priority && candidate.Deadline == best.Deadline && candidate.Amount > best.Amount) ||
                    (candidate.Priority == best.Priority && candidate.Deadline == best.Deadline && candidate.Amount == best.Amount && candidate.Id < best.Id);

                if (better) best = candidate;
            }

            return best.Id;
        }
    }
}
