using UnityEditor;
using UnityEngine;

namespace LayerLatte
{
    [CustomEditor(typeof(LevelPreview))]
    public class LevelPreviewEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            var preview = (LevelPreview)target;
            if (GUILayout.Button("Show Level")) preview.ShowLevel();
            if (GUILayout.Button("Clear")) preview.Clear();
        }
    }
}
