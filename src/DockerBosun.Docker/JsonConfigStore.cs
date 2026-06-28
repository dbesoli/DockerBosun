using System;
using System.IO;
using System.Text.Json;
using DockerBosun.Core.Configuration;

namespace DockerBosun.Docker
{
    /// <summary>Persists <see cref="ClusterFile"/> as indented JSON on disk.</summary>
    public sealed class JsonConfigStore : IConfigStore
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly string _path;

        public JsonConfigStore(string path)
        {
            _path = path;
        }

        public ClusterFile Load()
        {
            if (!File.Exists(_path))
            {
                return new ClusterFile();
            }

            string json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<ClusterFile>(json, Options) ?? new ClusterFile();
        }

        public void Save(ClusterFile file)
        {
            string resolvedPath = Path.GetFullPath(_path);
            string? directory = Path.GetDirectoryName(resolvedPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Write to a temp file in the same directory so the final move is on the same volume (atomic rename).
            string tempPath = resolvedPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            string json = JsonSerializer.Serialize(file, Options);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, resolvedPath, overwrite: true);
        }
    }
}
