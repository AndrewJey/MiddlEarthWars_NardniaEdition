using System;
using UnityEngine;

namespace Middlearth.Presentation
{
    public enum Language
    {
        Spanish,
        English,
        Portuguese,
        Japanese
    }

    /// <summary>Remembers the language the player chose. Until then the game follows the device.</summary>
    public static class LanguagePreference
    {
        public const string Key = "language";

        public static Language Load() =>
            Enum.TryParse(PlayerPrefs.GetString(Key), out Language saved) && Enum.IsDefined(typeof(Language), saved)
                ? saved
                : For(Application.systemLanguage);

        public static void Save(Language language)
        {
            PlayerPrefs.SetString(Key, language.ToString());
            PlayerPrefs.Save();
        }

        /// <summary>English is the fallback, as in the original game.</summary>
        public static Language For(SystemLanguage device)
        {
            switch (device)
            {
                case SystemLanguage.Spanish: return Language.Spanish;
                case SystemLanguage.Portuguese: return Language.Portuguese;
                case SystemLanguage.Japanese: return Language.Japanese;
                default: return Language.English;
            }
        }
    }
}
