using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class CrystalDebugger : MonoBehaviour
{
    public CrystalData data;
    public int currentAngle = 0;
    public float gizmoRadius = 0.04f;

    [HideInInspector] public bool showAllAngles = false;

    public List<Vector3> GetPointPositions(int angle)
    {
        var result = new List<Vector3>();
        if (data == null) return result;

        var frame = data.GetFrame(angle);
        if (frame == null) return result;

        var center = transform.position;
        foreach (var offset in frame.Offsets)
            result.Add(center + offset);

        return result;
    }

    private void OnDrawGizmos()
    {
        if (data == null) return;

        if (showAllAngles)
        {
            Color[] colors = {
                Color.green, Color.cyan, Color.yellow,
                Color.magenta, new Color(1f, 0.5f, 0f), Color.red
            };

            for (int i = 0; i < CrystalData.Angles.Length; i++)
            {
                int angle = CrystalData.Angles[i];
                var frame = data.GetFrame(angle);
                if (frame == null) continue;

                Gizmos.color = colors[i % colors.Length];
                var center = transform.position;
                foreach (var offset in frame.Offsets)
                    Gizmos.DrawSphere(center + offset, gizmoRadius);
            }
        }
        else
        {
            var frame = data.GetFrame(currentAngle);
            if (frame == null) return;

            var center = transform.position;
            for (int i = 0; i < frame.Offsets.Count; i++)
            {
                bool isDown = frame.Orientations[i];
                Gizmos.color = isDown ? Color.green : Color.cyan;
                Gizmos.DrawSphere(center + frame.Offsets[i], gizmoRadius);

                // draw triangle direction
                var pos = center + frame.Offsets[i];
                var tip = pos + (isDown ? Vector3.down : Vector3.up) * 0.06f;
                Gizmos.DrawLine(pos, tip);
            }
        }
    }
}