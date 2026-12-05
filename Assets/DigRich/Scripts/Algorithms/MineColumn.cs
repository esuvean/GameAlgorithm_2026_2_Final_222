using System.Collections.Generic;

namespace DigRich
{
    /// <summary>땅속 블록 하나 (스택에 쌓이는 데이터)</summary>
    public sealed class BlockData
    {
        public int OreId;
        public int Row;        // 몇 번째 깊이인지 (1 = 지표 바로 아래)
        public int MaxHp;
        public int Hp;
        public int Price;      // 깊이에 따라 오른 가격
        public GemData Gem;    // 보석 원석일 때만

        public BlockData(int oreId, int row, int hp, int price)
        {
            OreId = oreId;
            Row = row;
            MaxHp = hp;
            Hp = hp;
            Price = price;
        }
    }

    /// <summary>
    /// [2강 스택] 땅 한 줄(세로 열) = Stack.
    /// 교수님 WarehouseData의 "적재 공간은 나중에 올린 상자를 먼저 꺼내는 Stack(LIFO)"을 그대로 씁니다.
    /// - 깊은 블록부터 Push 해 두면, 맨 위(지표에 가까운) 블록이 Peek/Pop 됩니다.
    /// - 그래서 땅은 반드시 위에서부터 한 칸씩만 팔 수 있습니다.
    /// </summary>
    public sealed class MineColumn
    {
        private readonly Stack<BlockData> blocks = new Stack<BlockData>();

        public int Index { get; }
        public int DugCount { get; private set; }     // 지금까지 판 블록 수
        public int TopRow => DugCount + 1;            // 지금 맨 위 블록의 깊이
        public int Count => blocks.Count;
        public bool IsEmpty => blocks.Count == 0;

        /// <param name="topToBottom">위(얕은 곳)부터 아래(깊은 곳) 순서의 블록 목록</param>
        public MineColumn(int index, List<BlockData> topToBottom)
        {
            Index = index;
            // 깊은 블록을 먼저 Push → 얕은 블록이 스택의 맨 위
            for (int i = topToBottom.Count - 1; i >= 0; i--)
            {
                blocks.Push(topToBottom[i]);
            }
        }

        /// <summary>맨 위 블록 확인 (없으면 null)</summary>
        public BlockData Peek()
        {
            return blocks.Count > 0 ? blocks.Peek() : null;
        }

        /// <summary>맨 위 블록 꺼내기 = 한 칸 파기</summary>
        public BlockData Pop()
        {
            if (blocks.Count == 0) return null;
            DugCount++;
            return blocks.Pop();
        }

        /// <summary>화면에 그리기 위해 위에서부터 순서대로 복사본을 반환 (WarehouseData.GetIncomingItems 와 같은 방식)</summary>
        public BlockData[] GetItemsFromTop()
        {
            return blocks.ToArray();
        }
    }
}
