using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Text.Json;
using System.Collections.Generic;



public class OsuApi
{
    private readonly HttpClient _http = new HttpClient();
    public async Task<string> GetTokenAsync(string clientId, string clientSecret)
    {
        string url = "https://osu.ppy.sh/oauth/token";
        var body = new
        {
            client_id = clientId,
            client_secret = clientSecret,
            grant_type = "client_credentials",
            scope = "public"
        };
        string json = JsonSerializer.Serialize(body);
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        HttpResponseMessage response = await _http.PostAsync(url, content);
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception("Osu! rejected the Client ID or Secret. Check them and try again");
        }
        string text = await response.Content.ReadAsStringAsync();
        return
        JsonDocument.Parse(text).RootElement.GetProperty("access_token").GetString();

    }
    public async Task<UserInfo> GetUserAsync(string token, string username)
    {
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        string url = $"https://osu.ppy.sh/api/v2/users/@{Uri.EscapeDataString(username)}";
        HttpResponseMessage response = await _http.GetAsync(url);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new Exception("User not found. Check the username and try again.");
        }
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception("Osu! could not look up that user. Try again");
        }
        string text = await response.Content.ReadAsStringAsync();
        JsonElement root = JsonDocument.Parse(text).RootElement;
        UserInfo user = new UserInfo();
        user.Id = root.GetProperty("id").GetInt32();
        user.Pp = root.GetProperty("statistics").GetProperty("pp").GetDouble();
        return user;
        
    }
    public async Task<string> GetScoresTextAsync(string token, int userId, int offset)
    {
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        string url = $"https://osu.ppy.sh/api/v2/users/{userId}/scores/best?legacy_only=0&include_fails=0&mode=osu&limit=100&offset={offset}";
        HttpResponseMessage response = await _http.GetAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception("Scores can not be retrieved.");
        }
        return await response.Content.ReadAsStringAsync();
    }
    public async Task<List<Play>> GetTopPlaysAsync(string token, int userId)
    {
        string first = await GetScoresTextAsync(token, userId, 0);
        string second = await GetScoresTextAsync(token, userId, 100);
        List<Play> firstPlays = JsonSerializer.Deserialize<List<Play>>(first) ?? new List<Play>();
        List<Play> secondPlays = JsonSerializer.Deserialize<List<Play>>(second) ?? new List<Play>();
        firstPlays.AddRange(secondPlays);
        return firstPlays;        
    }
}