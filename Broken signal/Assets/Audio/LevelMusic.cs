using UnityEngine;
using UnityEngine.SceneManagement;

namespace TornSignal
{
    public enum AudioCue { Navigate, Confirm, Back, Cell, Place, Replace, Erase, Launch, Receiver, Success, Lost, Error }

    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class LevelMusic : MonoBehaviour
    {
        [System.Serializable]
        struct Effect
        {
            public AudioCue cue;
            public AudioClip clip;
            [Range(0, 1)] public float volume;
        }

        [SerializeField] AudioSource effectsSource;
        [SerializeField] Effect[] effects;
        const string VolumeKey = "TornSignal.MasterVolume";
        public static float MasterVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, .6f));

        public static void SetMasterVolume(float value)
        {
            AudioListener.volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
            PlayerPrefs.Save();
        }

        public static void Sound(AudioCue cue)
        {
            if (!playing || !playing.effectsSource || playing.effects == null) return;
            foreach (var effect in playing.effects)
            {
                if (effect.cue != cue) continue;
                if (effect.clip) playing.effectsSource.PlayOneShot(effect.clip, effect.volume);
                return;
            }
        }

        static LevelMusic playing;
        AudioSource source;
        string levelPath;
        bool ownsPlayback;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            if (playing && playing != this)
            {
                playing.levelPath = gameObject.scene.path;
                playing.effects = effects;
                if (effectsSource && playing.effectsSource) playing.effectsSource.volume = effectsSource.volume;
                playing.source.volume = source.volume;
                if (playing.source.clip != source.clip)
                {
                    playing.source.Stop();
                    playing.source.clip = source.clip;
                    if (source.clip) playing.source.Play();
                }

                Destroy(gameObject);
                return;
            }

            AudioListener.volume = MasterVolume;
            ownsPlayback = true;
            levelPath = gameObject.scene.path;
            transform.SetParent(null, true);
            DontDestroyOnLoad(gameObject);
            if (source.clip) source.Play();
        }

        void OnEnable()
        {
            if (!ownsPlayback) return;
            playing = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && scene.path != levelPath)
            {
                source.Stop();
                Destroy(gameObject);
            }
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (playing == this) playing = null;
        }
    }
}

