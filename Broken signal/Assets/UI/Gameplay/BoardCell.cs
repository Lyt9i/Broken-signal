using UnityEngine;
using UnityEngine.UI;

namespace TornSignal
{
    public sealed class BoardCell : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Text glyph;
        [SerializeField] string empty = ".", source = "@>", receiver = "[ ]", received = "[*]";
        [SerializeField] string mirror = "/", pulse = "*", trace = "·";
        [SerializeField] Color dotColor = new Color32(164,145,161,255);
        [SerializeField] Color signalColor = new Color32(146,255,193,255);
        [SerializeField] Color receiverColor = new Color32(255,230,187,255);
        [SerializeField] Color mirrorColor = new Color32(255,195,105,255);
        [SerializeField] GameObject selectionFrame;
        [SerializeField] GameObject traceLeft, traceRight, traceUp, traceDown;

        [SerializeField] GameObject traceUpperLeft, traceUpperRight, traceLowerLeft, traceLowerRight;

        public void Select(bool selected) => selectionFrame.SetActive(selected);

        public void MarkTrace(Vector2Int direction)
        {
            if (direction.x != 0 && direction.y != 0)
            {
                var diagonal = direction.y < 0
                    ? (direction.x < 0 ? traceUpperLeft : traceUpperRight)
                    : (direction.x < 0 ? traceLowerLeft : traceLowerRight);
                diagonal.SetActive(true);
                return;
            }

            if (direction.x < 0) traceLeft.SetActive(true);
            if (direction.x > 0) traceRight.SetActive(true);
            if (direction.y < 0) traceUp.SetActive(true);
            if (direction.y > 0) traceDown.SetActive(true);
        }

        public void ClearTrace()
        {
            traceLeft.SetActive(false);
            traceRight.SetActive(false);
            traceUp.SetActive(false);
            traceDown.SetActive(false);
            traceUpperLeft.SetActive(false);
            traceUpperRight.SetActive(false);
            traceLowerLeft.SetActive(false);
            traceLowerRight.SetActive(false);
        }

        public Button Button => button;

        public void Show(char symbol, bool current = false, bool visited = false, bool lit = false, bool flipped = false)
        {
            if (!glyph) return;
            string text;
            Color color;
            switch (symbol)
            {
                case '>': text = source; color = signalColor; break;
                case 'o': text = lit ? received : receiver; color = lit ? signalColor : receiverColor; break;
                case '/': text = mirror; color = current ? signalColor : mirrorColor; break;
                case '\\':
                case '+':
                case ')':
                case '1': text = symbol.ToString(); color = current ? signalColor : mirrorColor; break;
                case 'X': text = "X"; color = lit ? signalColor : receiverColor; break;
                case '(': text = "("; color = lit ? signalColor : mirrorColor; break;
                case '!': text = flipped ? @"!\" : "!/"; color = current ? signalColor : mirrorColor; break;
                case '#': text = "#"; color = receiverColor; break;
                default:
                    text = current ? pulse : visited ? trace : empty;
                    color = visited || current ? signalColor : dotColor;
                    break;
            }
            if (glyph.text != text) glyph.text = text;
            if (glyph.color != color) glyph.color = color;
        }
    }
}
