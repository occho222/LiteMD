using System.IO;
using System.Text.Json;

namespace LiteMD.Services
{
    public interface IFileService
    {
        Task<string> ReadTextFileAsync(string filePath);
        Task SaveSettingsAsync<T>(string filePath, T settings);
        Task<T?> LoadSettingsAsync<T>(string filePath) where T : class;
        bool IsValidMarkdownFile(string filePath);
        string GetSettingsPath();
    }

    public class FileService : IFileService
    {
        public async Task<string> ReadTextFileAsync(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return string.Empty;

            try
            {
                return await File.ReadAllTextAsync(filePath);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        public async Task SaveSettingsAsync<T>(string filePath, T settings)
        {
            try
            {
                var directory = System.IO.Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(filePath, json);
            }
            catch (Exception)
            {
                // Log error if needed
            }
        }

        public async Task<T?> LoadSettingsAsync<T>(string filePath) where T : class
        {
            try
            {
                if (!File.Exists(filePath))
                    return null;

                var json = await File.ReadAllTextAsync(filePath);
                return JsonSerializer.Deserialize<T>(json);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public bool IsValidMarkdownFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            var extension = System.IO.Path.GetExtension(filePath).ToLower();
            return extension == ".md" || extension == ".txt";
        }

        public string GetSettingsPath()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return System.IO.Path.Combine(appDataPath, "LiteMD", "settings.json");
        }
    }
}