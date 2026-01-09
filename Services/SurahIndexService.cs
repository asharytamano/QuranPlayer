using System;
using System.IO;
using System.Text.Json;
using QuranPlayer.Models;

namespace QuranPlayer.Services
{
    public sealed class SurahIndexService
    {
        public SurahIndex LoadFromOutputFolder()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var jsonPath = Path.Combine(baseDir, "Assets", "Data", "surah_audio_index.json");

            if (!File.Exists(jsonPath))
                throw new FileNotFoundException($"JSON index not found: {jsonPath}");

            var json = File.ReadAllText(jsonPath);

            var data = JsonSerializer.Deserialize<SurahIndex>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (data == null)
                throw new InvalidOperationException("Failed to parse surah_audio_index.json");

            return data;
        }
    }
}
