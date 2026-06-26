using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using DietDiary;

var builder = WebApplication.CreateBuilder(args);


var port = Environment.GetEnvironmentVariable("PORT") ?? "3000";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));


var dataDir = Environment.GetEnvironmentVariable("DIETDIARY_DATA")
              ?? Path.Combine(Directory.GetCurrentDirectory(), "data");
var store = new DataStore(dataDir);

var app = builder.Build();
app.UseCors();


app.UseDefaultFiles();
app.UseStaticFiles();

Console.WriteLine($"[DietDiary] Данные хранятся в: {Path.GetFullPath(dataDir)}");
Console.WriteLine($"[DietDiary] Сервер слушает: http://localhost:{port}");


static string? User(HttpRequest r)
{
    var raw = r.Headers["X-User"].ToString();
    if (string.IsNullOrWhiteSpace(raw)) return null;
    var clean = DataStore.SanitizeUser(raw);
    return string.IsNullOrEmpty(clean) ? null : clean;
}


static IResult Raw(string json) => Results.Content(json, "application/json; charset=utf-8");


static IResult NoUser() => Results.Json(new { error = "X-User header required" }, statusCode: 400);


static async Task<string> ReadBody(HttpRequest r)
{
    using var sr = new StreamReader(r.Body, Encoding.UTF8);
    return await sr.ReadToEndAsync();
}


static bool TryParse(string s, out JsonNode? node)
{
    try { node = JsonNode.Parse(string.IsNullOrWhiteSpace(s) ? "null" : s); return true; }
    catch { node = null; return false; }
}


static string Str(JsonObject o, string key)
{
    var v = o[key];
    if (v is null) return "";
    try { return v.GetValue<string>(); }
    catch { return v.ToString(); }
}


app.MapGet("/api/products", (HttpRequest r) =>
{
    var u = User(r);
    return u is null ? NoUser() : Raw(store.GetProducts(u));
});

app.MapPost("/api/products/batch", async (HttpRequest r) =>
{
    var u = User(r); if (u is null) return NoUser();
    var body = await ReadBody(r);
    if (!TryParse(body, out _)) return Results.BadRequest(new { error = "invalid JSON" });
    store.SaveProducts(u, body);
    return Results.Ok(new { ok = true });
});

app.MapGet("/api/entries", (HttpRequest r) =>
{
    var u = User(r);
    return u is null ? NoUser() : Raw(store.GetEntries(u));
});

app.MapPost("/api/entries/batch", async (HttpRequest r) =>
{
    var u = User(r); if (u is null) return NoUser();
    var body = await ReadBody(r);
    if (!TryParse(body, out var node) || node is not JsonObject obj)
        return Results.BadRequest(new { error = "expected JSON object" });
    store.SaveEntries(u, obj);
    return Results.Ok(new { ok = true });
});

app.MapGet("/api/goal", (HttpRequest r) =>
{
    var u = User(r);
    return u is null ? NoUser() : Raw(store.GetGoal(u));
});

app.MapPost("/api/goal", async (HttpRequest r) =>
{
    var u = User(r); if (u is null) return NoUser();
    var body = await ReadBody(r);
    if (!TryParse(body, out _)) return Results.BadRequest(new { error = "invalid JSON" });
    store.SaveGoal(u, body);
    return Results.Ok(new { ok = true });
});

app.MapGet("/api/diets", (HttpRequest r) =>
{
    var u = User(r);
    return u is null ? NoUser() : Raw(store.GetDiets(u));
});

app.MapPost("/api/diets/batch", async (HttpRequest r) =>
{
    var u = User(r); if (u is null) return NoUser();
    var body = await ReadBody(r);
    if (!TryParse(body, out _)) return Results.BadRequest(new { error = "invalid JSON" });
    store.SaveDiets(u, body);
    return Results.Ok(new { ok = true });
});


app.MapGet("/api/water", (HttpRequest r) =>
{
    var u = User(r);
    return u is null ? NoUser() : Raw(store.GetWater(u));
});

app.MapPost("/api/water", async (HttpRequest r) =>
{
    var u = User(r); if (u is null) return NoUser();
    var body = await ReadBody(r);
    if (!TryParse(body, out _)) return Results.BadRequest(new { error = "invalid JSON" });
    store.SaveWater(u, body);
    return Results.Ok(new { ok = true });
});

app.MapGet("/api/profile", (HttpRequest r) =>
{
    var u = User(r); if (u is null) return NoUser();
    var p = store.GetProfile(u);
    return p is null ? Results.NotFound(new { error = "no profile" }) : Raw(p);
});

