using System.Text.RegularExpressions;
using System.Text.Json;

using TxModel;


var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();


var files = new Dictionary<int, string>();
var pattern = new Regex(@"mock-(\d+)\.json");
foreach (var f in Directory.EnumerateFiles(app.Configuration["MockDataFolder"] ?? throw new Exception("MockDataFolder is required in appsettings."), "mock*.json"))
{
    var m = pattern.Match(f);
    if (!m.Success)
    {
        continue;
    }
    
    files[int.Parse(m.Groups[1].Value)] = f;
}

var off = files.Keys.Min();

app.MapGet("/snapshots", async () => {
    var current = off;
    if (++off > files.Keys.Max())
    {
        off = files.Keys.Min();
    }
    await using var stream = File.OpenRead(files[current]);
    return await JsonSerializer.DeserializeAsync<List<POSTransaction>>(stream);
});

app.Run();
