using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TornSignal
{
    public sealed class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] TerminalMenu home;
        [SerializeField] GameObject console;
        [SerializeField] InputField input;
        [SerializeField] Text history;
        [SerializeField] ScrollRect historyScroll;
        [SerializeField] string unknownCommand = "Неизвестная команда";

        [SerializeField] ConsoleArchive archive = new ConsoleArchive();
        [SerializeField, Min(1)] int charactersPerSecond = 85;
        readonly System.Collections.Generic.List<string> commands = new();
        [SerializeField] Protocol17 protocol = new Protocol17();
        [SerializeField] Text pathLabel;
        [SerializeField] AudioSource terminalAudio;
        int cursor;
        string draft, pending;
        Coroutine printing;

        void OnEnable()
        {
            input.onSubmit.AddListener(Submit);
            input.onValueChanged.AddListener(Typing);
        }

        void OnDisable()
        {
            input.onSubmit.RemoveListener(Submit);
            input.onValueChanged.RemoveListener(Typing);
        }

        void Typing(string value) => LevelMusic.Sound(AudioCue.Cell);

        public void Play()
        {
            LevelMusic.Sound(AudioCue.Confirm);
            string first = null;
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string scene = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
                if (!scene.StartsWith("Level-", System.StringComparison.Ordinal)) continue;
                first ??= scene;
                if (LevelProgress.Best(scene) == 0) { SceneManager.LoadScene(scene); return; }
            }
            SceneManager.LoadScene(first ?? "LevelSelect");
        }

        public void Channels()
        {
            LevelMusic.Sound(AudioCue.Confirm);
            SceneManager.LoadScene("LevelSelect");
        }
        public void OpenConsole()
        {
            LevelMusic.Sound(AudioCue.Confirm);
            home.gameObject.SetActive(false);
            console.SetActive(true);
            pathLabel.text = protocol.Path;
            StartCoroutine(FocusInput());
        }

        IEnumerator FocusInput()
        {
            yield return null;
            if (!console.activeInHierarchy) yield break;
            input.Select();
            input.ActivateInputField();
        }

        public void CloseConsole()
        {
            Complete();
            LevelMusic.Sound(AudioCue.Back);
            terminalAudio.Stop();
            console.SetActive(false);
            home.gameObject.SetActive(true);
            home.Focus();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (!console.activeSelf || keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) { CloseConsole(); return; }
            if (!input.isFocused) return;
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                input.SetTextWithoutNotify(protocol.Complete(input.text));
                input.caretPosition = input.text.Length;
                return;
            }
            int direction = keyboard.upArrowKey.wasPressedThisFrame ? -1 :
                keyboard.downArrowKey.wasPressedThisFrame ? 1 : 0;
            if (direction == 0 || commands.Count == 0) return;
            if (cursor == commands.Count) draft = input.text;
            cursor = Mathf.Clamp(cursor + direction, 0, commands.Count);
            input.SetTextWithoutNotify(cursor == commands.Count ? draft : commands[cursor]);
            input.caretPosition = input.text.Length;
            LevelMusic.Sound(AudioCue.Navigate);
        }

        public void SubmitButton() => Submit(input.text);

        void Submit(string value)
        {
            if (!console.activeInHierarchy) return;
            Complete();
            string command = value.Trim();
            input.SetTextWithoutNotify("");
            if (command.Length > 0)
            {
                if (commands.Count == 50) commands.RemoveAt(0);
                commands.Add(command);
                cursor = commands.Count;
                string key = command.ToLowerInvariant();
                if (key == "exit") { CloseConsole(); return; }
                LevelMusic.Sound(AudioCue.Confirm);
                if (key == "clear") history.text = "";
                else
                {
                    string answer = protocol.Answer(key, archive, unknownCommand);
                    pathLabel.text = protocol.Path;
                    if (protocol.KnockRequested) StartCoroutine(Knock());
                    string prefix = history.text + (history.text.Length == 0 ? "" : "\n\n") + "> " + command + "\n";
                    pending = prefix + answer;
                    // Keep the legacy uGUI text mesh below its vertex limit.
                    if (pending.Length > 8000) pending = pending.Substring(pending.Length - 8000);
                    printing = StartCoroutine(Print(Mathf.Max(0, pending.Length - answer.Length)));
                }
            }
            StartCoroutine(FocusInput());
        }

        IEnumerator Knock()
        {
            terminalAudio.PlayOneShot(protocol.knock);
            yield return new WaitForSecondsRealtime(.17f);
            if (!console.activeSelf) yield break;
            terminalAudio.PlayOneShot(protocol.knock);
            yield return new WaitForSecondsRealtime(.63f);
            if (console.activeSelf) terminalAudio.PlayOneShot(protocol.knock);
        }

        IEnumerator Print(int start)
        {
            float time = Time.unscaledTime;
            int previous = -1;
            while (true)
            {
                int end = Mathf.Min(pending.Length, start + 1 + (int)((Time.unscaledTime - time) * charactersPerSecond));
                if (end != previous)
                {
                    Display(pending.Substring(0,end));
                    if (end == pending.Length) break;
                    if ((end-start)/6 != (previous-start)/6) LevelMusic.Sound(AudioCue.Navigate);
                    previous = end;
                }
                yield return null;
            }
            printing = null;
        }

        void Complete()
        {
            if (printing == null) return;
            StopCoroutine(printing);
            printing = null;
            Display(pending);
        }

        void Display(string text)
        {
            history.text = text;
            Canvas.ForceUpdateCanvases();
            historyScroll.verticalNormalizedPosition = 0;
        }
    }
}
