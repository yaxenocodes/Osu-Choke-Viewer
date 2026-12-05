using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

public class CoverCache
{
    private readonly HttpClient _http = new HttpClient();
    
    public async Task<string?> GetCoverPathAsync(int setId, string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string folder = Path.Combine(appData, "OsuChokeTracker", "covercache");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"{setId}.jpg");
        if (File.Exists(path))
        {
            return path;
        }
        try
        {
            byte[] bytes = await _http.GetByteArrayAsync(url);
            await File.WriteAllBytesAsync(path, bytes);
            return path;
        }
        catch
        {
            return null;
        }
    }
}