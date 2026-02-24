namespace Pathfinder.Core;

public enum CellState
{
    Empty,
    Wall,
    Start,
    End,
    Open,    // in the open set (candidates to explore)
    Closed,  // already evaluated
    Path     // part of the final reconstructed path
}