app.MapPost("/api/profile", async (HttpRequest r) =>
{
    var u = User(r); if (u is null) return NoUser();
    var body = await ReadBody(r);
    if (!TryParse(body, out _)) return Results.BadRequest(new { error = "invalid JSON" });
    store.SaveProfile(u, body);
    return Results.Ok(new { ok = true });
});

app.MapPost("/api/support", async (HttpRequest r, IConfiguration cfg) =>
{
    var body = await ReadBody(r);
    if (!TryParse(body, out var node) || node is not JsonObject obj)
        return Results.BadRequest(new { error = "expected JSON object" });

    var title    = Str(obj, "title").Trim();
    var category = Str(obj, "category").Trim();
    var message  = Str(obj, "message");
    var username = Str(obj, "username").Trim();

    if (string.IsNullOrEmpty(title))    return Results.BadRequest(new { error = "title required" });
    if (string.IsNullOrEmpty(category)) return Results.BadRequest(new { error = "category required" });
    if (message.Trim().Length < 50)     return Results.BadRequest(new { error = "message too short (min 50 chars)" });

    var id = Guid.NewGuid().ToString();
    obj["id"] = id;
    obj["createdAt"] = DateTime.UtcNow.ToString("o");
    store.SaveTicket(id, obj.ToJsonString());

    
    var tgToken  = cfg["Telegram:BotToken"];
    var tgChatId = cfg["Telegram:ChatId"];
    if (!string.IsNullOrWhiteSpace(tgToken) && !string.IsNullOrWhiteSpace(tgChatId))
    {
        var text = $"Новое обращение\nПользователь: {username}\nТема: {title}\nКатегория: {category}\n\n{message}";
        try
        {
            using var http = new HttpClient();
            await http.PostAsJsonAsync(
                $"https://api.telegram.org/bot{tgToken}/sendMessage",
                new { chat_id = tgChatId, text });
        }
        catch {  }
    }

    return Results.Created($"/api/support/{id}", new { id });
});

app.MapGet("/api/barcode/{barcode}", async (string barcode) =>
{
    
    var clean = System.Text.RegularExpressions.Regex.Replace(barcode, "[^0-9]", "");
    if (clean.Length == 0) return Results.BadRequest(new { error = "invalid barcode" });

    var url = $"http://dietagram.com/Russian/barcodes/{clean}";
    try
    {
        using var http = new HttpClient();
        http.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        http.Timeout = TimeSpan.FromSeconds(10);
        var html = await http.GetStringAsync(url);

        
        var containerMatch = System.Text.RegularExpressions.Regex.Match(
            html,
            @"class=""dish_list__item__container__[^""]*""[^>]*>(.*?)</div>",
            System.Text.RegularExpressions.RegexOptions.Singleline
        );
        if (!containerMatch.Success)
            return Results.NotFound(new { error = "product not found" });

        var block = containerMatch.Groups[1].Value;

       
        var nameMatch = System.Text.RegularExpressions.Regex.Match(
            html,
            @"class=""dish_list__itemTitle__[^""]*""[^>]*>(.*?)<",
            System.Text.RegularExpressions.RegexOptions.Singleline
        );
        if (!nameMatch.Success)
            nameMatch = System.Text.RegularExpressions.Regex.Match(html, @"<title>(.*?)(?:\s*[\|—–-].*?)?</title>", System.Text.RegularExpressions.RegexOptions.Singleline);
        var name = nameMatch.Success
            ? System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(nameMatch.Groups[1].Value, "<[^>]+>", "").Trim())
            : "";

       
        double ParseNutr(string label)
        {
            var m = System.Text.RegularExpressions.Regex.Match(
                block,
                label + @"[:\s]*([\d.,]+)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            );
            if (!m.Success) return 0;
            return double.TryParse(m.Groups[1].Value.Replace(',', '.'),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
        }

        var prot = ParseNutr("Protein");
        var fat  = ParseNutr("Fat");
        var carb = ParseNutr("Carbs");
        
        var calMatch = System.Text.RegularExpressions.Regex.Match(
            block, @"(?:Calori(?:es|c value)|Калори[ий])[:\s]*([\d.,]+)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        double cal;
        if (calMatch.Success && double.TryParse(calMatch.Groups[1].Value.Replace(',', '.'),
                System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var cv))
            cal = cv;
        else
            cal = Math.Round(prot * 4 + fat * 9 + carb * 4);

        return Results.Json(new { name, cal, prot, fat, carb });
    }
    catch (Exception ex)
    {
        return Results.Problem("Ошибка при запросе к dietagram.com: " + ex.Message);
    }
});

app.Run();