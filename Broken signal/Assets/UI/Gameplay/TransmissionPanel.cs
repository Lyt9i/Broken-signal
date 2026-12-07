using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TornSignal
{
    [System.Serializable]
    public class TransmissionPage
    {
        public string sender, meta;
        [TextArea(3,12)] public string body;
        public Color color = Color.white;
        [Min(.001f)] public float seconds = .037f;
        [Min(0)] public float autoDelay;
        public bool interference, counter;
        [Range(0,3)] public int knock;
    }

    public class TransmissionPanel : MonoBehaviour
    {
        public Text sender, meta, body, stars, state, label, station, noise, beacon, status;
        public Button next, replay, close, surface;
        public AudioSource speaker;
        public AudioClip key, knock;
        public CanvasGroup board;
        TransmissionPage[] pages;
        GameplayScreen owner;
        int index;
        bool typing;
        float start;
        Vector2 origin;
        string channel;
        TransmissionPage Page => pages[index];

        void Awake()
        {
            origin = station.rectTransform.anchoredPosition;
            next.onClick.AddListener(Advance);
            surface.onClick.AddListener(Advance);
            replay.onClick.AddListener(() => Play(0));
            close.onClick.AddListener(Hide);
        }

        public void Show(TransmissionPage[] lines, int rating, GameplayScreen screen)
        {
            owner = screen;
            pages = lines;
            channel = screen.gameObject.scene.name.Replace("Level-", "").PadLeft(2,'0');
            stars.text = new string('*',rating) + new string('.',3-rating);
            gameObject.SetActive(true);
            board.interactable = false;
            EventSystem.current?.SetSelectedGameObject(next.gameObject);
            Play(0);
        }

        void Hide()
        {
            board.interactable = true;
            gameObject.SetActive(false);
        }

        void Play(int page)
        {
            StopAllCoroutines();
            index = page;
            start = Time.unscaledTime;
            sender.text = "[ " + Page.sender + " ]";
            meta.text = string.IsNullOrEmpty(Page.meta) ? "КАНАЛ " + channel : Page.meta;
            status.text = Page.sender == "ORION" ? "Связь потеряна" : "Связь восстановлена";
            sender.color = state.color = Page.color;
            state.text = "Приём...";
            label.text = "Показать целиком   >";
            typing = true;
            body.text = "";
            if (Page.interference) LevelMusic.Sound(AudioCue.Error);
            StartCoroutine(Print());
        }

        void Update()
        {
            float t = Time.unscaledTime - start;
            beacon.enabled = t % 1.6f < 1;
            noise.enabled = Page.interference && t < .3f;
            station.rectTransform.anchoredPosition = origin + Vector2.right * (noise.enabled ? Mathf.Sin(t*80)*6 : 0);
        }

        string Display(string value) => Page.counter ? Regex.Replace(value, @"(?m)(^\d+\n)+(?=\d)", "") : value;

        IEnumerator Print()
        {
            if (Page.knock == 2) yield return Knock(2);
            string text = Page.body ?? "";
            for (int i=0; i<text.Length; i++)
            {
                char c = text[i];
                bool number = Page.counter && char.IsDigit(c) && i>0 && text[i-1]=='\n';
                if (number)
                    while (i+1<text.Length && char.IsDigit(text[i+1])) i++;
                body.text = Display(text.Substring(0,i+1)) + "_";
                if (number || (!char.IsWhiteSpace(c) && i%2==0)) speaker.PlayOneShot(key,.16f);
                float delay = number ? Mathf.Max(.06f,.45f-i*.004f) : Page.seconds;
                if ("?!.,\n".Contains(c.ToString())) delay *= 4;
                yield return new WaitForSecondsRealtime(delay);
            }
            Finish();
        }

        IEnumerator Knock(int count)
        {
            for(int i=0;i<count;i++)
            {
                speaker.PlayOneShot(knock);
                yield return new WaitForSecondsRealtime(i==1 ? .63f : .17f);
            }
        }

        void Finish()
        {
            typing = false;
            state.text = "Принято";
            label.text = index+1 == pages.Length && Page.sender=="ORION" ? "К каналам   >" : "Продолжить   >";
            if (Page.knock == 3) StartCoroutine(Knock(3));
            StartCoroutine(WaitForReader());
        }

        IEnumerator WaitForReader()
        {
            string text = Display(Page.body ?? "");
            float end = Time.unscaledTime + Page.autoDelay;
            while (Page.autoDelay <= 0 || Time.unscaledTime < end)
            {
                body.text = text + (Time.unscaledTime % 1 < .5f ? "_" : "");
                yield return new WaitForSecondsRealtime(.1f);
            }
            Advance();
        }

        void Advance()
        {
            if (typing) { StopAllCoroutines(); Finish(); }
            else if (index+1 < pages.Length) Play(index+1);
            else owner.OpenNextLevel();
        }
    }
}
