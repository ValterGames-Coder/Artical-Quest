#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CrystalDebugger))]
public class CrystalDebuggerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var dbg = (CrystalDebugger)target;

        dbg.data = (CrystalData)EditorGUILayout.ObjectField("Data", dbg.data, typeof(CrystalData), false);
        if (dbg.data == null)
        {
            EditorGUILayout.HelpBox("Assign a CrystalDataSO to begin.", MessageType.Info);
            return;
        }

        // diagnostics
        EditorGUILayout.Space(4);
        if (dbg.data.json == null)
        {
            EditorGUILayout.HelpBox(
                "JSON is not assigned in the SO.\n" +
                "Select the SO asset and drag a TextAsset into the 'Json' field.",
                MessageType.Error);
            if (GUILayout.Button("Select SO in Project"))
                Selection.activeObject = dbg.data;
            return;
        }

        int frameCount = dbg.data.Frames.Count;
        if (frameCount == 0)
        {
            string preview = dbg.data.json.text;
            if (preview.Length > 300) preview = preview.Substring(0, 300) + "...";
            EditorGUILayout.HelpBox(
                $"JSON '{dbg.data.json.name}' assigned but 0 frames parsed.\n" +
                $"Expected keys: rotate_0, rotate_60, etc.\n\nPreview:\n{preview}",
                MessageType.Error);
            return;
        }

        EditorGUILayout.HelpBox($"Loaded {frameCount}/6 frames from '{dbg.data.json.name}'.", MessageType.Info);

        // angle buttons
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Angle", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        foreach (int a in CrystalData.Angles)
        {
            bool isCurrent = dbg.currentAngle == a;
            bool hasFrame = dbg.data.HasFrame(a);

            if (isCurrent) 
                GUI.backgroundColor = Color.green;
            else if (!hasFrame) 
                GUI.backgroundColor = new Color(0.5f, 0.3f, 0.3f);

            string label = hasFrame ? $"{a}" : $"{a} ?";
            if (GUILayout.Button(label, GUILayout.Width(44)))
            {
                dbg.currentAngle = a;
                dbg.transform.rotation = Quaternion.Euler(0f, 0f, a);
                SceneView.RepaintAll();
            }
            GUI.backgroundColor = Color.white;
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);
        dbg.showAllAngles = EditorGUILayout.Toggle("Show All Angles", dbg.showAllAngles);
        dbg.gizmoRadius = EditorGUILayout.Slider("Gizmo Radius", dbg.gizmoRadius, 0.01f, 0.2f);

        // offset editing
        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("Offset Editor", EditorStyles.boldLabel);

        var offsets = dbg.data.offsets;
        if (offsets == null || offsets.Count == 0)
        {
            EditorGUILayout.HelpBox("No offsets in SO.", MessageType.Warning);
            return;
        }

        CrystalData.PerAngleOffset current = null;
        foreach (var ao in offsets)
            if (ao.angle == dbg.currentAngle) { current = ao; break; }

        if (current == null)
        {
            EditorGUILayout.HelpBox($"No offset entry for angle {dbg.currentAngle}.", MessageType.Warning);
            return;
        }

        bool changed = false;

        EditorGUI.BeginChangeCheck();
        var newOffset = EditorGUILayout.Vector3Field($"Offset [{current.angle}]", current.offset);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(dbg.data, "Change Offset");
            current.offset = newOffset;
            changed = true;
        }

        float step = 0.01f;
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("X-")) { Undo.RecordObject(dbg.data, "Nudge"); current.offset += Vector3.left * step; changed = true; }
        if (GUILayout.Button("X+")) { Undo.RecordObject(dbg.data, "Nudge"); current.offset += Vector3.right * step; changed = true; }
        if (GUILayout.Button("Y-")) { Undo.RecordObject(dbg.data, "Nudge"); current.offset += Vector3.down * step; changed = true; }
        if (GUILayout.Button("Y+")) { Undo.RecordObject(dbg.data, "Nudge"); current.offset += Vector3.up * step; changed = true; }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Reset"))
        {
            Undo.RecordObject(dbg.data, "Reset Offset");
            current.offset = Vector3.zero;
            changed = true;
        }
        if (GUILayout.Button("Copy to All"))
        {
            Undo.RecordObject(dbg.data, "Copy Offset");
            foreach (var ao in offsets) ao.offset = current.offset;
            changed = true;
        }
        EditorGUILayout.EndHorizontal();

        if (changed)
        {
            dbg.data.Invalidate();
            EditorUtility.SetDirty(dbg.data);
            SceneView.RepaintAll();
        }

        // frame info
        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("Frame Info", EditorStyles.boldLabel);

        var frame = dbg.data.GetFrame(dbg.currentAngle);
        if (frame != null)
        {
            EditorGUILayout.LabelField($"Cells: {frame.Offsets.Count}");
            for (int i = 0; i < frame.Offsets.Count; i++)
            {
                string ori = frame.Orientations[i] ? "down" : "up";
                EditorGUILayout.LabelField($"  [{i}] {frame.Offsets[i]:F3}  ({ori})");
            }
        }
        else
        {
            EditorGUILayout.HelpBox($"No frame for angle {dbg.currentAngle}.", MessageType.Warning);
        }

        EditorGUILayout.Space(8);
        if (GUILayout.Button("Save SO", GUILayout.Height(28)))
        {
            EditorUtility.SetDirty(dbg.data);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CrystalDebugger] Saved '{dbg.data.name}'.");
        }
    }
}
#endif