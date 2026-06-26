using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace DietDiary;

public sealed class DataStore
{
    private readonly string _root;

    public DataStore(string root)
    {
        _root = root;
        Directory.CreateDirectory(_root);
        Directory.CreateDirectory(TicketsDir());
    }

    public static string SanitizeUser(string? raw) =>
        Regex.Replace(raw ?? string.Empty, "[^A-Za-z0-9_-]", string.Empty);

   
    private static string SanitizeDate(string? raw) =>
        Regex.Replace(raw ?? string.Empty, "[^0-9-]", string.Empty);

    
    private string UserDir(string user)
    {
        var dir = Path.Combine(_root, "users", user);
        Directory.CreateDirectory(Path.Combine(dir, "entries"));
        return dir;
    }

    private string TicketsDir()
    {
        var dir = Path.Combine(_root, "tickets");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string ReadOr(string path, string fallback) =>
        File.Exists(path) ? File.ReadAllText(path) : fallback;

    public string GetProducts(string u) => ReadOr(Path.Combine(UserDir(u), "products.json"), "[]");
    public void   SaveProducts(string u, string rawJson) =>
        File.WriteAllText(Path.Combine(UserDir(u), "products.json"), rawJson);

    
    public string GetDiets(string u) => ReadOr(Path.Combine(UserDir(u), "diets.json"), "[]");
    public void   SaveDiets(string u, string rawJson) =>
        File.WriteAllText(Path.Combine(UserDir(u), "diets.json"), rawJson);

   
    public string GetGoal(string u) => ReadOr(Path.Combine(UserDir(u), "goal.json"), "{\"goal\":0}");
    public void   SaveGoal(string u, string rawJson) =>
        File.WriteAllText(Path.Combine(UserDir(u), "goal.json"), rawJson);

    
    public string GetWater(string u) => ReadOr(Path.Combine(UserDir(u), "water.json"), "{}");
    public void   SaveWater(string u, string rawJson) =>
        File.WriteAllText(Path.Combine(UserDir(u), "water.json"), rawJson);

  
    public string? GetProfile(string u)
    {
        var p = Path.Combine(UserDir(u), "profile.json");
        return File.Exists(p) ? File.ReadAllText(p) : null;
    }
    public void SaveProfile(string u, string rawJson) =>
        File.WriteAllText(Path.Combine(UserDir(u), "profile.json"), rawJson);

    public string GetEntries(string u)
    {
        var dir = Path.Combine(UserDir(u), "entries");
        var obj = new JsonObject();
        foreach (var f in Directory.GetFiles(dir, "*.json").OrderBy(x => x))
        {
            var date = Path.GetFileNameWithoutExtension(f);
            try { obj[date] = JsonNode.Parse(File.ReadAllText(f)); }
            catch {}
        }
        return obj.ToJsonString();
    }

   
    public void SaveEntries(string u, JsonObject body)
    {
        var dir = Path.Combine(UserDir(u), "entries");
        foreach (var f in Directory.GetFiles(dir, "*.json")) File.Delete(f);

        foreach (var kv in body)
        {
            var date = SanitizeDate(kv.Key);
            if (string.IsNullOrEmpty(date)) continue;
            var value = kv.Value?.ToJsonString() ?? "[]";
            File.WriteAllText(Path.Combine(dir, date + ".json"), value);
        }
    }

    public void SaveTicket(string id, string rawJson) =>
        File.WriteAllText(Path.Combine(TicketsDir(), id + ".json"), rawJson);
}
