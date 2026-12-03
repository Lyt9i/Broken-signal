using UnityEditor;

namespace TornSignal.Editor
{
    [CustomEditor(typeof(LevelDefinition))]
    public sealed class LevelDefinitionEditor : UnityEditor.Editor
    {
        void OnEnable() => Undo.undoRedoPerformed += EditorApplication.QueuePlayerLoopUpdate;
        void OnDisable() => Undo.undoRedoPerformed -= EditorApplication.QueuePlayerLoopUpdate;

        public override void OnInspectorGUI()
        {
            if (DrawDefaultInspector()) EditorApplication.QueuePlayerLoopUpdate();
        }
    }
}
