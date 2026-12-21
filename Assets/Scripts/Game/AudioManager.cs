using System.Collections;
using Game2048.View;
using UnityEngine;

namespace Game2048.Game
{
    /// <summary>
    /// 声音总控：背景音乐（Resources/Audio/bgm，无限循环 + 淡入淡出）
    /// 与程序化合成的操作音效。
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        const int SampleRate = 44100;
        const float MusicVolume = 0.32f;

        AudioSource _sfxSource;
        AudioSource _musicSource;

        AudioClip _slide;
        AudioClip _merge;
        AudioClip _spawn;
        AudioClip _win;
        AudioClip _over;
        AudioClip _tap;

        Coroutine _fadeRoutine;

        /// <summary>UI 层统一取这个实例播放点击音。</summary>
        public static AudioManager Instance { get; private set; }

        public bool SfxEnabled { get; private set; }
        public bool MusicEnabled { get; private set; }

        void Awake()
        {
            // 编辑器预览只需要画面，不往场景对象上加音频组件
            if (!Application.isPlaying) return;

            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 1f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0f;

            _slide = Blip("sfx_slide", 220f, 0.055f, 60f, 0.16f, 0.25f);
            _spawn = Blip("sfx_spawn", 520f, 0.07f, 45f, 0.14f, 0.3f);
            _merge = Blip("sfx_merge", 660f, 0.12f, 26f, 0.2f, 0.45f);
            _tap = Blip("sfx_tap", 880f, 0.05f, 55f, 0.12f, 0.2f);
            _win = Arpeggio("sfx_win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.1f, 0.55f, 10f, 0.26f);
            _over = Arpeggio("sfx_over", new[] { 392f, 329.63f, 261.63f, 196f }, 0.12f, 0.5f, 9f, 0.24f);

            var music = ArtLibrary.Music;
            if (music != null)
            {
                _musicSource.clip = music;
                _musicSource.Play();
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            SfxEnabled = SaveSystem.SoundEnabled;
            MusicEnabled = SaveSystem.MusicEnabled;
            ApplyMusicState(true);
        }

        // ------------------------------------------------------------------ 音乐

        public void SetMusicEnabled(bool enabled)
        {
            MusicEnabled = enabled;
            SaveSystem.MusicEnabled = enabled;
            ApplyMusicState(false);
        }

        void ApplyMusicState(bool instant)
        {
            if (_musicSource == null || _musicSource.clip == null) return;

            float target = MusicEnabled ? MusicVolume : 0f;

            if (instant)
            {
                _musicSource.volume = target;
                if (MusicEnabled && !_musicSource.isPlaying) _musicSource.Play();
                if (!MusicEnabled && _musicSource.isPlaying) _musicSource.Pause();
                return;
            }

            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeMusic(target));
        }

        IEnumerator FadeMusic(float target)
        {
            if (MusicEnabled && !_musicSource.isPlaying) _musicSource.UnPause();

            float start = _musicSource.volume;
            float duration = 0.7f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _musicSource.volume = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            _musicSource.volume = target;
            if (!MusicEnabled && _musicSource.isPlaying) _musicSource.Pause();
            _fadeRoutine = null;
        }

        // ------------------------------------------------------------------ 音效

        public void SetSfxEnabled(bool enabled)
        {
            SfxEnabled = enabled;
            SaveSystem.SoundEnabled = enabled;
        }

        public void PlaySlide()
        {
            Play(_slide, 0.5f);
        }

        public void PlayMerge()
        {
            Play(_merge, 0.6f);
        }

        public void PlaySpawn()
        {
            Play(_spawn, 0.4f);
        }

        public void PlayTap()
        {
            Play(_tap, 0.7f);
        }

        public void PlayWin()
        {
            Play(_win, 0.75f);
        }

        public void PlayOver()
        {
            Play(_over, 0.7f);
        }

        void Play(AudioClip clip, float volume)
        {
            if (!SfxEnabled || clip == null || _sfxSource == null) return;
            _sfxSource.PlayOneShot(clip, volume);
        }

        // ------------------------------------------------------------------ 合成

        static AudioClip Blip(string name, float frequency, float duration, float decay, float gain, float harmonic)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(duration * SampleRate));
            var data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = Mathf.Exp(-t * decay);
                float fadeIn = Mathf.Clamp01(t / 0.002f);

                float sample = Mathf.Sin(2f * Mathf.PI * frequency * t);
                sample += harmonic * Mathf.Sin(2f * Mathf.PI * frequency * 2f * t);

                data[i] = sample * envelope * fadeIn * gain;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Arpeggio(string name, float[] frequencies, float step, float tail, float decay, float gain)
        {
            float total = step * frequencies.Length + tail;
            int count = Mathf.Max(1, Mathf.CeilToInt(total * SampleRate));
            var data = new float[count];

            for (int n = 0; n < frequencies.Length; n++)
            {
                float start = n * step;
                int startIndex = Mathf.RoundToInt(start * SampleRate);

                for (int i = startIndex; i < count; i++)
                {
                    float t = (i - startIndex) / (float)SampleRate;
                    float envelope = Mathf.Exp(-t * decay);
                    float fadeIn = Mathf.Clamp01(t / 0.003f);
                    float sample = Mathf.Sin(2f * Mathf.PI * frequencies[n] * t);
                    sample += 0.3f * Mathf.Sin(2f * Mathf.PI * frequencies[n] * 2f * t);
                    data[i] += sample * envelope * fadeIn * gain;
                }
            }

            for (int i = 0; i < count; i++)
            {
                data[i] = Mathf.Clamp(data[i], -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
