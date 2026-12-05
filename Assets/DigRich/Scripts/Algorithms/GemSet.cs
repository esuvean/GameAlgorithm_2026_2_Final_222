using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DigRich
{
    /// <summary>보석 빛깔 (포커의 무늬 = Suit 역할)</summary>
    public enum GemColor
    {
        Ruby,
        Sapphire,
        Emerald,
        Topaz
    }

    /// <summary>보석 한 개 (9강 CardData 역할). Grade 2~14 = 카드 숫자 역할</summary>
    public sealed class GemData
    {
        private static int nextId = 1;

        public int Id { get; }
        public GemColor Color { get; }
        public int Grade { get; }
        public int ChipValue => Grade;

        public GemData(GemColor color, int grade)
        {
            Id = nextId++;
            Color = color;
            Grade = grade;
        }

        public static string ColorName(GemColor color)
        {
            switch (color)
            {
                case GemColor.Ruby: return "루비";
                case GemColor.Sapphire: return "사파이어";
                case GemColor.Emerald: return "에메랄드";
                default: return "토파즈";
            }
        }

        public static UnityEngine.Color ToUnityColor(GemColor color)
        {
            switch (color)
            {
                case GemColor.Ruby: return new Color32(232, 40, 70, 255);
                case GemColor.Sapphire: return new Color32(40, 110, 240, 255);
                case GemColor.Emerald: return new Color32(30, 200, 110, 255);
                default: return new Color32(255, 190, 40, 255);
            }
        }

        public string DisplayName => ColorName(Color) + " " + Grade + "등급";
    }

    /// <summary>보석 세트 족보 (9강 HandRank 역할)</summary>
    public enum GemSetRank
    {
        Single,      // 낱개 (HighCard)
        Pair,        // 쌍둥이 (Pair)
        TwoPair,     // 두 쌍 (TwoPair)
        Triple,      // 세쌍둥이 (ThreeOfAKind)
        Straight,    // 계단 (Straight)
        SameColor,   // 한 빛깔 (Flush)
        FullHouse,   // 보석 가족 (FullHouse)
        Four,        // 네쌍둥이 (FourOfAKind)
        Crown        // 왕관 (StraightFlush)
    }

    /// <summary>판정 결과 (9강 PokerHandResult 역할)</summary>
    public sealed class GemSetResult
    {
        public GemSetRank Rank;
        public int BaseChips;
        public int GemChips;
        public int Multiplier;
        public List<GemData> Gems = new List<GemData>();

        public int Score => (BaseChips + GemChips) * Multiplier;

        public static string RankName(GemSetRank rank)
        {
            switch (rank)
            {
                case GemSetRank.Crown: return "왕관";
                case GemSetRank.Four: return "네쌍둥이";
                case GemSetRank.FullHouse: return "보석 가족";
                case GemSetRank.SameColor: return "한 빛깔";
                case GemSetRank.Straight: return "계단";
                case GemSetRank.Triple: return "세쌍둥이";
                case GemSetRank.TwoPair: return "두 쌍";
                case GemSetRank.Pair: return "쌍둥이";
                default: return "낱개";
            }
        }
    }

    /// <summary>
    /// [9강 포커 핸드 검사] 교수님 PokerHandEvaluator와 같은 순서로 판정합니다.
    /// 1) Dictionary로 등급별 개수 세기  2) 한 빛깔(Flush) 검사  3) 계단(Straight) 검사
    /// 4) 강한 족보부터 순서대로 판정  5) 족보별 기본 칩·배율 연결
    /// </summary>
    public sealed class GemSetEvaluator
    {
        public GemSetResult Evaluate(IReadOnlyList<GemData> gems)
        {
            List<GemData> safeGems = gems == null ? new List<GemData>() : gems.ToList();

            Dictionary<int, int> gradeCounts = BuildGradeCounts(safeGems);
            bool isSameColor = IsSameColor(safeGems);
            bool isStraight = IsStraight(safeGems);
            int maxSameGrade = gradeCounts.Count == 0 ? 0 : gradeCounts.Values.Max();
            int pairCount = gradeCounts.Values.Count(value => value == 2);

            GemSetRank rank = DetermineRank(safeGems.Count, isSameColor, isStraight, maxSameGrade, pairCount);
            int gemChips = safeGems.Sum(gem => gem.ChipValue);
            GetBaseScore(rank, out int baseChips, out int multiplier);

            return new GemSetResult
            {
                Rank = rank,
                BaseChips = baseChips,
                GemChips = gemChips,
                Multiplier = multiplier,
                Gems = safeGems
            };
        }

        private Dictionary<int, int> BuildGradeCounts(List<GemData> gems)
        {
            Dictionary<int, int> counts = new Dictionary<int, int>();
            foreach (GemData gem in gems)
            {
                if (counts.ContainsKey(gem.Grade)) counts[gem.Grade]++;
                else counts.Add(gem.Grade, 1);
            }
            return counts;
        }

        private bool IsSameColor(List<GemData> gems)
        {
            if (gems.Count != 5) return false;
            GemColor color = gems[0].Color;
            return gems.All(gem => gem.Color == color);
        }

        private bool IsStraight(List<GemData> gems)
        {
            if (gems.Count != 5) return false;
            List<int> grades = gems.Select(gem => gem.Grade).Distinct().OrderBy(grade => grade).ToList();
            if (grades.Count != 5) return false;
            if (grades.SequenceEqual(new[] { 2, 3, 4, 5, 14 })) return true;   // A-2-3-4-5 처리
            for (int i = 0; i < grades.Count; i++)
            {
                if (grades[i] != grades[0] + i) return false;
            }
            return true;
        }

        private GemSetRank DetermineRank(int count, bool sameColor, bool straight, int maxSame, int pairs)
        {
            if (count == 5 && straight && sameColor) return GemSetRank.Crown;
            if (maxSame == 4) return GemSetRank.Four;
            if (count == 5 && maxSame == 3 && pairs == 1) return GemSetRank.FullHouse;
            if (count == 5 && sameColor) return GemSetRank.SameColor;
            if (count == 5 && straight) return GemSetRank.Straight;
            if (maxSame == 3) return GemSetRank.Triple;
            if (pairs >= 2) return GemSetRank.TwoPair;
            if (pairs == 1) return GemSetRank.Pair;
            return GemSetRank.Single;
        }

        private void GetBaseScore(GemSetRank rank, out int chips, out int multiplier)
        {
            (chips, multiplier) = rank switch
            {
                GemSetRank.Crown => (100, 8),
                GemSetRank.Four => (60, 7),
                GemSetRank.FullHouse => (40, 4),
                GemSetRank.SameColor => (35, 4),
                GemSetRank.Straight => (30, 4),
                GemSetRank.Triple => (30, 3),
                GemSetRank.TwoPair => (20, 2),
                GemSetRank.Pair => (10, 2),
                _ => (5, 1)
            };
        }
    }

    /// <summary>
    /// [7강 백트래킹 + 9강 BestHandAdvisor] 보석함에서 1~5개 조합을 전부 시도해 가장 비싼 세트를 찾습니다.
    /// 선택 → 재귀 → 되돌리기(선택 취소) 순서가 교수님 Search 함수와 같습니다.
    /// </summary>
    public sealed class GemBestSetAdvisor
    {
        private readonly GemSetEvaluator evaluator;

        public int SearchedCount { get; private set; }   // 확인한 조합 수 (PPT 설명용)

        public GemBestSetAdvisor(GemSetEvaluator evaluator)
        {
            this.evaluator = evaluator;
        }

        public GemSetResult FindBest(IReadOnlyList<GemData> pouch)
        {
            GemSetResult best = new GemSetResult();
            SearchedCount = 0;

            if (pouch == null || pouch.Count == 0) return best;

            List<GemData> selected = new List<GemData>();
            Search(pouch, 0, 5, selected, ref best);
            return best;
        }

        private void Search(IReadOnlyList<GemData> pouch, int start, int maxCount, List<GemData> selected, ref GemSetResult best)
        {
            // 현재 고른 보석이 있으면 점수 평가
            if (selected.Count > 0)
            {
                SearchedCount++;
                GemSetResult result = evaluator.Evaluate(selected);
                if (result.Score > best.Score) best = result;
            }

            // 5개를 골랐으면 더 깊이 가지 않음
            if (selected.Count == maxCount) return;

            for (int i = start; i < pouch.Count; i++)
            {
                selected.Add(pouch[i]);                          // 선택
                Search(pouch, i + 1, maxCount, selected, ref best); // 다음 인덱스부터 재귀
                selected.RemoveAt(selected.Count - 1);           // 되돌리기
            }
        }
    }
}
