using System.Net;
using Exxeguttor.App.Services;
using Xunit;

namespace Exxeguttor.Tests;

public class UpdateCheckTests
{
    private sealed class FakeHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(respond());
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
        new(code) { Content = new StringContent(body) };

    [Theory]
    [InlineData("1.1.0", "v1.2.0", UpdateStatus.UpdateAvailable, "1.2.0")]
    [InlineData("1.1.0", "v1.1.1", UpdateStatus.UpdateAvailable, "1.1.1")]
    [InlineData("1.1.0", "v1.1.0", UpdateStatus.UpToDate, "1.1.0")]
    [InlineData("1.1.0", "1.0.3", UpdateStatus.UpToDate, "1.0.3")]        // build de desarrollo más nuevo que la release
    [InlineData("1.1.0+abc1234", "v1.2.0", UpdateStatus.UpdateAvailable, "1.2.0")]
    [InlineData("1.9.0", "v1.10.0", UpdateStatus.UpdateAvailable, "1.10.0")] // 10 > 9, no comparación de texto
    public void Evaluate_ComparaVersionesNumericamente(string current, string tag, UpdateStatus status, string latest)
    {
        var r = UpdateCheck.Evaluate(current, tag);
        Assert.Equal(status, r.Status);
        Assert.Equal(latest, r.LatestVersion);
    }

    [Theory]
    [InlineData("1.1.0", null)]
    [InlineData("1.1.0", "")]
    [InlineData("1.1.0", "latest")]
    [InlineData("1.1.0", "v1.2.0-rc1")]   // pre-release: nunca se avisa
    [InlineData("?", "v1.2.0")]            // versión instalada ilegible
    public void Evaluate_ConDatosRarosNoDiceNada(string current, string? tag) =>
        Assert.Equal(UpdateStatus.Unknown, UpdateCheck.Evaluate(current, tag).Status);

    [Fact]
    public async Task CheckAsync_LeeLaEtiquetaDeLaRelease()
    {
        var r = await UpdateCheck.CheckAsync("1.1.0", new FakeHandler(() => Json("{\"tag_name\":\"v1.2.0\"}")));
        Assert.Equal(UpdateStatus.UpdateAvailable, r.Status);
        Assert.Equal("1.2.0", r.LatestVersion);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]          // límite de la API de GitHub
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task CheckAsync_ConErrorHttpNoDiceNada(HttpStatusCode code)
    {
        var r = await UpdateCheck.CheckAsync("1.1.0", new FakeHandler(() => Json("{}", code)));
        Assert.Equal(UpdateStatus.Unknown, r.Status);
    }

    [Fact]
    public async Task CheckAsync_SinConexionNoDiceNada()
    {
        var r = await UpdateCheck.CheckAsync("1.1.0", new FakeHandler(() => throw new HttpRequestException("offline")));
        Assert.Equal(UpdateStatus.Unknown, r.Status);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("{\"tag_name\":42}")]
    public async Task CheckAsync_ConRespuestaRaraNoDiceNada(string body)
    {
        var r = await UpdateCheck.CheckAsync("1.1.0", new FakeHandler(() => Json(body)));
        Assert.Equal(UpdateStatus.Unknown, r.Status);
    }
}
