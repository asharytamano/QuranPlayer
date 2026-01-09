using System.Collections.Generic;

namespace QuranPlayer.Models
{
    public sealed class SurahIndex
    {
        public string AppTitle { get; set; } = "Qur'an Player";
        public string AppSubtitle { get; set; } = "With Maranao Voice-Over";
        public string AudioBasePath { get; set; } = "Assets/Audio";
        public string Footer { get; set; } = "";
        public List<SurahAudioItem> Surahs { get; set; } = new();
    }
}
