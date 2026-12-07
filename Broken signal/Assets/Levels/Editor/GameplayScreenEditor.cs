using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TornSignal.Editor
{
    [CustomEditor(typeof(GameplayScreen))]
    public sealed class GameplayScreenEditor : UnityEditor.Editor
    {
        UnityEditor.Editor cardEditor;
        bool paintInScene;

        void OnDisable()
        {
            if (cardEditor) DestroyImmediate(cardEditor);
        }

        public override void OnInspectorGUI()
        {
            var screen = (GameplayScreen)target;
            if (EditorUtility.IsPersistent(screen) || PrefabStageUtility.GetPrefabStage(screen.gameObject) != null)
            {
                serializedObject.Update();
                DrawPropertiesExcluding(serializedObject, "m_Script", "level");
                serializedObject.ApplyModifiedProperties();
                return;
            }

            serializedObject.Update();
            var level = serializedObject.FindProperty("level");
            EditorGUILayout.PropertyField(level);
            serializedObject.ApplyModifiedProperties();
            var card = (LevelDefinition)level.objectReferenceValue;
            if (GUILayout.Button(card ? "Создать отдельную копию данных" : "Создать данные уровня"))
            {
                string name = screen.gameObject.scene.name;
                string path = EditorUtility.SaveFilePanelInProject("Данные уровня", name, "asset",
                    "Сохраните отдельный файл для уровня.", "Assets/Levels/Data");
                if (!string.IsNullOrEmpty(path) && AssetDatabase.LoadMainAssetAtPath(path))
                    EditorUtility.DisplayDialog("Данные уровня", "Файл с этим именем уже существует. Выберите другое имя.", "ОК");
                else if (!string.IsNullOrEmpty(path))
                {
                    if (card) card = Instantiate(card);
                    else
                    {
                        card = CreateInstance<LevelDefinition>();
                        card.title = name;
                    }
                    AssetDatabase.CreateAsset(card, path);
                    level.objectReferenceValue = card;
                    serializedObject.ApplyModifiedProperties();
                    EditorApplication.QueuePlayerLoopUpdate();
                }
            }
            if (!card) return;
            CreateCachedEditor(card, typeof(LevelDefinitionEditor), ref cardEditor);
            cardEditor.OnInspectorGUI();
            paintInScene = GUILayout.Toggle(paintInScene, "Рисовать по клеткам в Scene", "Button");
        }

        void OnSceneGUI()
        {
            if (!paintInScene || !(cardEditor is LevelDefinitionEditor editor) || Application.isPlaying) return;
            var evt = Event.current;
            if (evt.alt || (evt.type != EventType.Layout && (evt.type != EventType.MouseDown || evt.button != 0))) return;
            var ray = HandleUtility.GUIPointToWorldRay(evt.mousePosition);
            var cells = serializedObject.FindProperty("cells");
            for (int i = 0; i < cells.arraySize; i++)
            {
                var cell = (BoardCell)cells.GetArrayElementAtIndex(i).objectReferenceValue;
                if (!cell) continue;
                var rect = (RectTransform)cell.transform;
                var plane = new Plane(rect.forward, rect.position);
                if (!plane.Raycast(ray, out float distance) || !rect.rect.Contains(rect.InverseTransformPoint(ray.GetPoint(distance)))) continue;
                if (evt.type == EventType.Layout) HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
                else
                {
                    editor.Paint(i % SignalSimulation.Size, i / SignalSimulation.Size);
                    evt.Use();
                }
                return;
            }
        }
    }
}
