using UnityEngine;

namespace SunfallHaven.UI
{
    public class SunfallArtwork : ScriptableObject
    {
        public Texture2D island, treasure, frame, machete;
        public static SunfallArtwork Current { get; private set; }
        void OnEnable() => Current = this;
        public Texture2D Get(string key)
        {
            switch (key)
            {
                case "Island": return island;
                case "Treasure": return treasure;
                case "Frame": return frame;
                case "Machete": return machete;
                default: return null;
            }
        }
    }
}
