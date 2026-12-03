using UnityEngine;

namespace TornSignal
{
    public static class LevelProgress
    {
        static string Key(string scene) => "TornSignal.BestStars." + scene;
        public static int Best(string scene) => PlayerPrefs.GetInt(Key(scene), 0);

        public static void Record(string scene, int stars)
        {
            if (stars <= Best(scene)) return;
            PlayerPrefs.SetInt(Key(scene), stars);
            PlayerPrefs.Save();
        }
    }
}
