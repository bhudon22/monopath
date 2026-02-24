namespace Pathfinder.Core;

public class Node
{
    public int X { get; }
    public int Y { get; }

    public double G { get; set; } = double.MaxValue; // cost from start
    public double H { get; set; } = 0;               // heuristic estimate to end
    public double F => G + H;

    public Node? Parent { get; set; }
    public CellState State { get; set; } = CellState.Empty;

    public bool IsWall => State == CellState.Wall;

    public Node(int x, int y)
    {
        X = x;
        Y = y;
    }

    public void Reset()
    {
        G = double.MaxValue;
        H = 0;
        Parent = null;
        if (State is CellState.Open or CellState.Closed or CellState.Path)
            State = CellState.Empty;
    }
}
