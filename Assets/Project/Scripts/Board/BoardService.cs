using System;
using System.Collections.Generic;
using R3;
using UnityEngine;

public class BoardService : IDisposable
{
    private readonly Dictionary<Vector2Int, TriangleCell> _cells = new();

    public Subject<Vector2Int> CellOccupied { get; } = new();
    public Subject<Vector2Int> CellFreed { get; } = new();
    public int TotalCells => _cells.Count;
    public int OccupiedCount { get; private set; }

    public void RegisterCell(Vector2Int coord, TriangleCell cell)
    {
        _cells[coord] = cell;
    }

    public TriangleCell GetCell(Vector2Int coord)
    {
        return _cells.TryGetValue(coord, out var c) ? c : null;
    }

    public bool HasCell(Vector2Int coord) => _cells.ContainsKey(coord);

    public void OccupyCell(TriangleCell cell)
    {
        cell.isOccupied = true;
        OccupiedCount++;
        foreach (var kvp in _cells)
        {
            if (kvp.Value == cell)
            {
                CellOccupied.OnNext(kvp.Key);
                break;
            }
        }
    }

    public void FreeCell(TriangleCell cell)
    {
        cell.isOccupied = false;
        OccupiedCount--;
        foreach (var kvp in _cells)
        {
            if (kvp.Value == cell)
            {
                CellFreed.OnNext(kvp.Key);
                break;
            }
        }
    }

    public bool IsBoardFull() => OccupiedCount >= TotalCells;

    public IReadOnlyDictionary<Vector2Int, TriangleCell> Cells => _cells;

    public void Dispose()
    {
        CellOccupied.Dispose();
        CellFreed.Dispose();
    }
}