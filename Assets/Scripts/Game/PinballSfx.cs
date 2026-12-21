using UnityEngine;

namespace Game2048.Game
{
    /// <summary>
    /// 弹球新增机制的音效：目标命中、金色目标、目标全清、连击提升。
    /// 用一个常驻 AudioSource + PlayOneShot，避免每次播放都新建对象。
    /// </summary>
    public sealed class PinballSfx : MonoBehaviour
    {
        static PinballSfx _instance;

        AudioSource _src;
        AudioClip _target;
        AudioClip _gold;
        AudioClip _clear;
        AudioClip _warp;
        AudioSource _bgm;

        void Awake()
        {
            _instance = this;

            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
            _src.volume = 0.85f;

            _target = Resources.Load<AudioClip>("Audio/sfx_target");
            _gold = Resources.Load<AudioClip>("Audio/sfx_gold");
            _clear = Resources.Load<AudioClip>("Audio/sfx_clear");
            _warp = Resources.Load<AudioClip>("Audio/sfx_warp");

            // 弹球专属 BGM（街机氛围，与 2048 的曲子彻底分开）
            var bgmClip = Resources.Load<AudioClip>("Audio/pinball_bgm");
            if (bgmClip != null)
            {
                _bgm = gameObject.AddComponent<AudioSource>();
                _bgm.clip = bgmClip;
                _bgm.loop = true;
                _bgm.playOnAwake = false;
                _bgm.spatialBlend = 0f;
                _bgm.volume = 0.32f;
                _bgm.Play();
            }
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        static void Play(AudioClip clip, float volume, float pitch)
        {
            if (_instance == null || clip == null || _instance._src == null) return;
            _instance._src.pitch = pitch;
            _instance._src.PlayOneShot(clip, volume);
        }

        /// <summary>撞掉一个台面目标。</summary>
        public static void TargetHit(int combo)
        {
            // 连击越高音调越高，形成上升感
            float pitch = 1f + Mathf.Clamp(combo - 1, 0, 4) * 0.09f;
            Play(_instance != null ? _instance._target : null, 0.9f, pitch);
        }

        /// <summary>撞掉金色目标（额外加分）。</summary>
        public static void GoldHit()
        {
            Play(_instance != null ? _instance._gold : null, 1f, 1.05f);
        }

        /// <summary>黑洞传送。</summary>
        public static void Warp()
        {
            Play(_instance != null ? _instance._warp : null, 0.85f, 1.15f);
        }

        /// <summary>三个目标全清。</summary>
        public static void AllCleared()
        {
            Play(_instance != null ? _instance._clear : null, 1f, 0.9f);
        }
    }
}
