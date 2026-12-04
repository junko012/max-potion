using System.Net.Http.Headers;
using System.Text.Json;

namespace Exxeguttor.App.Services;

public enum UpdateStatus { Unknown, UpToDate, UpdateAvailable }

public sealed record UpdateCheckResult(UpdateStatus Status, string? LatestVersion = null);

/// <summary>
/// Compara la versión instalada con la última publicada en GitHub. Una sola petición HTTPS a la API pública de
/// releases (sin credenciales ni datos del usuario, solo el User-Agent estándar). Cualquier fallo (sin conexión, límite
/// de la API, respuesta rara) devuelve <see cref="UpdateStatus.Unknown"/> y la interfaz no muestra nada: la app
/// sigue funcionando offline.
/// </summary>
public static class UpdateCheck
{
    public const string LatestReleaseApi = "https://api.github.com/repos/junko012/max-potion/releases/latest";

    /// <summary>«v1.2.3» o «1.2.3» → Version. Rechaza pre-releases («1.2.0-rc1») y cualquier otra cosa.</summary>
    public static bool TryParseVersion(string? text, out Version version)
    {
        version = new Version(0, 0);
        if (string.IsNullOrWhiteSpace(text)) return false;
        var t = text.Trim();
        if (t.StartsWith('v') || t.StartsWith('V')) t = t[1..];
        var plus = t.IndexOf('+');
        if (plus >= 0) t = t[..plus];          // metadatos de build (1.1.0+abc1234)
        if (t.Contains('-')) return false;      // pre-release
        if (!Version.TryParse(t, out var v) || v.Major < 0) return false;
        version = v;
        return true;
    }

    /// <summary>Estado a partir de la versión instalada y la etiqueta de la última release.</summary>
    public static UpdateCheckResult Evaluate(string currentVersion, string? latestTag)
    {
        if (!TryParseVersion(latestTag, out var latest)) return new(UpdateStatus.Unknown);
        // Una versión instalada ilegible o de desarrollo no debe avisar: solo se avisa con certeza.
        if (!TryParseVersion(currentVersion, out var current)) return new(UpdateStatus.Unknown);
        var shown = $"{latest.Major}.{latest.Minor}.{Math.Max(latest.Build, 0)}";
        return latest > current ? new(UpdateStatus.UpdateAvailable, shown) : new(UpdateStatus.UpToDate, shown);
    }

    /// <summary>Consulta la última release. <paramref name="handler"/> solo existe para pruebas.</summary>
    public static async Task<UpdateCheckResult> CheckAsync(string currentVersion, HttpMessageHandler? handler = null,
                                                           CancellationToken ct = default)
    {
        try
        {
            using var http = handler == null ? new HttpClient() : new HttpClient(handler);
            http.Timeout = TimeSpan.FromSeconds(6);
            using var req = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApi);
            req.Headers.UserAgent.Add(new ProductInfoHeaderValue("MaxPotion", currentVersion));
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using var resp = await http.SendAsync(req, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return new(UpdateStatus.Unknown);
            await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
            var tag = doc.RootElement.TryGetProperty("tag_name", out var t) && t.ValueKind == JsonValueKind.String
                ? t.GetString() : null;
            return Evaluate(currentVersion, tag);
        }
        catch
        {
            return new(UpdateStatus.Unknown);
        }
    }
}
