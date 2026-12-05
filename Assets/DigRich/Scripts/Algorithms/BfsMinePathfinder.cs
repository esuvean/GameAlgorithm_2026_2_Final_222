using System;
using System.Collections.Generic;

namespace DigRich
{
    /// <summary>격자 좌표 (4강 GridPosition 그대로). X = 열, Y = 깊이(0 = 지표)</summary>
    [Serializable]
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int X { get; }
        public int Y { get; }

        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(GridPosition other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X}, {Y})";
        public static bool operator ==(GridPosition left, GridPosition right) => left.Equals(right);
        public static bool operator !=(GridPosition left, GridPosition right) => !left.Equals(right);
    }

    /// <summary>길찾기 결과 (4강 PathSearchResult 그대로)</summary>
    public sealed class PathSearchResult
    {
        public IReadOnlyList<GridPosition> VisitedOrder { get; }
        public IReadOnlyList<GridPosition> Path { get; }
        public bool Found => Path.Count > 0;

        public PathSearchResult(List<GridPosition> visitedOrder, List<GridPosition> path)
        {
            VisitedOrder = visitedOrder ?? new List<GridPosition>();
            Path = path ?? new List<GridPosition>();
        }
    }

    public interface IMinePathfinder
    {
        PathSearchResult FindPath(int width, int height, GridPosition start, GridPosition goal,
            IReadOnlyCollection<GridPosition> blockedCells);
    }

    /// <summary>
    /// [4강 · 6강 · 8강 BFS] 교수님 BfsRescuePathfinder를 그대로 옮긴 일꾼 길찾기.
    /// 소방관이 불난 연구소에서 생존자를 찾아가듯, 일꾼이 판 굴(빈 칸)만 따라 목표 광석까지 갑니다.
    /// - Queue: 앞으로 확인할 칸
    /// - visited(HashSet): 같은 칸 반복 방문 방지
    /// - cameFrom(Dictionary): 목표에서 시작점까지 길을 되짚기
    /// </summary>
    public sealed class BfsMinePathfinder : IMinePathfinder
    {
        private static readonly GridPosition[] Directions =
        {
            new GridPosition(1, 0),
            new GridPosition(-1, 0),
            new GridPosition(0, 1),
            new GridPosition(0, -1)
        };

        public PathSearchResult FindPath(int width, int height, GridPosition start, GridPosition goal,
            IReadOnlyCollection<GridPosition> blockedCells)
        {
            Queue<GridPosition> frontier = new Queue<GridPosition>();
            HashSet<GridPosition> visited = new HashSet<GridPosition>();
            Dictionary<GridPosition, GridPosition> cameFrom = new Dictionary<GridPosition, GridPosition>();
            List<GridPosition> visitedOrder = new List<GridPosition>();
            HashSet<GridPosition> blocked = new HashSet<GridPosition>(blockedCells);

            frontier.Enqueue(start);
            visited.Add(start);

            while (frontier.Count > 0)
            {
                GridPosition current = frontier.Dequeue();
                visitedOrder.Add(current);

                if (current == goal) break;

                foreach (GridPosition direction in Directions)
                {
                    GridPosition next = new GridPosition(current.X + direction.X, current.Y + direction.Y);

                    if (!IsInside(next, width, height)) continue;
                    if (blocked.Contains(next) || visited.Contains(next)) continue;

                    visited.Add(next);
                    cameFrom[next] = current;
                    frontier.Enqueue(next);
                }
            }

            // 목표를 방문하지 못했다면 빈 경로
            if (!visited.Contains(goal))
            {
                return new PathSearchResult(visitedOrder, new List<GridPosition>());
            }

            List<GridPosition> path = new List<GridPosition>();
            GridPosition pathCell = goal;
            path.Add(pathCell);

            while (pathCell != start)
            {
                pathCell = cameFrom[pathCell];
                path.Add(pathCell);
            }

            path.Reverse();
            return new PathSearchResult(visitedOrder, path);
        }

        private static bool IsInside(GridPosition position, int width, int height)
        {
            return position.X >= 0 && position.X < width &&
                   position.Y >= 0 && position.Y < height;
        }
    }
}
