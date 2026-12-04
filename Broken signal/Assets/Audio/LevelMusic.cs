using UnityEngine;
using UnityEngine.SceneManagement;

namespace TornSignal
{
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class LevelMusic : MonoBehaviour
    {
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

            ownsPlayback = true;
            levelPath = gameObject.scene.path;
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

