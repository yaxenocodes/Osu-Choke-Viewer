using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

public class MapCache
{
private readonly HttpClient _http = new HttpClient();

public async Task<string> GetMapPathAsync(int beatmapId)
{
    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    string folder = Path.Combine(appData, "OsuChokeTracker", "mapcache");
    Directory.CreateDirectory(folder);
    string path = Path.Combine(folder, $"{beatmapId}.osu");
    if(File.Exists(path))
        {
            return path;
        }
        HttpResponseMessage response = await
        _http.GetAsync($"https://osu.ppy.sh/osu/{beatmapId}");

        if(!response.IsSuccessStatusCode)
        {
            throw new Exception($"Could not download map {beatmapId}. Status: {response.StatusCode}");
        }
        string text = await response.Content.ReadAsStringAsync();
        await File.WriteAllTextAsync(path, text);
        await Task.Delay(600);
        return path;
}  
}

