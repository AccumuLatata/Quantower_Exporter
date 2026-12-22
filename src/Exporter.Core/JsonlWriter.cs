using System.Text.Json;

namespace Exporter.Core;

public sealed class JsonlWriter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly object _gate = new();
    private readonly string _path;

    public JsonlWriter(string path)
    {
        _path = path;
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
    }

    public string PathOnDisk => _path;

    public void Append(CombinedRow row)
    {
        string line = JsonSerializer.Serialize(row, Options);
        lock (_gate)
            File.AppendAllText(_path, line + Environment.NewLine);
    }
}
