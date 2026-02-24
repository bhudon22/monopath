# A* Pathfinder

A real-time A* pathfinding visualizer built with [MonoGame](https://monogame.net/) on Windows.

![A* Pathfinder screenshot](https://i.imgur.com/placeholder.png)

## Features

- **Interactive grid** — paint walls, place start/end markers, erase cells
- **Step-by-step visualization** — watch the open set (blue) and closed set (purple) expand in real time
- **Speed control** — slider from 1 to 1000 steps/second
- **Adjustable grid size** — 10×10 up to 60×60 cells
- **Reset** — clears run state while keeping your wall layout intact for re-testing
- **Resizable window** — drag from the bottom-right corner; grid scales to fit

## Controls

| Action | How |
|--------|-----|
| Place walls | Select **Wall**, left-click / drag on grid |
| Erase cells | Select **Erase**, left-click / drag on grid |
| Set start | Click **Start**, then click a cell |
| Set end | Click **End**, then click a cell |
| Run solver | Click **Run** |
| Stop solver | Click **Stop** |
| Reset run | Click **Reset** (keeps walls/markers) |
| Clear grid | Click **Clear** |
| Resize window | Drag bottom-right corner |

## Cell colours

| Colour | Meaning |
|--------|---------|
| Dark grey | Empty |
| Black | Wall |
| Green | Start |
| Red | End |
| Blue | Open set (candidates) |
| Purple | Closed set (evaluated) |
| Yellow | Final path |

## Algorithm

The solver uses **A\*** with:
- Euclidean distance heuristic
- Cardinal movement cost: 1
- Diagonal movement cost: √2
- Tie-breaking on lowest H (prefer nodes closer to goal)

## Requirements

- Windows 10/11
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download)

## Build & Run

```bash
dotnet build Monopath.sln
dotnet run --project App/App.csproj
```
