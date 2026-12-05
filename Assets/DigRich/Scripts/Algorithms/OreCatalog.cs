using System.Collections.Generic;
using UnityEngine;

namespace DigRich
{
    /// <summary>블록 종류</summary>
    public enum BlockKind
    {
        Dirt,   // 흙: 캐면 바로 돈
        Stone,  // 돌: 캐면 바로 돈
        Ore,    // 광석: 광차(Queue)에 실려 창고로
        Gem,    // 보석: 보석함으로
        Tnt,    // 폭약: 캐면 연쇄 폭발
        Chest   // 보물상자: 랜덤 보상
    }

    /// <summary>광물 한 종류의 정보 (3강 ParcelProductInfo 역할)</summary>
    public sealed class OreInfo
    {
        public int Id { get; }
        public string Name { get; }
        public BlockKind Kind { get; }
        public int Price { get; }      // 기본 가격
        public int Hp { get; }         // 기본 단단함 (곡괭이로 몇 번 쳐야 하는지)
        public int MinRow { get; }     // 이 깊이부터 나옴
        public int Weight { get; }     // 나올 확률 가중치
        public Color Color { get; }

        public OreInfo(int id, string name, BlockKind kind, int price, int hp, int minRow, int weight, Color color)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Price = price;
            Hp = hp;
            MinRow = minRow;
            Weight = weight;
            Color = color;
        }
    }

    /// <summary>
    /// [3강 Dictionary &amp; Hash] 교수님 ProductCatalog 구조를 그대로 사용한 광물 도감.
    /// - Key(int 광물 ID) → Value(OreInfo)
    /// - 이름으로도 찾을 수 있게 Dictionary를 하나 더 둡니다. (제작법이 이름을 쓰기 때문)
    /// </summary>
    public sealed class OreCatalog
    {
        public const int Dirt = 1;
        public const int Stone = 2;
        public const int DeepStone = 3;
        public const int MagmaRock = 4;
        public const int CoreRock = 5;
        public const int Coal = 10;
        public const int Copper = 11;
        public const int Iron = 12;
        public const int Silver = 13;
        public const int Gold = 14;
        public const int GemRock = 20;
        public const int Tnt = 30;
        public const int Chest = 40;

        private readonly Dictionary<int, OreInfo> ores = new Dictionary<int, OreInfo>();      // ID → 정보
        private readonly Dictionary<string, int> nameToId = new Dictionary<string, int>();    // 이름 → ID

        public int Count => ores.Count;

        public void Initialize()
        {
            ores.Clear();
            nameToId.Clear();

            //        ID         이름        종류              가격  단단함 시작깊이 가중치  색
            Register(new OreInfo(Dirt,      "흙",       BlockKind.Dirt,   2,    1,  1,  0, new Color32(132, 92, 58, 255)));
            Register(new OreInfo(Stone,     "돌",       BlockKind.Stone,  4,    3,  8,  0, new Color32(118, 116, 122, 255)));
            Register(new OreInfo(DeepStone, "심층암",   BlockKind.Stone, 10,    9, 35,  0, new Color32(70, 66, 84, 255)));
            Register(new OreInfo(MagmaRock, "용암석",   BlockKind.Stone, 20,   16, 60,  0, new Color32(120, 44, 30, 255)));
            Register(new OreInfo(CoreRock,  "핵석",     BlockKind.Stone, 40,   25, 100, 0, new Color32(60, 40, 90, 255)));
            Register(new OreInfo(Coal,      "석탄",     BlockKind.Ore,   15,    3,  2, 30, new Color32(34, 34, 38, 255)));
            Register(new OreInfo(Copper,    "구리",     BlockKind.Ore,   35,    5,  6, 24, new Color32(214, 118, 62, 255)));
            Register(new OreInfo(Iron,      "철",       BlockKind.Ore,   80,    8, 14, 18, new Color32(206, 186, 172, 255)));
            Register(new OreInfo(Silver,    "은",       BlockKind.Ore,  200,   12, 26, 11, new Color32(220, 232, 244, 255)));
            Register(new OreInfo(Gold,      "금",       BlockKind.Ore,  500,   18, 40,  8, new Color32(255, 204, 40, 255)));
            Register(new OreInfo(GemRock,   "보석 원석", BlockKind.Gem,    0,   10, 18,  5, new Color32(200, 80, 220, 255)));
            Register(new OreInfo(Tnt,       "TNT",      BlockKind.Tnt,    0,    1,  5,  4, new Color32(222, 40, 40, 255)));
            Register(new OreInfo(Chest,     "보물상자", BlockKind.Chest,  0,    4,  3,  3, new Color32(150, 96, 40, 255)));
        }

        /// <summary>중복 Key는 false를 반환하고 새 광물만 등록합니다. (3강 TODO 05)</summary>
        public bool Register(OreInfo info)
        {
            if (info == null || ores.ContainsKey(info.Id))
                return false;

            ores.Add(info.Id, info);
            nameToId[info.Name] = info.Id;
            return true;
        }

        public bool Contains(int id) => ores.ContainsKey(id);

        /// <summary>TryGetValue로 안전하게 조회합니다. (3강 TODO 07)</summary>
        public bool TryFind(int id, out OreInfo info) => ores.TryGetValue(id, out info);

        public OreInfo Get(int id) => ores.TryGetValue(id, out OreInfo info) ? info : null;

        public bool TryFindByName(string name, out OreInfo info)
        {
            info = null;
            return nameToId.TryGetValue(name, out int id) && ores.TryGetValue(id, out info);
        }

        public IEnumerable<OreInfo> All => ores.Values;

        /// <summary>
        /// 깊이에 맞는 블록을 하나 고릅니다.
        /// 바탕(흙/돌/심층암) 위에 광석·보석·TNT가 가중치 확률로 섞입니다.
        /// </summary>
        public int PickBlockForRow(int row, System.Random random)
        {
            // 1) 광석이 나올 확률 (깊을수록 조금씩 증가)
            float oreChance = Mathf.Clamp(0.16f + row * 0.004f, 0.16f, 0.42f);
            if (random.NextDouble() < oreChance)
            {
                int totalWeight = 0;
                foreach (OreInfo info in ores.Values)
                {
                    if (info.Weight > 0 && row >= info.MinRow) totalWeight += info.Weight;
                }

                int roll = random.Next(totalWeight);
                foreach (OreInfo info in ores.Values)
                {
                    if (info.Weight <= 0 || row < info.MinRow) continue;
                    roll -= info.Weight;
                    if (roll < 0) return info.Id;
                }
            }

            // 2) 바탕 블록
            if (row < 8) return Dirt;
            if (row < 35) return Stone;
            if (row < 60) return DeepStone;
            if (row < 100) return MagmaRock;
            return CoreRock;
        }
    }
}
