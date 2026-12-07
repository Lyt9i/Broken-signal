using UnityEngine;
using UnityEngine.EventSystems;

namespace TornSignal
{
    public sealed class MenuControlFeedback : MonoBehaviour, ISelectHandler, ICancelHandler
    {
        public void OnCancel(BaseEventData selection)
        {
            var settings = GetComponentInParent<VolumePanel>();
            if (settings) settings.Close();
        }

        public void OnSelect(BaseEventData selection)
        {
            if (selection is AxisEventData) LevelMusic.Sound(AudioCue.Navigate);
        }
    }
}
