using UnityEngine;

namespace TornSignal
{
    [CreateAssetMenu(menuName = "Torn Signal/Level")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public string title;
        [TextArea] public string hint;
        [TextArea] public string transmission;
        [Min(0)] public int targetSymbols = 1;
        public string tools = "/";
        public bool requireChargedLens;
        [Tooltip("8 строк по 8 клеток. > источник, o приёмник, . пустая клетка, / и \\ зеркала, # стена, + разветвитель, ) рассеивающая линза, ( собирающая линза, 1 порт, ! переключаемое зеркало, X двойной приёмник.")]
        public string[] rows = new string[SignalSimulation.Size];
    }
}
