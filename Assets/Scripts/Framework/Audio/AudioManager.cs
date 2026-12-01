using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ImmortalSect.Framework.Resource;

namespace ImmortalSect.Framework.Audio
{
    /// <summary>
    /// 音频管理器（Framework/Audio）：BGM 单通道（循环 + 淡入淡出）+ SFX 池（PlayOneShot + 限流防爆音）。
    /// 资源 key：BGM = "Audio/BGM/&lt;key&gt;"，SFX = "Audio/SFX/&lt;key&gt;"（Addressables 优先，回退 Resources/Audio/）。
    /// 音量持久化 PlayerPrefs（audio_bgm / audio_sfx）。挂常驻根（Main）上。
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _bgm;
        private AudioSource _sfx;
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();
        private Coroutine _fadeRoutine;
        private float _lastSfxTime;

        /// <summary>SFX 最小间隔（秒），防止同帧连点爆音。</summary>
        private const float SfxMinInterval = 0.05f;

        /// <summary>BGM 音量（0..1）。</summary>
        public float BgmVolume { get; private set; } = 0.8f;

        /// <summary>SFX 音量（0..1）。</summary>
        public float SfxVolume { get; private set; } = 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _bgm = gameObject.AddComponent<AudioSource>();
            _bgm.loop = true;
            _bgm.playOnAwake = false;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;

            BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("audio_bgm", 0.8f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("audio_sfx", 1f));
            _bgm.volume = BgmVolume;
        }

        // ---------------- 音量 ----------------

        public void SetBgmVolume(float volume)
        {
            BgmVolume = Mathf.Clamp01(volume);
            _bgm.volume = BgmVolume;
            PlayerPrefs.SetFloat("audio_bgm", BgmVolume);
        }

        public void SetSfxVolume(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat("audio_sfx", SfxVolume);
        }

        // ---------------- BGM ----------------

        /// <summary>播放 BGM（淡入切换；同曲目播放中则忽略）。</summary>
        public void PlayBgm(string key, float fadeSeconds = 0.5f)
        {
            var clip = LoadClip("Audio/BGM/" + key);
            if (clip == null)
            {
                Debug.LogWarning("[Audio] 找不到 BGM：" + key);
                return;
            }
            if (_bgm.clip == clip && _bgm.isPlaying)
                return;

            if (_fadeRoutine != null)
                StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(SwitchBgm(clip, fadeSeconds));
        }

        public void StopBgm(float fadeSeconds = 0.5f)
        {
            if (_fadeRoutine != null)
                StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeOut(_bgm, fadeSeconds, _bgm.Stop));
        }

        // ---------------- SFX ----------------

        /// <summary>播放一次性音效（限流 + 音量缩放；缺失静默跳过）。</summary>
        public void PlaySfx(string key, float volumeScale = 1f)
        {
            if (SfxVolume <= 0f || Time.unscaledTime - _lastSfxTime < SfxMinInterval)
                return;
            var clip = LoadClip("Audio/SFX/" + key);
            if (clip == null)
                return;
            _lastSfxTime = Time.unscaledTime;
            _sfx.PlayOneShot(clip, SfxVolume * volumeScale);
        }

        // ---------------- 内部 ----------------

        private AudioClip LoadClip(string key)
        {
            if (_clipCache.TryGetValue(key, out var cached))
                return cached;
            var clip = ResourceManager.Instance != null
                ? ResourceManager.Instance.LoadAsset<AudioClip>(key)
                : Resources.Load<AudioClip>(key);
            if (clip != null)
                _clipCache[key] = clip;
            return clip;
        }

        private IEnumerator SwitchBgm(AudioClip clip, float fade)
        {
            if (_bgm.isPlaying)
                yield return FadeOut(_bgm, fade, _bgm.Stop);
            _bgm.clip = clip;
            _bgm.Play();
            yield return FadeIn(_bgm, fade);
        }

        private IEnumerator FadeOut(AudioSource source, float seconds, System.Action onDone)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = seconds <= 0f ? 0f : 1f - Mathf.Clamp01(t / seconds);
                source.volume = BgmVolume * k;
                yield return null;
            }
            source.volume = 0f;
            onDone?.Invoke();
        }

        private IEnumerator FadeIn(AudioSource source, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = seconds <= 0f ? 1f : Mathf.Clamp01(t / seconds);
                source.volume = BgmVolume * k;
                yield return null;
            }
            source.volume = BgmVolume;
        }
    }
}
