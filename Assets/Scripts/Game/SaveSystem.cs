using UnityEngine;

namespace Game2048.Game
{
    /// <summary>一步撤销所需的完整快照。</summary>
    [System.Serializable]
    public sealed class UndoSnapshot
    {
        public int[] values;
        public int score;
        public float elapsed;
    }

    [System.Serializable]
    public sealed class GameState
    {
        public int[] values;
        public int score;
        public float elapsed;
        public bool winAcknowledged;

        public UndoSnapshot[] undo;
    }

    /// <summary>
    /// 本地存档。手机上落在应用私有目录，关掉进程再打开能接着上一局，
    /// 计时、撤销栈和各项开关都会一起恢复。
    /// </summary>
    public static class SaveSystem
    {
        const string StateKey = "sjy2048.state";
        const string BestKey = "sjy2048.best";
        const string SfxKey = "sjy2048.sfx";
        const string MusicKey = "sjy2048.music";
        const string RotateKey = "sjy2048.rotate";

        public static int BestScore
        {
            get { return PlayerPrefs.GetInt(BestKey, 0); }
            set
            {
                PlayerPrefs.SetInt(BestKey, value);
                PlayerPrefs.Save();
            }
        }

        public static bool SoundEnabled
        {
            get { return PlayerPrefs.GetInt(SfxKey, 1) == 1; }
            set
            {
                PlayerPrefs.SetInt(SfxKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool MusicEnabled
        {
            get { return PlayerPrefs.GetInt(MusicKey, 1) == 1; }
            set
            {
                PlayerPrefs.SetInt(MusicKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool BackgroundRotate
        {
            get { return PlayerPrefs.GetInt(RotateKey, 1) == 1; }
            set
            {
                PlayerPrefs.SetInt(RotateKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void Save(GameState state)
        {
            if (state == null) return;
            PlayerPrefs.SetString(StateKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        public static GameState Load()
        {
            string json = PlayerPrefs.GetString(StateKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return null;

            try
            {
                return JsonUtility.FromJson<GameState>(json);
            }
            catch
            {
                return null;
            }
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(StateKey);
            PlayerPrefs.Save();
        }
    }
}
