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
            LevelMusic.Sound(AudioCue.Back);
            console.SetActive(false);
            home.gameObject.SetActive(true);
            home.Focus();
        }

        void Update()
        {
            if (console.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseConsole();
        }

        public void SubmitButton() => Submit(input.text);
        void Submit(string value)
        {
            if (!console.activeInHierarchy) return;
            LevelMusic.Sound(AudioCue.Confirm);
            string command = value.Trim();
            input.SetTextWithoutNotify("");
            if (command.Length > 0)
            {
                string line = "> " + command + "\n" + unknownCommand;
                history.text = history.text.Length == 0 ? line : history.text + "\n" + line;
                // Keep the text mesh within the legacy uGUI vertex limit.
                if (history.text.Length > 8000)
                    history.text = history.text.Substring(history.text.IndexOf('\n', 1000) + 1);
                Canvas.ForceUpdateCanvases();
                historyScroll.verticalNormalizedPosition = 0;
            }
            StartCoroutine(FocusInput());
        }
    }
}
