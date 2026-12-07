using UnityEditor;
using UnityEngine;

namespace TornSignal.Editor
{
    [CustomEditor(typeof(LevelDefinition))]
    public sealed class LevelDefinitionEditor : UnityEditor.Editor
    {
        const int Size = SignalSimulation.Size;
        const string Symbols = ".>oX#/\\+()1!";
        static readonly string[] Names = { ".  Пусто", ">  Источник", "o  Приёмник", "X  Двойной приёмник",
            "#  Стена", "/  Зеркало", "\\  Обратное зеркало", "+  Разветвитель", "(  Собирающая линза",
            ")  Рассеивающая линза", "1  Парный порт", "!  Переключаемое зеркало" };
        int brush;

        void OnEnable() => Undo.undoRedoPerformed += Refresh;
        void OnDisable() => Undo.undoRedoPerformed -= Refresh;

        static void Refresh()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "rows");
            if (serializedObject.ApplyModifiedProperties()) Refresh();
            brush = EditorGUILayout.Popup("Элемент поля", brush, Names);
            var card = (LevelDefinition)target;
            for (int y = 0; y < Size; y++)
            {
                EditorGUILayout.BeginHorizontal();
                string row = card.rows != null && y < card.rows.Length ? card.rows[y] : null;
                for (int x = 0; x < Size; x++)
                {
                    char cell = row != null && x < row.Length ? row[x] : '.';
                    if (GUILayout.Button(cell.ToString(), GUILayout.MinWidth(16))) Paint(x, y);
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        public void Paint(int x, int y)
        {
            serializedObject.Update();
            var rows = serializedObject.FindProperty("rows");
            rows.arraySize = Size;
            var row = rows.GetArrayElementAtIndex(y);
            var cells = row.stringValue.PadRight(Size, '.').ToCharArray();
            cells[x] = Symbols[brush];
            row.stringValue = new string(cells, 0, Size);
            if (serializedObject.ApplyModifiedProperties()) Refresh();
        }
    }
}
