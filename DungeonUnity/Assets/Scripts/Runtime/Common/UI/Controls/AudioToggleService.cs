using System.Threading;
using Cysharp.Threading.Tasks;
using TFramework.Audio;
using TFramework.SaveData;

namespace Dungeon.Runtime.Common.UI.Controls
{
    /// <summary>
    /// ミキサー未設定でも音声サービスが保存した音量からスイッチを復元する
    /// </summary>
    public sealed class AudioToggleService
    {
        private readonly IAudioService _audio;
        private readonly ISaveDataService _save;
        private readonly AudioModuleSettings _settings;
        private bool _loaded;
        private float _musicVolume;
        private float _soundVolume;

        public bool MusicEnabled { get; private set; }
        public bool SoundEnabled { get; private set; }

        public AudioToggleService(IAudioService audio, ISaveDataService save, AudioModuleSettings settings)
        {
            _audio = audio;
            _save = save;
            _settings = settings;
        }

        public async UniTask LoadAsync(CancellationToken ct)
        {
            if (_loaded) return;
            float music = await _save.LoadAsync("Audio.Volume.BGM", _settings.DefaultBgmVolume, ct);
            float sound = await _save.LoadAsync("Audio.Volume.SE", _settings.DefaultSeVolume, ct);
            MusicEnabled = music > 0;
            SoundEnabled = sound > 0;
            _musicVolume = MusicEnabled ? music : _settings.DefaultBgmVolume;
            _soundVolume = SoundEnabled ? sound : _settings.DefaultSeVolume;
            _loaded = true;
        }

        public void SetMusic(bool enabled)
        {
            _audio.SetVolume(AudioLayer.BGM, enabled ? _musicVolume : 0);
            MusicEnabled = enabled;
        }

        public void SetSound(bool enabled)
        {
            _audio.SetVolume(AudioLayer.SE, enabled ? _soundVolume : 0);
            SoundEnabled = enabled;
        }
    }
}
