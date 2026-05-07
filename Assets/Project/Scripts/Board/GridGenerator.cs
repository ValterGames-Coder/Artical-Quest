using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;

[Serializable]
public class TriCellData
{
    public int x;
    public int y;
}

[Serializable]
public class TriShapeData
{
    public List<TriCellData> cells;
}

public class GridGenerator : MonoBehaviour
{
    [SerializeField] private TextAsset jsonFile;
    [SerializeField] private float stepX = 0.2f;
    [SerializeField] private float stepY = 0.35f;
    [SerializeField] private TriangleCell prefabDown;
    [SerializeField] private TriangleCell prefabUp;

    private BoardService _board;

    [Inject]
    public void Construct(BoardService board)
    {
        _board = board;
    }

    private void Start() => Generate();

    private void Generate()
    {
        if (jsonFile == null) 
            return;

        var shape = JsonUtility.FromJson<TriShapeData>(jsonFile.text);
        var container = new GameObject("Board").transform;
        container.SetParent(transform);

        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        foreach (var cell in shape.cells)
        {
            bool down = (cell.x + cell.y) % 2 == 0;
            float px = cell.x * stepX;
            float py = -cell.y * stepY;

            minX = Mathf.Min(minX, px);
            maxX = Mathf.Max(maxX, px);
            minY = Mathf.Min(minY, py);
            maxY = Mathf.Max(maxY, py);

            var prefab = down ? prefabDown : prefabUp;
            var inst = Instantiate(prefab, new Vector3(px, py, 0f), Quaternion.identity, container);
            inst.gameObject.name = $"Cell_{cell.x}_{cell.y}";

            var coord = new Vector2Int(cell.x, cell.y);
            _board.RegisterCell(coord, inst);
        }

        foreach (var kvp in _board.Cells)
        {
            var pos = kvp.Key;
            bool down = (pos.x + pos.y) % 2 == 0;

            bool left = _board.HasCell(new Vector2Int(pos.x - 1, pos.y));
            bool right = _board.HasCell(new Vector2Int(pos.x + 1, pos.y));
            bool horiz = _board.HasCell(down
                ? new Vector2Int(pos.x, pos.y - 1)
                : new Vector2Int(pos.x, pos.y + 1));

            kvp.Value.UpdateBorders(horiz, left, right);
        }

        float cx = (minX + maxX) / 2f + stepX;
        float cy = (minY + maxY) / 2f - stepY / 2f;
        container.position = new Vector3(-cx, -cy, 0f);
    }
}