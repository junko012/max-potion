using System.Linq;
using System.Reflection;
using Exxeguttor.App.Services;
using PKHeX.Core;
using Xunit;

namespace Exxeguttor.Tests;

// Crear Pokémon en Legends: Z-A: especies del Pokédex de Kalos que antes salían con alertas de
// ilegalidad (ver CHANGELOG / SpeciesGameAvailability) y el caso Zygarde. Con PKHeX.Core 25.x solo era
// legal en la forma 2 (jefe de misión); con 26.x las formas 0 a 3 son legales en Z-A.
public class ZaCreationLegalityTests
{
    private static PokemonService ServiceFor(SaveFile save)
    {
        var saveService = new SaveFileService();
        typeof(SaveFileService)
            .GetField("_currentSave", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(saveService, save);
        return new PokemonService(saveService);
    }

    private static PKM Build(int species)
    {
        var save = BlankSaveFile.Get(GameVersion.ZA, "TEST", LanguageID.English);
        return ServiceFor(save).BuildPokemon(species);
    }

    [Theory]
    [InlineData(13)]    // Weedle
    [InlineData(15)]    // Beedrill
    [InlineData(65)]    // Alakazam
    [InlineData(68)]    // Machamp
    [InlineData(681)]   // Aegislash
    [InlineData(716)]   // Xerneas
    [InlineData(780)]   // Drampa
    public void EspeciesDeKalos_SalenLegales(int species)
    {
        // El constructor tiene azar (PID, naturaleza): hasta 3 intentos, como el resto de tests.
        var legal = Enumerable.Range(0, 3).Any(_ => new LegalityAnalysis(Build(species)).Valid);
        Assert.True(legal, $"{species} no sale legal en Z-A");
    }

    [Fact]
    public void Zygarde_SaleLegalEnFormaBase()
    {
        // PKHeX 26 acepta Zygarde en forma 0 (50%) en Z-A, así que ya no hace falta forzar la forma 2.
        var pk = Build(718);
        Assert.Equal(0, pk.Form);
        Assert.True(new LegalityAnalysis(pk).Valid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Zygarde_CadaFormaOfrecidaSaleLegal(int form)
    {
        var save = BlankSaveFile.Get(GameVersion.ZA, "TEST", LanguageID.English);
        var pk = ServiceFor(save).BuildPokemon(718, (byte)form);
        Assert.Equal(form, pk.Form);
        Assert.True(new LegalityAnalysis(pk).Valid, $"Zygarde forma {form} sale ilegal en Z-A");
    }

    [Theory]
    [InlineData(718, 5)]   // Mega Zygarde
    [InlineData(658, 3)]   // Mega Greninja
    public void ComboForma_NoOfreceLasMegas(int species, int megaForm)
    {
        var save = BlankSaveFile.Get(GameVersion.ZA, "TEST", LanguageID.English);
        var pk = save.BlankPKM;
        pk.Species = (ushort)species;
        pk.Version = save.Version;
        var forms = PokemonService.GetSelectableForms(pk, GameInfo.GetStrings("en"));
        Assert.True(forms == null || forms.All(f => f.Index != megaForm), $"{species}: el combo ofrece la forma Mega {megaForm}");
    }

    [Fact]
    public void ComboForma_Zygarde_SoloOfreceFormasLegalesParaZA()
    {
        // PKHeX 26: las formas 0 a 3 son legales en Z-A. Las formas 4 y 5 (Completo y Mega) no se ofrecen.
        var pk = Build(718);
        var forms = PokemonService.GetSelectableForms(pk, GameInfo.GetStrings("en"));
        Assert.NotNull(forms);
        var idx = forms!.Select(f => (int)f.Index).ToList();
        Assert.True(idx.Contains(0) && idx.Contains(1), "Zygarde: faltan las formas Aura Break");
        Assert.True(idx.Contains(2) && idx.Contains(3), "Zygarde: faltan las formas Poder Construcción");
        Assert.True(!idx.Contains(4) && !idx.Contains(5), "Zygarde: el combo ofrece formas que dejan el Pokémon ilegal en Z-A");
    }

    [Fact]
    public void ComboForma_Greninja_NoOfreceAshEnZA()
    {
        var forms = PokemonService.GetSelectableForms(Build(658), GameInfo.GetStrings("en"));
        Assert.True(forms == null, "Greninja: el combo ofrece Ash en Z-A");
    }
}
