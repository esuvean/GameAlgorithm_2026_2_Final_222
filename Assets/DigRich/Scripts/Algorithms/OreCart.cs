using System.Collections.Generic;

namespace DigRich
{
    /// <summary>
    /// [2강 큐] 광차 = Queue(FIFO).
    /// 교수님 WarehouseData의 Incoming/Outgoing Queue처럼 먼저 캔 광석이 먼저 창고에 도착합니다.
    /// 광차 속도(초당 운반 개수)보다 많이 캐면 대기열이 길어지고, 이것이 "병목"이 됩니다.
    /// </summary>
    public sealed class OreCart
    {
        private readonly Queue<int> waiting = new Queue<int>();
        private float timer;

        public float ItemsPerSecond { get; set; } = 1.2f;
        public int WaitingCount => waiting.Count;

        /// <summary>캔 광석을 광차 대기열 맨 뒤에 싣습니다. (Enqueue)</summary>
        public void Load(int oreId)
        {
            waiting.Enqueue(oreId);
        }

        /// <summary>다음에 도착할 광석 확인 (Peek)</summary>
        public bool TryPeek(out int oreId)
        {
            oreId = 0;
            if (waiting.Count == 0) return false;
            oreId = waiting.Peek();
            return true;
        }

        /// <summary>시간이 충분히 지났으면 맨 앞 광석 하나를 창고에 내립니다. (Dequeue)</summary>
        public bool TryUnload(float deltaTime, out int oreId)
        {
            oreId = 0;
            if (waiting.Count == 0)
            {
                timer = 0f;
                return false;
            }

            timer += deltaTime;
            float interval = 1f / ItemsPerSecond;
            if (timer < interval) return false;

            timer -= interval;
            oreId = waiting.Dequeue();
            return true;
        }

        public int[] GetWaitingItems() => waiting.ToArray();
    }
}
