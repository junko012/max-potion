using System.Text.RegularExpressions;
using PKHeX.Core;
using Xunit;

namespace Exxeguttor.Tests;

// PKHeX 26 reorganizó los códigos de legalidad (29 nuevos, 21 retirados). Las plantillas de texto salen de
// PKHeX, así que este test recorre TODOS los códigos en todos los idiomas que trae y avisa si alguno queda
// con texto vacío o con marcadores {n} distintos a los del inglés.
public class LegalityMessagesPkhex26Tests
{
    private static readonly Regex Placeholder = new(@"\{(\d+)", RegexOptions.Compiled);

    private static string[] Slots(string template) =>
        Placeholder.Matches(template).Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x).ToArray();

    private static IEnumerable<LegalityCheckResultCode> Codes() =>
        Enum.GetValues<LegalityCheckResultCode>()
            .Where(c => c != LegalityCheckResultCode.External && c != LegalityCheckResultCode.FirstWithArgument
                        && c.ToString() is not ("MAX" or "Valid"));

    // Conocidos de PKHeX (ya estaban así en 25.11.07): plantilla con {0} sin argumento que la rellene.
    // AwakenedCap sí se emite (PB7 con AV sobre el máximo); OTLanguage ya no lo emite ningún verificador.
    private static readonly HashSet<LegalityCheckResultCode> KnownUnfilled =
        [LegalityCheckResultCode.AwakenedCap, LegalityCheckResultCode.OTLanguage];

    [Fact]
    public void TodosLosCodigos_TienenTextoEnTodosLosIdiomas()
    {
        var empty = new List<string>();
        foreach (var lang in GameLanguage.AllSupportedLanguages.ToArray())
        {
            var set = LegalityLocalizationSet.GetLocalization(lang);
            foreach (var code in Codes())
            {
                string text;
                try { text = code.GetTemplate(set.Lines); }
                catch (Exception e) { empty.Add($"{lang}/{code}: {e.GetType().Name}"); continue; }
                if (string.IsNullOrWhiteSpace(text)) empty.Add($"{lang}/{code}");
            }
        }
        Assert.True(empty.Count == 0, "Códigos sin texto: " + string.Join(", ", empty.Take(30)));
    }

    [Fact]
    public void LosMarcadoresDeCadaIdioma_CoincidenConLosDelIngles()
    {
        var english = LegalityLocalizationSet.GetLocalization("en");
        var bad = new List<string>();
        foreach (var lang in GameLanguage.AllSupportedLanguages.ToArray().Where(l => l != "en"))
        {
            var set = LegalityLocalizationSet.GetLocalization(lang);
            foreach (var code in Codes())
            {
                var en = Slots(code.GetTemplate(english.Lines));
                var tr = Slots(code.GetTemplate(set.Lines));
                if (!en.SequenceEqual(tr)) bad.Add($"{lang}/{code}: en=[{string.Join(",", en)}] {lang}=[{string.Join(",", tr)}]");
            }
        }
        Assert.True(bad.Count == 0, "Marcadores distintos: " + string.Join(" | ", bad.Take(20)));
    }

    [Fact]
    public void LosCodigosSinArgumento_NoTienenMarcadores()
    {
        var english = LegalityLocalizationSet.GetLocalization("en");
        var bad = Codes()
            .Where(c => c < LegalityCheckResultCode.FirstWithArgument)
            .Where(c => !KnownUnfilled.Contains(c))
            .Where(c => Slots(c.GetTemplate(english.Lines)).Length > 0)
            .ToList();
        Assert.True(bad.Count == 0, "Códigos sin argumento con {n}: " + string.Join(", ", bad));
    }
}
