using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TornSignal
{
    public sealed class TerminalMenu : MonoBehaviour
    {
        [SerializeField] TerminalRow[] rows;
        [SerializeField] Color accent = new Color32(146, 255, 193, 255);
        [SerializeField, Min(0)] float switchSeconds = .08f;
        [SerializeField, Min(.05f)] float blinkSeconds = .46f;
        public event Action<int> Changed;
        public int Selected { get; private set; }
        float lightAt;
        bool repaint, wasLit, wasBlink;

        void OnEnable() { lightAt = Time.unscaledTime; repaint = true; }
        void Start() => Focus();
        public void Focus()
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(rows[Selected].gameObject);
            repaint = true;
        }

        public void Choose(TerminalRow row)
        {
            int index = Array.IndexOf(rows, row);
            if (index < 0 || Selected == index) return;
            LevelMusic.Sound(AudioCue.Navigate);
            Selected = index;
            lightAt = Time.unscaledTime + switchSeconds;
            repaint = true;
            Changed?.Invoke(index);
            Paint(false, false);
        }

        void LateUpdate()
        {
            float elapsed = Time.unscaledTime - lightAt;
            bool lit = elapsed >= 0;
            bool blink = lit && Mathf.FloorToInt(elapsed / Mathf.Max(.05f, blinkSeconds)) % 2 == 0;
            if (repaint || lit != wasLit || blink != wasBlink) Paint(lit, blink);
        }

        void Paint(bool lit, bool blink)
        {
            for (int i = 0; i < rows.Length; i++) rows[i].Draw(lit && i == Selected, blink, accent);
            wasLit = lit; wasBlink = blink; repaint = false;
        }
    }
}
