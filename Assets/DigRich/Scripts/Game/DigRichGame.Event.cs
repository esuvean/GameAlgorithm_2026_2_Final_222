using System.Collections.Generic;
using UnityEngine;

namespace DigRich
{
    /// <summary>
    /// 이벤트 「광맥 러시」
    /// · 갑자기 갱도 양쪽 벽에 광석 씨앗이 생기고, 4강 감염 확산처럼 Queue를 따라 이웃 칸으로 번집니다.
    /// · 광석 칸을 클릭하면 6강 BFS로 "같은 광석으로 이어진 칸"을 전부 찾아 한 번에 캡니다. 많이 이어질수록 보너스!
    /// · 일꾼은 10강 TargetSelector로 "작은 광맥부터" 골라서 도와줍니다. (큰 광맥은 플레이어 몫)
    /// </summary>
    public sealed partial class DigRichGame
    {
        private const int VeinWidth = 6;          // 왼쪽 벽 3칸 + 오른쪽 벽 3칸
        private const int VeinHeight = 3;
        private const int VeinSplit = 3;
        private const float EventDuration = 12f;
        private const float SpreadInterval = 0.45f;
        private const int MaxVeinCells = 14;

        private float eventTimer;
        private float nextEventTime = 40f;
        private float spreadTimer;
        private int eventOreId;
        private int eventMined;
        private long eventEarned;
        private readonly System.Random eventRandom = new System.Random();

        public bool EventActive => eventTimer > 0f;
        private float EventTimeLeft => Mathf.Max(0f, eventTimer);

        private void InitializeEvent()
        {
            vein.Initialize(VeinWidth, VeinHeight, VeinSplit);
        }

        private void UpdateEvent(float dt)
        {
            if (!EventActive)
            {
                if (gameTime >= nextEventTime) StartVeinRush();
                return;
            }

            eventTimer -= dt;
            spreadTimer -= dt;
            if (spreadTimer <= 0f)
            {
                spreadTimer = SpreadInterval;
                int cell = vein.SpreadStep(eventRandom, MaxVeinCells);   // 4강: 확산 한 단계
                if (cell >= 0)
                {
                    RefreshVeinTile(cell, true);
                    sound.Play(sound.Ore, 0.25f);
                }
            }

            if (eventTimer <= 0f) EndVeinRush();
        }

        private void StartVeinRush()
        {
            vein.Clear();
            eventOreId = PickEventOre();
            eventMined = 0;
            eventEarned = 0;
            eventTimer = EventDuration;
            spreadTimer = SpreadInterval;

            int seeds = maxDepth >= 20 ? 3 : 2;
            int guard = 0;
            while (seeds > 0 && guard++ < 50)
            {
                if (vein.Seed(eventRandom.Next(vein.CellCount), eventOreId)) seeds--;
            }

            RefreshAllVeinTiles();
            OreInfo info = catalog.Get(eventOreId);
            ShowBanner("광맥 러시!", info.Name + " 광맥이 벽에서 번지고 있어요! 이어진 광석을 클릭", UIKit.Gold);
            sound.Play(sound.Fever, 0.7f, 0f);
            Shake(0.2f, 0.08f);
        }

        /// <summary>깊이에 따라 나오는 광석 (깊을수록 비싼 광석)</summary>
        private int PickEventOre()
        {
            int[] candidates = { OreCatalog.Copper, OreCatalog.Iron, OreCatalog.Silver, OreCatalog.Gold };
            List<int> allowed = new List<int>();
            foreach (int id in candidates)
            {
                OreInfo info = catalog.Get(id);
                if (info.MinRow <= maxDepth + 8) allowed.Add(id);
            }
            if (allowed.Count == 0) return OreCatalog.Coal;

            // 가장 깊은 광석이 나올 확률을 조금 더 높게
            if (allowed.Count > 1 && eventRandom.NextDouble() < 0.5) return allowed[allowed.Count - 1];
            return allowed[eventRandom.Next(allowed.Count)];
        }

        private void EndVeinRush()
        {
            eventTimer = 0f;
            vein.Clear();
            RefreshAllVeinTiles();
            nextEventTime = gameTime + Random.Range(45f, 65f);

            if (eventMined > 0) ShowBanner("광맥 러시 끝!", "광석 " + eventMined + "개 · +" + Format(eventEarned), UIKit.Green);
            else AddLog("광맥이 사라졌어요...");
        }

        /// <summary>벽 광석 클릭 → 6강 BFS로 이어진 칸 전부 채굴</summary>
        private void ClickVein(int cell)
        {
            int oreId = vein.OreAt(cell);
            if (!EventActive || oreId == 0)
            {
                sound.Play(sound.Hit, 0.4f, 0.2f);
                return;
            }

            List<int> cluster = vein.CollectCluster(cell);
            int n = cluster.Count;
            OreInfo info = catalog.Get(oreId);
            float bonus = 1f + 0.25f * (n - 1);
            long baseAmount = (long)(OreSellPrice(info) * n * bonus);

            foreach (int c in cluster)
            {
                vein.Remove(c);
                RefreshVeinTile(c, false);
                SpawnDebris(VeinTilePos(c), info.Color, 5);
            }

            Vector3 pos = VeinTilePos(cell);
            long got = Earn(baseAmount, pos, true, true);
            eventMined += n;
            eventEarned += got;

            ShowWorldText(pos + new Vector3(0f, 0.9f, 0f), n + "칸 연결!  ×" + bonus.ToString("0.00"), Color.Lerp(info.Color, Color.white, 0.4f), 34 + Mathf.Min(n, 8) * 2, 1.1f);
            sound.Play(n >= 5 ? sound.Chest : sound.Ore, 0.9f, 0f);
            Shake(0.08f + 0.015f * n, 0.06f + 0.01f * n);

            if (vein.OreCellCount == 0 && n >= 3)
            {
                ShowBanner("광맥 싹쓸이!", n + "칸을 한 번에!", UIKit.Gold);
            }
        }

        /// <summary>[10강 TargetSelector] 일꾼이 캘 벽 광석 고르기 — 작은 광맥(이어진 칸 수가 적은 것)부터</summary>
        private bool WorkerMineVein(Worker worker)
        {
            if (vein.OreCellCount == 0) return false;

            List<ColumnCandidate> candidates = new List<ColumnCandidate>();
            for (int cell = 0; cell < vein.CellCount; cell++)
            {
                int oreId = vein.OreAt(cell);
                if (oreId == 0) continue;
                int clusterSize = vein.CollectCluster(cell).Count;
                candidates.Add(new ColumnCandidate(cell, OreSellPrice(catalog.Get(oreId)), 0, clusterSize, true));
            }

            int target = targetSelector.SelectTarget(candidates);
            if (target < 0) return false;

            OreInfo info = catalog.Get(vein.OreAt(target));
            vein.Remove(target);
            RefreshVeinTile(target, false);
            Vector3 pos = VeinTilePos(target);
            SpawnDebris(pos, info.Color, 3);
            long got = Earn(OreSellPrice(info), pos, true, false);
            eventMined++;
            eventEarned += got;
            HelperPoke();
            return true;
        }
    }
}
