using System;
using System.Collections.Generic;
using UnityEngine;
using SpaceKitchen.Entities;

namespace SpaceKitchen.Localization
{
    /// <summary>
    /// Lightweight static localization service (no scene object required).
    /// - Loads the saved language from PlayerPrefs (falls back to the device language on first launch).
    /// - Resolves keys from LocalizationTable2D into the active language.
    /// - Raises OnLanguageChanged so dynamic UI and world texts can refresh instantly.
    /// Lookups are dictionary based and allocation free; Format() allocates only when called (event driven UI).
    /// </summary>
    public static class LocalizationManager2D
    {
        public const string PrefsKeyLanguage = "SpaceKitchen_Language";

        private static Dictionary<string, string[]> table;
        private static GameLanguage currentLanguage;
        private static bool isInitialized;

        public static event Action<GameLanguage> OnLanguageChanged;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return currentLanguage;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            // Supports "Enter Play Mode Options" with domain reload disabled.
            isInitialized = false;
            OnLanguageChanged = null;
        }

        private static void EnsureInitialized()
        {
            if (isInitialized) return;
            isInitialized = true;

            table = LocalizationTable2D.Build();

            if (PlayerPrefs.HasKey(PrefsKeyLanguage))
            {
                int saved = PlayerPrefs.GetInt(PrefsKeyLanguage, 0);
                currentLanguage = Enum.IsDefined(typeof(GameLanguage), saved) ? (GameLanguage)saved : GameLanguage.English;
            }
            else
            {
                if (Application.systemLanguage == SystemLanguage.Turkish)
                {
                    currentLanguage = GameLanguage.Turkish;
                }
                else if (Application.systemLanguage == SystemLanguage.Portuguese)
                {
                    currentLanguage = GameLanguage.Portuguese;
                }
                else
                {
                    currentLanguage = GameLanguage.English;
                }
            }
        }

        public static void SetLanguage(GameLanguage language)
        {
            EnsureInitialized();

            PlayerPrefs.SetInt(PrefsKeyLanguage, (int)language);
            PlayerPrefs.Save();

            if (currentLanguage == language) return;
            currentLanguage = language;
            OnLanguageChanged?.Invoke(currentLanguage);
        }

        /// <summary>
        /// Returns the localized string for the key. Falls back to English, then to the key itself.
        /// </summary>
        public static string Get(string key)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(key)) return string.Empty;

            if (table.TryGetValue(key, out var values))
            {
                int index = (int)currentLanguage;
                if (index < values.Length && !string.IsNullOrEmpty(values[index]))
                {
                    return values[index];
                }
                return values.Length > 0 ? values[0] : key;
            }

#if UNITY_EDITOR
            Debug.LogWarning($"[Localization] Missing key: {key}");
#endif
            return key;
        }

        public static string Format(string key, object arg0)
        {
            return string.Format(Get(key), arg0);
        }

        public static string Format(string key, object arg0, object arg1)
        {
            return string.Format(Get(key), arg0, arg1);
        }

        public static string Format(string key, object arg0, object arg1, object arg2)
        {
            return string.Format(Get(key), arg0, arg1, arg2);
        }

        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }

        public static bool HasKey(string key)
        {
            EnsureInitialized();
            return !string.IsNullOrEmpty(key) && table.ContainsKey(key);
        }

        /// <summary>
        /// Full localized dish name (e.g. "SPACE MENEMEN" / "UZAY MENEMENI").
        /// </summary>
        public static string GetDishFullName(IngredientType dish)
        {
            switch (dish)
            {
                case IngredientType.SpaceBurger: return Get("dish.burger.full");
                case IngredientType.CosmicStew: return Get("dish.stew.full");
                case IngredientType.CosmicWaffle: return Get("dish.waffle.full");
                case IngredientType.GalacticSouffle: return Get("dish.souffle.full");
                case IngredientType.StarSundae: return Get("dish.sundae.full");
                default: return Get("dish.menemen.full");
            }
        }

        /// <summary>
        /// Short localized dish name used on bubbles, notebook headers and popups (e.g. "BURGER" / "GUVEC").
        /// </summary>
        public static string GetDishShortName(IngredientType dish)
        {
            switch (dish)
            {
                case IngredientType.SpaceBurger: return Get("dish.burger.short");
                case IngredientType.CosmicStew: return Get("dish.stew.short");
                case IngredientType.CosmicWaffle: return Get("dish.waffle.short");
                case IngredientType.GalacticSouffle: return Get("dish.souffle.short");
                case IngredientType.StarSundae: return Get("dish.sundae.short");
                default: return Get("dish.menemen.short");
            }
        }

        /// <summary>
        /// Localized ingredient label for the recipe notebook rows.
        /// </summary>
        public static string GetIngredientName(IngredientType type)
        {
            switch (type)
            {
                case IngredientType.RawTomato:
                case IngredientType.SlicedTomato: return Get("ing.tomato");
                case IngredientType.RawPepper:
                case IngredientType.ChoppedPepper: return Get("ing.pepper");
                case IngredientType.RawOnion:
                case IngredientType.ChoppedOnion: return Get("ing.onion");
                case IngredientType.Egg: return Get("ing.egg");
                case IngredientType.BurgerBun: return Get("ing.bun");
                case IngredientType.BurgerPatty: return Get("ing.meat");
                case IngredientType.RawPotato:
                case IngredientType.ChoppedPotato: return Get("ing.potato");
                case IngredientType.RawStrawberry:
                case IngredientType.SlicedStrawberry: return Get("ing.strawberry");
                case IngredientType.RawBanana:
                case IngredientType.SlicedBanana: return Get("ing.banana");
                case IngredientType.RawCocoa:
                case IngredientType.CrushedCocoa: return Get("ing.cocoa");
                case IngredientType.WaffleBatter: return Get("ing.batter");
                case IngredientType.StarCream: return Get("ing.starcream");
                default: return type.ToString();
            }
        }
    }
}
