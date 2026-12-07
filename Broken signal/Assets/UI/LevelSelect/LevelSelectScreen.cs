using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TornSignal
{
    public sealed class LevelSelectScreen : MonoBehaviour
    {
        [Serializable]
        public sealed class Channel
        {
            public string sceneName;
            public LevelDefinition level;
            public Button button;
            public Text name, stars;
        }

        [SerializeField] Channel[] channels;
        [SerializeField] Text preview;
        [SerializeField] Button open;
        [SerializeField] TerminalMenu menu;
        [SerializeField] ScrollRect scroll;

        UnityAction[] clicks;

        void OnEnable()
        {
            clicks = new UnityAction[channels.Length];
            for (int i = 0; i < channels.Length; i++)
            {
                var channel = channels[i];
                int best = LevelProgress.Best(channel.sceneName);
                channel.stars.text = new string('*', best) + new string('.', 3 - best);
                var row = channel.button.GetComponent<TerminalRow>();
                row.SetCaption($"{i + 1:00}  {channel.level.title}");
                clicks[i] = () =>
                {
                    LevelMusic.Sound(AudioCue.Cell);
                    menu.Choose(row);
                };
                channel.button.onClick.AddListener(clicks[i]);
            }
            open.onClick.AddListener(Open);
            menu.Changed += Select;
            Select(menu.Selected);
        }

        void OnDisable()
        {
            for (int i = 0; i < channels.Length; i++)
                if (channels[i].button) channels[i].button.onClick.RemoveListener(clicks[i]);
            menu.Changed -= Select;
            if (open) open.onClick.RemoveListener(Open);
        }

        public void Open()
        {
            LevelMusic.Sound(AudioCue.Confirm);
            SceneManager.LoadScene(channels[menu.Selected].sceneName);
        }

        public void Back()
        {
            LevelMusic.Sound(AudioCue.Back);
            SceneManager.LoadScene("MainMenu");
        }

        void Select(int index)
        {
            var channel = channels[index];
            Reveal((RectTransform)channel.button.transform);
            string text = LevelProgress.Best(channel.sceneName) > 0 ? channel.level.transmission : channel.level.hint;
            preview.text = $"[ {index + 1:00} ]  {channel.level.title}\n\n{text}";
        }
        void Reveal(RectTransform row)
        {
            Canvas.ForceUpdateCanvases();
            var view = scroll.viewport;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(view, row);
            float offset = bounds.max.y > view.rect.yMax ? view.rect.yMax - bounds.max.y :
                bounds.min.y < view.rect.yMin ? view.rect.yMin - bounds.min.y : 0f;
            if (offset == 0f) return;
            scroll.StopMovement();
            scroll.content.anchoredPosition += new Vector2(0, offset);
        }
    }
}
