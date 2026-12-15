using TFramework.Audio;
using UnityEngine;

namespace Dungeon.Runtime.Common.UI.Controls
{
    public interface IAudioToggleService
    {
        bool MusicEnabled { get; }
        bool SoundEnabled { get; }
        void SetMusic(bool enabled);
        void SetSound(bool enabled);
    }

    /// <summary>
    /// 音量の単独値は現行の JSON 保存で復元できないため、オン・オフは端末設定に保持する
    /// </summary>
    public sealed class AudioToggleService : IAudioToggleService
    {
        private const string MusicKey = "NekoRelic.Audio.MusicEnabled";
        private const string SoundKey = "NekoRelic.Audio.SoundEnabled";
        private readonly IAudioService _audio;
        private readonly AudioModuleSettings _settings;

        public bool MusicEnabled => PlayerPrefs.GetInt(MusicKey, 1) != 0;
        public bool SoundEnabled => PlayerPrefs.GetInt(SoundKey, 1) != 0;

        public AudioToggleService(IAudioService audio, AudioModuleSettings settings)
        {
            _audio = audio;
            _settings = settings;
            if (PlayerPrefs.HasKey(MusicKey)) Apply(AudioLayer.BGM, MusicEnabled);
            if (PlayerPrefs.HasKey(SoundKey)) Apply(AudioLayer.SE, SoundEnabled);
        }

        public void SetMusic(bool enabled) => Change(MusicKey, AudioLayer.BGM, enabled);
        public void SetSound(bool enabled) => Change(SoundKey, AudioLayer.SE, enabled);

        private void Change(string key, AudioLayer layer, bool enabled)
        {
            Apply(layer, enabled);
            PlayerPrefs.SetInt(key, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void Apply(AudioLayer layer, bool enabled)
        {
            float volume = layer == AudioLayer.BGM ? _settings.DefaultBgmVolume : _settings.DefaultSeVolume;
            _audio.SetVolume(layer, enabled ? volume : 0);
        }
    }
}
