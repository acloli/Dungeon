using System;
using Dungeon.Runtime.InGame.Battle.Services;
using TFramework.Localization;

namespace Dungeon.Runtime.InGame.Battle.Model
{
    public sealed class RunMenuParam
    {
        private readonly ILocalizationService _localization;
        public bool MusicEnabled { get; }
        public bool SoundEnabled { get; }
        public Action<bool> SetMusic { get; }
        public Action<bool> SetSound { get; }

        public RunMenuParam(ILocalizationService localization, bool musicEnabled, bool soundEnabled,
            Action<bool> setMusic, Action<bool> setSound)
        {
            _localization = localization;
            MusicEnabled = musicEnabled;
            SoundEnabled = soundEnabled;
            SetMusic = setMusic;
            SetSound = setSound;
        }

        public string Text(string key, string fallback) =>
            BattleIconViewModelFactory.Localize(_localization, "run.menu." + key, fallback).Replace("\\n", "\n");
    }
}
