using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SpaceKitchen.Localization
{
    /// <summary>
    /// Attach to any static label (legacy UI Text, TextMeshProUGUI or world-space TextMeshPro)
    /// to automatically display the localized string for the given key and refresh on language change.
    /// </summary>
    [DisallowMultipleComponent]
    public class LocalizedText2D : MonoBehaviour
    {
        [SerializeField] private string localizationKey;

        private Text uiText;
        private TMP_Text tmpText;
        private bool cached;

        public string Key => localizationKey;

        public void SetKey(string key)
        {
            localizationKey = key;
            Refresh();
        }

        private void CacheTargets()
        {
            if (cached) return;
            cached = true;
            uiText = GetComponent<Text>();
            tmpText = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(GameLanguage language)
        {
            Refresh();
        }

        public void Refresh()
        {
            if (string.IsNullOrEmpty(localizationKey)) return;
            CacheTargets();

            string effectiveKey = localizationKey;
            if (Managers.GameManager2D.IsSweetPlanetActive)
            {
                if (effectiveKey == "station.burger") effectiveKey = "station.waffle";
                else if (effectiveKey == "station.menemen") effectiveKey = "station.souffle";
                else if (effectiveKey == "station.stew") effectiveKey = "station.sundae";
                else if (effectiveKey == "station.chop") effectiveKey = "station.sweet_chop";
            }

            string value = LocalizationManager2D.Get(effectiveKey);
            if (uiText != null)
            {
                uiText.text = value;
                uiText.SetVerticesDirty();
                uiText.SetLayoutDirty();
            }
            if (tmpText != null) tmpText.text = value;
        }
    }
}
