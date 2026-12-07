using UnityEngine;

namespace TornSignal
{
    [CreateAssetMenu(menuName = "Torn Signal/Level")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [InspectorName("Название")] public string title;
        [TextArea, InspectorName("Подсказка")] public string hint;
        [TextArea, InspectorName("Текст успешной передачи")] public string transmission;
        [Min(0), InspectorName("Эталон для 3 звёзд")] public int targetSymbols = 1;
        [InspectorName("Доступные символы")] public string tools = "/";
        [InspectorName("Требуется заряженная линза")] public bool requireChargedLens;
        [Tooltip("8 строк по 8 клеток. > источник, o приёмник, . пустая клетка, / и \\ зеркала, # стена, + разветвитель, ) рассеивающая линза, ( собирающая линза, 1 порт, ! переключаемое зеркало, X двойной приёмник.")]
        public string[] rows = { "........", ".....o..", "........", ".>......", "........", "........", "........", "........" };
    }
}
