using System.Collections.Generic;
using UnityEngine;

namespace DigRich
{
    /// <summary>
    /// 자동으로 땅을 파는 일꾼.
    /// 1) 쉬는 중: 게임에 "어느 열을 팔까?"를 물어봄 (10강 TargetSelector)
    /// 2) 이동 중: BFS로 찾은 길(4강)을 한 칸씩 걸어감
    /// 3) 채굴 중: 맨 위 블록을 일정 시간마다 때림
    /// </summary>
    public sealed class Worker : MonoBehaviour
    {
        private enum State
        {
            Idle,
            Moving,
            Mining
        }

        public string CrewName;
        public CrewRace Race;
        public CrewJob Job;
        public int Wage;
        public float BasePower = 1f;
        public float MoveSpeed = 2.5f;      // 초당 칸 수
        public float HitInterval = 0.8f;

        public GridPosition Cell { get; private set; }
        public int TargetColumn { get; private set; } = -1;

        private DigRichGame game;
        private State state = State.Idle;
        private readonly List<GridPosition> path = new List<GridPosition>();
        private int pathIndex;
        private float hitTimer;
        private float thinkTimer;
        private Transform body;

        public void Init(DigRichGame owner, GridPosition startCell, Transform bodyTransform)
        {
            game = owner;
            Cell = startCell;
            body = bodyTransform;
            transform.position = game.WorkerWorldPos(Cell);
            thinkTimer = Random.Range(0f, 0.4f);
        }

        /// <summary>BFS 결과 경로를 받아 이동을 시작합니다.</summary>
        public void StartPath(IReadOnlyList<GridPosition> newPath, int column)
        {
            path.Clear();
            path.AddRange(newPath);
            pathIndex = 1;                  // 0번은 지금 서 있는 칸
            TargetColumn = column;
            state = path.Count > 1 ? State.Moving : State.Mining;
            hitTimer = HitInterval * 0.5f;
        }

        public void StopWork()
        {
            TargetColumn = -1;
            state = State.Idle;
            thinkTimer = 0.3f;
        }

        private void Update()
        {
            if (game == null || !game.IsRunning) return;
            float dt = Time.deltaTime;

            switch (state)
            {
                case State.Idle:
                    thinkTimer -= dt;
                    if (thinkTimer <= 0f)
                    {
                        thinkTimer = 0.6f;
                        game.AssignWorkerTarget(this);
                    }
                    break;

                case State.Moving:
                    UpdateMoving(dt);
                    break;

                case State.Mining:
                    UpdateMining(dt);
                    break;
            }

            // 걸을 때 통통 튀는 모습
            if (body != null)
            {
                float bob = state == State.Moving ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.08f : 0f;
                body.localPosition = new Vector3(0f, bob, 0f);
            }
        }

        private void UpdateMoving(float dt)
        {
            if (pathIndex >= path.Count)
            {
                state = State.Mining;
                return;
            }

            GridPosition next = path[pathIndex];
            if (!game.IsOpenCell(next))
            {
                StopWork();     // 길이 막혔으면 다시 생각
                return;
            }

            Vector3 target = game.WorkerWorldPos(next);
            float speed = MoveSpeed * game.Synergy.MoveSpeedMultiplier;
            transform.position = Vector3.MoveTowards(transform.position, target, speed * dt);

            if ((transform.position - target).sqrMagnitude < 0.0004f)
            {
                Cell = next;
                pathIndex++;
                if (pathIndex >= path.Count) state = State.Mining;
            }
        }

        private void UpdateMining(float dt)
        {
            // 서 있는 칸이 목표 열의 "맨 위 블록 바로 위" 인지 확인
            if (!game.IsStandingAboveTop(Cell, TargetColumn))
            {
                StopWork();
                return;
            }

            hitTimer -= dt;
            if (hitTimer > 0f) return;

            hitTimer = HitInterval;
            if (body != null) body.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            bool broke = game.WorkerHit(this, TargetColumn);
            if (broke) StopWork();      // 한 칸 부쉈으면 다음 목표를 다시 고름
        }
    }
}
