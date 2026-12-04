using System.Reflection;
using Exxeguttor.App.Services;
using PKHeX.Core;
using Xunit;

namespace Exxeguttor.Tests;

// Roturas silenciosas al pasar a PKHeX.Core 26: compilaban igual pero el campo desaparecía o daba 0.
//   - Los BP de Esmeralda pasaron de SAV3E.BP a SAV3E.SmallBlock.BP (el campo se ocultaba).
//   - SAV4.Badges pasó de int a byte (el cast directo a int fallaba y la UI mostraba 0 medallas).
public class TrainerServicePkhex26Tests
{
    private static TrainerService ServiceFor(SaveFile save)
    {
        var saveService = new SaveFileService();
        typeof(SaveFileService)
            .GetField("_currentSave", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(saveService, save);
        return new TrainerService(saveService);
    }

    [Fact]
    public void Esmeralda_LeeYEscribeLosBP()
    {
        var save = BlankSaveFile.Get(GameVersion.E, "TEST", LanguageID.English);
        var service = ServiceFor(save);
        Assert.Equal(0, service.GetTrainerInfo().BattlePoints);

        service.ApplyEdits(null, null, null, null, null, null, 1234);

        Assert.Equal(1234, ((SAV3E)save).SmallBlock.BP);
        Assert.Equal(1234, service.GetTrainerInfo().BattlePoints);
    }

    [Theory]
    [InlineData(GameVersion.D)]
    [InlineData(GameVersion.Pt)]
    [InlineData(GameVersion.HG)]
    public void Gen4_CuentaLasMedallas(GameVersion version)
    {
        var save = BlankSaveFile.Get(version, "TEST", LanguageID.English);
        ((SAV4)save).Badges = 0b0000_0111;

        Assert.Equal(3, ServiceFor(save).GetTrainerInfo().BadgeCount);
    }

    [Theory]
    [InlineData(GameVersion.D)]
    [InlineData(GameVersion.Pt)]
    [InlineData(GameVersion.HG)]
    public void Gen4_TieneBP(GameVersion version)
    {
        var save = BlankSaveFile.Get(version, "TEST", LanguageID.English);
        var service = ServiceFor(save);
        service.ApplyEdits(null, null, null, null, null, null, 77);
        Assert.Equal(77, service.GetTrainerInfo().BattlePoints);
    }

    [Fact]
    public void LaNaturalezaDeEstadisticas_SeCopiaAlRecrearElOrigen()
    {
        // PKM.StatNature se llama StatAlignment desde PKHeX 26: la lista de propiedades de identidad
        // se arma con nombres en texto y dejaría de copiarla sin que nada fallara.
        var names = typeof(EncounterRecreationService)
            .GetField("IdentityProps", BindingFlags.NonPublic | BindingFlags.Static)!
            .GetValue(null) as string[];
        Assert.NotNull(names);
        foreach (var name in names!.Where(n => typeof(PKM).GetProperty(n) != null || n == "StatAlignment"))
            Assert.NotNull(typeof(PKM).GetProperty(name));
        Assert.Contains(nameof(PKM.StatAlignment), names);
    }
}
