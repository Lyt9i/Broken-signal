using UnityEngine;
using UnityEngine.UI;

namespace TornSignal
{
    public sealed class VolumePanel : MonoBehaviour
    {
        [SerializeField] CanvasGroup background;
        [SerializeField] Button opener;
        [SerializeField] Slider volume;
        [SerializeField] Text meter;
        [SerializeField] Text percentage;

        public void Open()
        {
            if (gameObject.activeSelf) return;
            LevelMusic.Sound(AudioCue.Confirm);
            volume.SetValueWithoutNotify(Mathf.RoundToInt(LevelMusic.MasterVolume * 10));
            Draw(volume.value);
            background.interactable = false;
            background.blocksRaycasts = false;
            gameObject.SetActive(true);
            volume.Select();
        }

        void OnEnable() => volume.onValueChanged.AddListener(Change);
        void OnDisable() => volume.onValueChanged.RemoveListener(Change);

        void Change(float value)
        {
            LevelMusic.SetMasterVolume(value / 10f);
            Draw(value);
            LevelMusic.Sound(AudioCue.Navigate);
        }

        void Draw(float value)
        {
            int steps = Mathf.RoundToInt(value);
            meter.text = "[" + new string('=', steps) + new string('.', 10 - steps) + "]";
            percentage.text = (steps * 10) + "%";
        }

        public void Close()
        {
            LevelMusic.Sound(AudioCue.Back);
            background.interactable = true;
            background.blocksRaycasts = true;
            gameObject.SetActive(false);
            opener.Select();
        }
    }
}
