using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

[CreateAssetMenu(fileName = "CrystalData", menuName = "Crystal/Data")]
public class CrystalData : ScriptableObject
{
    [Serializable]
    public class PerAngleOffset
    {
        public int angle;
        public Vector3 offset;
    }

    public class Frame
    {
        public readonly List<Vector3> Offsets = new();
        public readonly List<bool> Orientations = new();
    }

    public TextAsset json;
    public float stepX = 0.2f;
    public float stepY = 0.35f;
    public List<PerAngleOffset> offsets = new()
    {
        new() { angle = 0 },
        new() { angle = 60 },
        new() { angle = 120 },
        new() { angle = 180 },
        new() { angle = 240 },
        new() { angle = 300 },
    };

    public static readonly int[] Angles = { 0, 60, 120, 180, 240, 300 };

    [NonSerialized] private Dictionary<int, Frame> _frames;
    [NonSerialized] private bool _dirty = true;

    public Dictionary<int, Frame> Frames
    {
        get
        {
            if (_dirty || _frames == null) Parse();
            return _frames;
        }
    }

    public bool HasFrame(int angle) => Frames.ContainsKey(angle);
    public Frame GetFrame(int angle) => Frames.TryGetValue(angle, out var f) ? f : null;

    public void Invalidate() => _dirty = true;
    private void OnValidate() => _dirty = true;
    private void OnEnable() => _dirty = true;

    private Vector3 GetOffset(int angle)
    {
        if (offsets == null) 
            return Vector3.zero;
        foreach (var o in offsets)
            if (o.angle == angle) return o.offset;
        return Vector3.zero;
    }

    private void Parse()
    {
        _frames = new Dictionary<int, Frame>();
        _dirty = false;

        if (json == null || string.IsNullOrEmpty(json.text)) 
            return;

        var raw = json.text;
        if (raw.Length > 0 && raw[0] == '\uFEFF') raw = raw.Substring(1);
        raw = raw.Trim();

        foreach (int angle in Angles)
        {
            var cells = ExtractCells(raw, "rotate_" + angle);
            if (cells.Count == 0) 
                continue;

            var frame = new Frame();
            float ax = cells[0].x * stepX;
            float ay = -cells[0].y * stepY;
            var vis = GetOffset(angle);

            foreach (var c in cells)
            {
                frame.Offsets.Add(new Vector3(c.x * stepX - ax, -c.y * stepY - ay, 0f) + vis);
                frame.Orientations.Add((c.x + c.y) % 2 == 0);
            }
            _frames[angle] = frame;
        }
    }

    private static List<Vector2Int> ExtractCells(string text, string key)
    {
        var result = new List<Vector2Int>();

        int idx = text.IndexOf(key, StringComparison.Ordinal);
        if (idx < 0) 
            return result;

        int limit = Mathf.Min(idx + key.Length + 20, text.Length);
        int arrStart = -1;
        for (int i = idx + key.Length; i < limit; i++)
            if (text[i] == '[') { arrStart = i; break; }
        
        if (arrStart < 0) 
            return result;

        int depth = 0, arrEnd = -1;
        for (int i = arrStart; i < text.Length; i++)
        {
            if (text[i] == '[') 
                depth++;
            else if (text[i] == ']')
            {
                depth--;
                if (depth == 0)
                    arrEnd = i; break;
            }
        }
        if (arrEnd < 0) return result;

        var body = text.Substring(arrStart, arrEnd - arrStart + 1);
        var objs = Regex.Matches(body, @"\{[^}]*\}");

        foreach (Match m in objs)
        {
            var mx = Regex.Match(m.Value, @"""x""\s*:\s*(-?\d+)");
            var my = Regex.Match(m.Value, @"""y""\s*:\s*(-?\d+)");
            if (mx.Success && my.Success)
            {
                result.Add(new Vector2Int(
                    int.Parse(mx.Groups[1].Value),
                    int.Parse(my.Groups[1].Value)));
            }
        }
        return result;
    }
}