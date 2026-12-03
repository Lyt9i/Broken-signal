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
        int selected;

        UnityAction[] clicks;

        void OnEnable()
        {
            clicks = new UnityAction[channels.Length];
            for (int i = 0; i < channels.Length; i++)
            {
                int index = i;
                var channel = channels[i];
                int best = LevelProgress.Best(channel.sceneName);
                channel.stars.text = new string('*', best) + new string('.', 3 - best);
                clicks[i] = () => Select(index);
                channel.button.onClick.AddListener(clicks[i]);
            }
            open.onClick.AddListener(Open);
            Select(0);
        }

        void OnDisable()
        {
            for (int i = 0; i < channels.Length; i++)
                if (channels[i].button) channels[i].button.onClick.RemoveListener(clicks[i]);
            if (open) open.onClick.RemoveListener(Open);
        }

        void Open() => SceneManager.LoadScene(channels[selected].sceneName);

        void Select(int index)
        {
            selected = index;
            for (int i = 0; i < channels.Length; i++)
            {
                var row = channels[i];
                row.button.interactable = i != index;
                string cursor = i == index ? "> " : "  ";
                row.name.text = $"{cursor}{i + 1:00}  {row.level.title}";
            }
            var channel = channels[index];
            string text = LevelProgress.Best(channel.sceneName) > 0 ? channel.level.transmission : channel.level.hint;
            preview.text = $"[ {index + 1:00} ]  {channel.level.title}\n\n{text}";
        }
    }
}
