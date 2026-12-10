using UnityEngine;
using UnityEngine.UI;

namespace TornSignal
{
    public sealed class FirstLevelTutorial : MonoBehaviour
    {
        public Button skip;
        public Text message;
        public GameObject cellMark, mirrorMark, launchMark;
        [Range(0,63)] public int cellIndex = 29;
        [TextArea] public string choose = "Сигнал идёт вправо. Выбери отмеченную клетку под приёмником.";
        [TextArea] public string place = "Поставь / кнопкой или с клавиатуры. Зеркало повернёт луч вверх.";
        [TextArea] public string send = "Запусти сигнал и проследи за лучом.";
        [TextArea] public string retry = "Проверь путь до зеркала и вверх от него. Сотри лишние знаки.";
        [TextArea] public string score = "Твоих знаков: {used}. Эталон: {target}. {reason}";
        public string three = "В пределах эталона — 3 звезды.", two = "На 1–2 больше — 2 звезды.", one = "На 3 и более больше — 1 звезда.";
        [Min(1)] public float scoreSeconds = 4;
        bool guiding;
        string originalHint;

        public void Begin(string hint)
        {
            originalHint = hint;
            guiding = LevelProgress.Best(gameObject.scene.name) == 0;
            skip.onClick.RemoveListener(Skip);
            skip.onClick.AddListener(Skip);
            skip.gameObject.SetActive(guiding);
            Marks(false,false,false);
        }

        public void Guide(LevelSession session, int selected, bool running, bool failed)
        {
            if (!guiding) return;
            bool placed = session.At(cellIndex % 8, cellIndex / 8) == '/';
            bool selectCell = !placed && selected != cellIndex;
            bool selectMirror = !placed && selected == cellIndex;
            Marks(!running && selectCell, !running && selectMirror, !running && placed && !failed);
            if (!running)
                message.text = selectCell ? choose : selectMirror ? place : failed ? retry : send;
        }

        public float Win(int used,int target)
        {
            if (!guiding) return .65f;
            End();
            message.text = score.Replace("{used}",used.ToString()).Replace("{target}",target.ToString()).Replace("{reason}", StarRating.ForWin(used,target) == 3 ? three : StarRating.ForWin(used,target) == 2 ? two : one);
            return scoreSeconds;
        }

        void Skip()
        {
            End();
            message.text = originalHint;
            LevelMusic.Sound(AudioCue.Confirm);
        }

        void End()
        {
            guiding = false;
            skip.gameObject.SetActive(false);
            Marks(false,false,false);
        }

        void Marks(bool cell,bool mirror,bool launch)
        {
            cellMark.SetActive(cell);
            mirrorMark.SetActive(mirror);
            launchMark.SetActive(launch);
        }
    }
}

