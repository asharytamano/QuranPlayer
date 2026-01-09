namespace QuranPlayer.Models
{
    public sealed class SurahAudioItem
    {
        public int Surah { get; set; }
        public string Name { get; set; } = "";
        public string Meaning { get; set; } = "";
        public string File { get; set; } = "";

        public string Display => $"{Surah} - {Name} ({Meaning})";
    }
}
