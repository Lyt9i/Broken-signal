using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TornSignal
{
    [ExecuteAlways]
    public sealed class GameplayScreen : MonoBehaviour
    {
        [SerializeField] LevelDefinition level;
        [Header("Экран")]
        [SerializeField] Text title, counter, message, result, actionLabel;
        [System.Serializable]
        sealed class ToolButton
        {
            public string symbol;
            public Button button;
        }

        [SerializeField] ToolButton[] tools;
        [SerializeField] Button erase, launch;
        [SerializeField] Button nextLevel;
        [SerializeField] string nextScene;
        [Tooltip("Клетки по строкам, слева направо, сверху вниз.")]
        [SerializeField] BoardCell[] cells;
        [Header("Состояния передачи")]
        [SerializeField] string counterTemplate = "Символы  {used}     Эталон  {target}";
        [SerializeField] string ready = "Схема готова к проверке.";
        [SerializeField] string sending = "Импульс в пути…", lost = "Сигнал потерян. Исправьте маршрут.";
        [SerializeField] string connected = "Связь восстановлена", repeat = "Повторить пинг", transmitting = "Передача…";
        [SerializeField, Min(.01f)] float secondsPerStep = .11f;

        const int Size = SignalSimulation.Size;
        readonly bool[,] trail = new bool[Size, Size];
        LevelSession session;
        SignalSimulation signal;
        int selected = -1;
        Keyboard keyboard;
        InputAction eraseKey;
        string startCaption;
        bool running;

        UnityAction[] cellClicks, toolClicks;

        void OnEnable()
        {
            if (!Application.IsPlaying(gameObject)) return;
            session ??= new LevelSession(level.rows, level.tools, level.requireChargedLens);
            selected = -1;
            ClearTrace();
            UpdateToolVisibility();
            running = false;
            launch.interactable = true;
            cellClicks = new UnityAction[cells.Length];
            startCaption ??= actionLabel.text;
            title.text = level.title;
            message.text = level.hint;
            for (int i = 0; i < cells.Length; i++)
            {
                int index = i;
                cellClicks[i] = () => SelectCell(index);
                cells[i].Button.onClick.AddListener(cellClicks[i]);
                cells[i].Button.interactable = session.Editable(i % Size, i / Size);
            }
            toolClicks = new UnityAction[tools.Length];
            for (int i = 0; i < tools.Length; i++)
            {
                char symbol = tools[i].symbol[0];
                toolClicks[i] = () => Put(symbol);
                tools[i].button.onClick.AddListener(toolClicks[i]);
            }
            erase.onClick.AddListener(Erase);
            launch.onClick.AddListener(Launch);
            BindKeyboard(Keyboard.current);
            eraseKey = new InputAction("Стереть символ", InputActionType.Button, "<Keyboard>/backspace");
            eraseKey.AddBinding("<Keyboard>/delete");
            eraseKey.performed += OnEraseKey;
            eraseKey.Enable();
            Refresh();
        }

        void Update()
        {
            if (Application.IsPlaying(gameObject))
            {
                BindKeyboard(Keyboard.current);
                return;
            }
#if UNITY_EDITOR
            if (!level || cells == null) return;
            UpdateToolVisibility();
            if (title) title.text = level.title;
            if (message) message.text = level.hint;
            if (counter) counter.text = CountText(0);
            for (int i = 0; i < cells.Length; i++)
            {
                int x = i % Size, y = i / Size;
                string row = level.rows != null && y < level.rows.Length ? level.rows[y] : null;
                if (cells[i]) cells[i].Show(row != null && x < row.Length ? row[x] : '.');
            }
#endif
        }

        void OnDisable()
        {
            if (cellClicks == null) return;
            BindKeyboard(null);
            eraseKey.Dispose();
            StopAllCoroutines();
            for (int i = 0; i < cellClicks.Length; i++)
                if (cells[i]) cells[i].Button.onClick.RemoveListener(cellClicks[i]);
            for (int i = 0; i < tools.Length; i++)
                if (tools[i].button) tools[i].button.onClick.RemoveListener(toolClicks[i]);
            erase.onClick.RemoveListener(Erase);
            launch.onClick.RemoveListener(Launch);
            cellClicks = null;
        }

        void UpdateToolVisibility()
        {
            if (tools == null) return;
            foreach (var tool in tools)
            {
                if (!tool.button) continue;
                bool available = level.tools.Contains(tool.symbol);
                if (tool.button.gameObject.activeSelf != available) tool.button.gameObject.SetActive(available);
            }
        }

        void Erase() => Put('.');
        public void OpenChannels() => SceneManager.LoadScene("LevelSelect");
        public void OpenNextLevel()
        {
            if (!running && signal?.State == SignalState.Received && !string.IsNullOrEmpty(nextScene))
                SceneManager.LoadScene(nextScene);
        }
        void Launch()
        {
            if (running) return;
            if (session.Ports == 1)
            {
                ClearTrace();
                message.text = "Для запуска нужен второй порт 1.";
                Refresh();
                return;
            }
            StartCoroutine(Transmit());
        }

        string CountText(int used) => counterTemplate.Replace("{used}", used.ToString())
            .Replace("{target}", level.targetSymbols.ToString());

        void BindKeyboard(Keyboard device)
        {
            if (keyboard == device) return;
            if (keyboard != null) keyboard.onTextInput -= OnTextInput;
            keyboard = device;
            if (keyboard != null) keyboard.onTextInput += OnTextInput;
        }

        void OnEraseKey(InputAction.CallbackContext context) => Erase();

        void OnTextInput(char symbol)
        {
            if (level.tools.IndexOf(symbol) >= 0) Put(symbol);
        }

        void SelectCell(int index)
        {
            if (running || !session.Editable(index % Size, index / Size)) return;
            selected = index;
            Refresh();
        }

        void Put(char symbol)
        {
            if (running || selected < 0) return;
            int x = selected % Size, y = selected / Size;
            if (symbol == '1' && session.Ports == 2 && session.At(x, y) != '1' && level.tools.Contains("1"))
            {
                message.text = "На поле уже есть два порта.";
                return;
            }
            if (!session.Place(x, y, symbol)) return;
            ClearTrace();
            message.text = ready;
            Refresh();
        }

        void ClearTrace()
        {
            signal = null;
            System.Array.Clear(trail, 0, trail.Length);
            foreach (var cell in cells) cell.ClearTrace();
            result.text = "";
        }

        IEnumerator Transmit()
        {
            if (running) yield break;
            ClearTrace();
            selected = -1;
            signal = session.Launch();
            running = true;
            launch.interactable = false;
            message.text = sending;
            Refresh();
            var delay = new WaitForSecondsRealtime(secondsPerStep);
            while (signal.State == SignalState.Moving)
            {
                yield return delay;
                signal.Step();
                foreach (var (from, to) in signal.Segments)
                {
                    cells[from.y * Size + from.x].MarkTrace(to - from);
                    cells[to.y * Size + to.x].MarkTrace(from - to);
                    trail[to.x, to.y] = true;
                }
                Refresh();
            }
            if (signal.State == SignalState.Received)
            {
                int stars = StarRating.ForWin(session.Used, level.targetSymbols);
                LevelProgress.Record(gameObject.scene.name, stars);
                result.text = new string('*', stars) + new string('.', 3 - stars) + "   " + connected;
                message.text = level.transmission;
            }
            else message.text = lost;
            running = false;
            launch.interactable = true;
            Refresh();
        }

        void Refresh()
        {
            bool canPlace = !running && selected >= 0;
            erase.interactable = canPlace;
            foreach (var tool in tools) tool.button.interactable = canPlace;
            if (nextLevel) nextLevel.gameObject.SetActive(!running && signal?.State == SignalState.Received);
            counter.text = CountText(session.Used);
            actionLabel.text = running ? transmitting : signal == null ? startCaption : repeat;
            for (int i = 0; i < cells.Length; i++)
            {
                int x = i % Size, y = i / Size;
                bool current = running && signal.IsHead(x, y);
                cells[i].Select(i == selected);
                cells[i].Show(session.At(x, y), current, trail[x, y], signal?.IsLit(x, y) == true,
                    signal?.IsFlipped(x, y) == true);
            }
        }
    }
}
