using TMPro;
using UnityEngine;

namespace SunfallHaven.Player
{
    public class ExplorerOptions : ScriptableObject
    {
        public GameObject womanModel;
        public Sprite womanPortrait;
        public Sprite manPortrait;
        public Sprite roundedPanel;

        public TMP_FontAsset headingFont;
        public Material headingMaterial;
        public TMP_FontAsset buttonFont;
        public Material buttonMaterial;

        private const string ChoiceKey = "Sunfall.Explorer";
        public static bool UsesWoman => PlayerPrefs.GetInt(ChoiceKey, 0) == 1;
        public static ExplorerOptions Load() => Resources.Load<ExplorerOptions>("ExplorerOptions");

        public static void SaveChoice(bool woman)
        {
            PlayerPrefs.SetInt(ChoiceKey, woman ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
