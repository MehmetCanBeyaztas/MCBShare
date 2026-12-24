namespace MCBShare.Core;

/// <summary>HTTP Shortcuts uygulamasının içe aktaracağı ayarı kısa ömürlü bir kodla verir.</summary>
internal sealed class AndroidSetup(TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    // Kimlikler sabittir: kurulum yinelenince eski kısayol güncellenir, ikincisi eklenmez.
    private const string CategoryId = "6d3b0f1e-5a53-4c0b-9b0e-6d1f0a7c5e01";
    private const string ShortcutId = "6d3b0f1e-5a53-4c0b-9b0e-6d1f0a7c5e02";

    private readonly Dictionary<string, (string Key, string Name, string Message, DateTimeOffset ExpiresAt)> _codes = [];
    private readonly Lock _lock = new();

    public string Create(string key, string shortcutName, string sentMessage)
    {
        var code = Secrets.NewCode(20);
        var now = time.GetUtcNow();
        lock (_lock)
        {
            foreach (var old in _codes.Where(c => c.Value.ExpiresAt <= now).Select(c => c.Key).ToList()) _codes.Remove(old);
            _codes[code] = (key, shortcutName, sentMessage, now + Lifetime);
        }
        return code;
    }

    public object? BuildImport(string code, string host)
    {
        (string Key, string Name, string Message, DateTimeOffset ExpiresAt) entry;
        lock (_lock)
        {
            if (!_codes.TryGetValue(code, out entry) || entry.ExpiresAt <= time.GetUtcNow()) return null;
        }
        return new
        {
            // HTTP Shortcuts 3.28 ve sonrası bu sürümü okur; yenileri kendisi yükseltir.
            version = 90,
            categories = new[]
            {
                new
                {
                    id = CategoryId,
                    name = "MCBShare",
                    shortcuts = new[]
                    {
                        new
                        {
                            id = ShortcutId,
                            name = entry.Name,
                            iconName = "flat_color_upload",
                            method = "POST",
                            url = $"http://{host}/upload",
                            // Büyük dosyada PC yanıtı ancak dosya bitince verir.
                            timeout = 600_000,
                            requestBodyType = "form_data",
                            headers = new[] { new { key = "X-MCB-Key", value = entry.Key } },
                            parameters = new[]
                            {
                                new { key = "file", type = "file", fileUploadOptions = new { fileUploadType = "file_picker_multi" } },
                            },
                            responseHandling = new
                            {
                                uiType = "toast",
                                successOutput = "message",
                                successMessage = entry.Message,
                                failureOutput = "simple",
                            },
                        },
                    },
                },
            },
        };
    }
}
