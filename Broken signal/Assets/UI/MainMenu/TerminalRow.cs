using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TornSignal
{
    public sealed class TerminalRow : MonoBehaviour, ISelectHandler, IPointerEnterHandler, ISubmitHandler
    {
        [SerializeField] Text caption, cursor;
        [SerializeField] UnityEngine.Events.UnityEvent onSubmit = new();
        public void OnSubmit(BaseEventData data) => onSubmit?.Invoke();
        string original;
        Color normal;

        void Awake()
        {
            original ??= caption.text;
            normal = caption.color;
        }

        public void SetCaption(string value) => original = value;

        public void Draw(bool lit, bool blink, Color accent)
        {
            original ??= caption.text;
            cursor.enabled = lit;
            cursor.color = accent;
            caption.color = lit ? accent : normal;
            caption.text = lit && blink ? original + "_" : original;
        }

        public void OnSelect(BaseEventData data) => GetComponentInParent<TerminalMenu>().Choose(this);

        public void OnPointerEnter(PointerEventData data)
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
