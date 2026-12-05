using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;

public static class CredentialStore
{
    private static string GetPath()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string folder = Path.Combine(appData, "OsuChokeTracker");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "credentials.dat");

    }
    public static void Save(string id, string secret)
    {
        string text = id + "\n" + secret;
        byte[] plain = Encoding.UTF8.GetBytes(text);
        byte[] locked = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(GetPath(), locked);
    }
    public static string[]? Load()
    {
        string path = GetPath();
        if (!File.Exists(path))
        {
            return null;
        }
        try
        {
            byte[] locked = File.ReadAllBytes(path);
            byte[] plain = ProtectedData.Unprotect(locked, null, DataProtectionScope.CurrentUser);
            string text = Encoding.UTF8.GetString(plain);
            string[] parts = text.Split('\n');
            if (parts.Length !=2)
            {
                return null;
            }
            return parts;
        }
        catch
        {
            return null;
        }
    }
    public static void Delete()
    {
        File.Delete(GetPath());
    }
}