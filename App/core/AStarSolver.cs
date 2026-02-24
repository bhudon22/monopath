using System;
using System.Collections.Generic;
using System.Linq;

namespace Pathfinder.Core;

public enum StepResult { Running, PathFound, NoPath }

public class AStarSolver
{
    private readonly Node[,] _grid;
    private readonly Node _end;
    private readonly List<Node> _openSet = [];
    private readonly int _cols;
    private readonly int _rows;

    public int Iterations { get; private set; }
    public int OpenCount => _openSet.Count;

    public AStarSolver(Node[,] grid, Node start, Node end)
    {
        _grid = grid;
        _end = end;
        _cols = grid.GetLength(0);
        _rows = grid.GetLength(1);

        start.G = 0;
        start.H = Heuristic(start, end);
        start.State = CellState.Open;
        _openSet.Add(start);
    }

    // Processes one node from the open set. Call repeatedly to animate.
    public StepResult Step()
    {
        if (_openSet.Count == 0)
            return StepResult.NoPath;

        Iterations++;

        // Pick node with lowest F; break ties by lowest H (prefer nodes closer to goal)
        Node current = _openSet.MinBy(n => (n.F, n.H))!;
        _openSet.Remove(current);

        if (current == _end)
        {
            ReconstructPath(current);
            return StepResult.PathFound;
        }

        current.State = CellState.Closed;

        foreach (Node neighbor in GetNeighbors(current))
        {
            if (neighbor.IsWall || neighbor.State == CellState.Closed)
                continue;

            // Diagonal movement costs √2, cardinal costs 1
            double moveCost = (neighbor.X != current.X && neighbor.Y != current.Y)
                ? Math.Sqrt(2) : 1.0;

            double tentativeG = current.G + moveCost;

            if (tentativeG < neighbor.G)
            {
                neighbor.Parent = current;
                neighbor.G = tentativeG;
                neighbor.H = Heuristic(neighbor, _end);

                if (neighbor.State != CellState.Open)
                {
                    neighbor.State = CellState.Open;
                    _openSet.Add(neighbor);
                }
            }
        }

        return StepResult.Running;
    }

    private IEnumerable<Node> GetNeighbors(Node node)
    {
        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
            if (dx == 0 && dy == 0) continue;
            int nx = node.X + dx;
            int ny = node.Y + dy;
            if (nx >= 0 && nx < _cols && ny >= 0 && ny < _rows)
                yield return _grid[nx, ny];
        }
    }

    private void ReconstructPath(Node end)
    {
        // Walk Parent chain; skip Start and End so their colors are preserved
        Node? node = end.Parent;
        while (node?.Parent != null)
        {
            node.State = CellState.Path;
            node = node.Parent;
        }
    }

    // Euclidean distance — works well with diagonal movement
    private static double Heuristic(Node a, Node b)
        => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
}
