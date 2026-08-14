using System;
using MKG.Sudoku.Core;
using UnityEngine;

namespace MKG.Sudoku.Services
{
    /// <summary>
    /// 可选音频适配器。Web 版用 WebAudio 合成音符；这里保留同样的
    /// 行为钩子（音乐 / 音效开关），并对每个调用做保护，使未分配
    /// AudioClip 时游戏可静音运行。把名为 place、mark、mistake、hint、
    /// win、lose 的剪辑放进 Resources/Audio（名称与常量一致）即可启用音效。
    /// </summary>
    public sealed class AudioManager : IDisposable
    {
        private const string ClipPath = "Audio/{0}";
        private const string MusicClipName = "gameplay-loop";

        private readonly Preferences _settings;
        private AudioSource _source;
        private AudioClip _musicClip;
        private bool _musicEnabled;
        private bool _disposed;

        public AudioManager(Preferences settings)
        {
            _settings = settings;
            _settings.LanguageChanged += OnSettingsChanged;
        }

        private AudioSource Source
        {
            get
            {
                if (_source == null && !_disposed)
                {
                    var go = new GameObject("AudioManager");
                    _source = go.AddComponent<AudioSource>();
                    _source.playOnAwake = false;
                    _source.spatialBlend = 0f;
                    UnityEngine.Object.DontDestroyOnLoad(go);
                }

                return _source;
            }
        }

        private void OnSettingsChanged()
        {
            // 预留：响应音乐 / 音效偏好变更。
        }

        public void PlayPlace()
        {
            Play("place");
        }

        public void PlayMark()
        {
            Play("mark");
        }

        public void PlayMistake()
        {
            Play("mistake");
        }

        public void PlayHint()
        {
            Play("hint");
        }

        public void PlayWin()
        {
            Play("win");
        }

        public void PlayLose()
        {
            Play("lose");
        }

        private void Play(string clipName)
        {
            if (_disposed || !_settings.Current.sound)
            {
                return;
            }

            AudioClip clip = Resources.Load<AudioClip>(string.Format(ClipPath, clipName));
            if (clip == null)
            {
                return;
            }

            AudioSource source = Source;
            if (source == null)
            {
                return;
            }

            source.PlayOneShot(clip);
        }

        /// <summary>
        /// 启动全局背景音乐循环（gameplay-loop.ogg）。
        /// 当剪辑缺失或音乐偏好关闭时不做任何事。
        /// </summary>
        public void PlayMusic()
        {
            if (_disposed)
            {
                return;
            }

            _musicEnabled = _settings.Current.music;
            EnsureMusicClip();
            ApplyMusicState();
        }

        /// <summary>静音 / 取消静音背景音乐循环。</summary>
        public void SetMusicEnabled(bool enabled)
        {
            _musicEnabled = enabled;
            EnsureMusicClip();
            ApplyMusicState();
        }

        private void EnsureMusicClip()
        {
            if (_musicClip == null)
            {
                _musicClip = Resources.Load<AudioClip>(string.Format(ClipPath, MusicClipName));
            }
        }

        private void ApplyMusicState()
        {
            if (_disposed || _musicClip == null)
            {
                return;
            }

            AudioSource source = Source;
            if (source == null)
            {
                return;
            }

            if (_musicEnabled)
            {
                if (source.clip != _musicClip)
                {
                    source.clip = _musicClip;
                }

                source.loop = true;
                source.volume = 1f;
                if (!source.isPlaying)
                {
                    source.Play();
                }
            }
            else if (source.isPlaying)
            {
                source.Stop();
            }
        }

        public void Dispose()
        {
            _disposed = true;
            if (_settings != null)
            {
                _settings.LanguageChanged -= OnSettingsChanged;
            }

            if (_source != null)
            {
                UnityEngine.Object.Destroy(_source.gameObject);
                _source = null;
            }
        }
    }
}
