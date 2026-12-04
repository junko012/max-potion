using Exxeguttor.App.Services;
using PKHeX.Core;
using Xunit;

namespace Exxeguttor.Tests;

/// <summary>
/// Escritura de la Mochila (<see cref="BagWriteOps"/>), con los objetos que la app ofrece de verdad
/// (pokemon.db) y releyendo siempre del save, no del valor que devuelve la propia escritura.
///
/// Sin cubrir: Leyendas Arceus y Colosseum/XD no tienen save en blanco; para ellos solo se prueba la
/// manipulación de sus tipos de bolsillo (<see cref="BolsilloSinSaveEnBlanco_AltaCambioYBaja"/>).
/// </summary>
public class BagWriteTests
{
    private static SaveFile Blank(GameVersion version) => BlankSaveFile.Get(version, "TEST", LanguageID.English);

    private static int Total(SaveFile save, InventoryType type, bool alternate, int itemId) =>
        BagWriteOps.FindPouch(save.Inventory.Pouches, type, alternate)!
            .Items.Where(i => i.Index == itemId).Sum(i => i.Count);

    private static Dictionary<int, int> One(int itemId, int quantity) => new() { [itemId] = quantity };

    /// <summary>Categoría de la Mochila → objetos que la pantalla ofrece en ese bolsillo.</summary>
    private static IEnumerable<(InventoryType Type, List<int> Ids)> Offered(SaveFile save, bool alternate)
    {
        var inventory = save.Inventory.Pouches;
        var rows = PokemonDatabase.Instance.GetItemPouchRows(PokemonService.MapVersionToGameId(save.Version));
        foreach (var group in rows.Where(r => r.UserPouchCategory != null).GroupBy(r => r.UserPouchCategory!))
        {
            if (!Enum.TryParse<InventoryType>(group.Key, out var type)) continue;
            var pouch = BagWriteOps.FindPouch(inventory, type, alternate);
            if (pouch == null) continue;
            var ids = group.Select(r => r.RawItemId)
                .Where(id => id > 0 && BagWriteOps.CanStore(pouch, id))
                .Distinct().ToList();
            if (ids.Count > 0) yield return (type, ids);
        }
    }

    [Theory]
    [InlineData(GameVersion.RD)]
    [InlineData(GameVersion.YW)]
    [InlineData(GameVersion.GD)]
    [InlineData(GameVersion.C)]
    [InlineData(GameVersion.R)]
    [InlineData(GameVersion.E)]
    [InlineData(GameVersion.FR)]
    [InlineData(GameVersion.D)]
    [InlineData(GameVersion.Pt)]
    [InlineData(GameVersion.HG)]
    [InlineData(GameVersion.B)]
    [InlineData(GameVersion.B2)]
    [InlineData(GameVersion.X)]
    [InlineData(GameVersion.OR)]
    [InlineData(GameVersion.SN)]
    [InlineData(GameVersion.US)]
    [InlineData(GameVersion.GP)]
    [InlineData(GameVersion.SW)]
    [InlineData(GameVersion.BD)]
    [InlineData(GameVersion.SL)]
    [InlineData(GameVersion.ZA)]
    public void CadaObjetoOfrecido_SeAgregaCambiaYQuita(GameVersion version)
    {
        var tested = 0;
        var failures = new List<string>();
        var hasAlternate = Blank(version).Inventory.Pouches.Any(p => p.Type is InventoryType.PCItems or InventoryType.FreeSpace);

        foreach (var alternate in hasAlternate ? new[] { false, true } : new[] { false })
        {
            foreach (var (type, ids) in Offered(Blank(version), alternate))
            {
                var save = Blank(version);
                foreach (var id in ids)
                {
                    tested++;
                    var added = BagWriteOps.Apply(save, type, alternate, One(id, 1)).Count == 0
                        && Total(save, type, alternate, id) == 1;

                    // Los objetos únicos se quedan en 1 aunque se pidan más.
                    var changed = BagWriteOps.Apply(save, type, alternate, One(id, 5)).Count == 0
                        && Total(save, type, alternate, id) is 5 or 1;

                    var removed = BagWriteOps.Apply(save, type, alternate, One(id, 0)).Count == 0
                        && Total(save, type, alternate, id) == 0;

                    if (added && changed && removed) continue;
                    failures.Add($"{(alternate ? "PC/" : "")}{type} #{id}: alta={added} cambio={changed} baja={removed}");
                    save = Blank(version);
                }
            }
        }

        Assert.True(tested > 0, $"{version}: la base no ofreció ningún objeto.");
        Assert.True(failures.Count == 0, $"{version}: {failures.Count} fallos. {string.Join(" | ", failures.Take(10))}");
    }

    [Theory]
    [InlineData(GameVersion.RD)]
    [InlineData(GameVersion.C)]
    [InlineData(GameVersion.E)]
    [InlineData(GameVersion.Pt)]
    [InlineData(GameVersion.B2)]
    [InlineData(GameVersion.US)]
    [InlineData(GameVersion.GP)]
    [InlineData(GameVersion.SW)]
    [InlineData(GameVersion.BD)]
    [InlineData(GameVersion.SL)]
    [InlineData(GameVersion.ZA)]
    public void QuitarUnObjeto_NoTocaLosDemas(GameVersion version)
    {
        var save = Blank(version);
        var (type, ids) = Offered(save, false).First(o => o.Type == InventoryType.Items);
        var added = ids.Take(10).ToList();
        Assert.Empty(BagWriteOps.Apply(save, type, false, added.ToDictionary(id => id, _ => 1)));

        foreach (var removed in new[] { added[0], added[added.Count / 2], added[^1] })
        {
            Assert.Empty(BagWriteOps.Apply(save, type, false, One(removed, 0)));
            Assert.Equal(0, Total(save, type, false, removed));
        }

        var kept = added.Except(new[] { added[0], added[added.Count / 2], added[^1] }).ToList();
        Assert.All(kept, id => Assert.Equal(1, Total(save, type, false, id)));
    }

    [Fact]
    public void ListaSinHuecos_AlQuitarDelMedio()
    {
        var save = Blank(GameVersion.E);
        var (type, ids) = Offered(save, false).First(o => o.Type == InventoryType.Items);
        BagWriteOps.Apply(save, type, false, ids.Take(3).ToDictionary(id => id, _ => 2));
        BagWriteOps.Apply(save, type, false, One(ids[1], 0));

        var items = save.Inventory.Pouches.First(p => p.Type == InventoryType.Items).Items;
        Assert.Equal(new[] { ids[0], ids[2], 0 }, items.Take(3).Select(i => i.Index).ToArray());
    }

    [Fact]
    public void BolsilloLleno_SeInformaLoQueNoEntra()
    {
        var save = Blank(GameVersion.RD); // Gen 1: un solo bolsillo de 20 ranuras
        var ids = Offered(save, false).SelectMany(o => o.Ids).Distinct().ToList(); // todas caen en ese bolsillo
        const InventoryType type = InventoryType.Items;
        var size = save.Inventory.Pouches.First(p => p.Type == type).Items.Length;
        var wanted = ids.Take(size + 3).ToDictionary(id => id, _ => 1);
        Assert.Equal(size + 3, wanted.Count);

        var notSaved = BagWriteOps.Apply(save, type, false, wanted);

        Assert.Equal(3, notSaved.Count);
        Assert.All(wanted.Keys, id => Assert.Equal(0, Total(save, type, false, id))); // todo o nada
    }

    [Fact]
    public void BajasDeOtraCategoria_LiberanRanurasParaLasAltas()
    {
        var save = Blank(GameVersion.RD); // dos categorías sobre el mismo bolsillo de 20 ranuras
        var ids = Offered(save, false).SelectMany(o => o.Ids).Distinct().ToList();
        var size = save.Inventory.Pouches.First(p => p.Type == InventoryType.Items).Items.Length;
        Assert.Empty(BagWriteOps.Apply(save, InventoryType.Items, false, ids.Take(size).ToDictionary(id => id, _ => 1)));

        var notSaved = BagWriteOps.Apply(save, new[]
        {
            new BagChange(InventoryType.Medicine, false, One(ids[size], 1)),
            new BagChange(InventoryType.Items, false, One(ids[0], 0)),
        });

        Assert.Empty(notSaved);
        Assert.Equal(1, Total(save, InventoryType.Items, false, ids[size]));
        Assert.Equal(0, Total(save, InventoryType.Items, false, ids[0]));
    }

    [Theory]
    [InlineData(GameVersion.SL)]
    [InlineData(GameVersion.ZA)]
    public void ObjetoSinRanura_NoSeGuardaYSeInforma(GameVersion version)
    {
        var save = Blank(version);
        const int unknown = 60000;
        var pouch = save.Inventory.Pouches.First(p => p.Type == InventoryType.Items);

        Assert.False(BagWriteOps.CanStore(pouch, unknown));
        Assert.Equal(new[] { unknown }, BagWriteOps.Apply(save, InventoryType.Items, false, One(unknown, 1)).ToArray());
    }

    [Fact]
    public void Escarlata_CambiarCantidad_ConservaFavorito()
    {
        var save = Blank(GameVersion.SL);
        var (type, ids) = Offered(save, false).First(o => o.Type == InventoryType.Items);
        BagWriteOps.Apply(save, type, false, One(ids[0], 1));

        var bag = save.Inventory;
        var item = (InventoryItem9)bag.Pouches.First(p => p.Type == type).Items.First(i => i.Index == ids[0]);
        item.IsFavorite = true;
        bag.CopyTo(save);

        BagWriteOps.Apply(save, type, false, One(ids[0], 7));

        var after = (InventoryItem9)save.Inventory.Pouches.First(p => p.Type == type).Items.First(i => i.Index == ids[0]);
        Assert.Equal(7, after.Count);
        Assert.True(after.IsFavorite);
    }

    [Theory]
    [InlineData(false /* Leyendas Arceus */)]
    [InlineData(true  /* Colosseum / XD */)]
    public void BolsilloSinSaveEnBlanco_AltaCambioYBaja(bool gameCube)
    {
        InventoryPouch pouch = gameCube
            ? new InventoryPouch3GC(0, 10, 999, ItemStorage3Colo.Instance, InventoryType.Items)
            : new InventoryPouch8a(10, 999, ItemStorage8LA.Instance, InventoryType.Items);
        pouch.GetPouch(new byte[10 * 4]);

        BagWriteOps.ApplyToPouch(pouch, new Dictionary<int, int> { [17] = 3, [18] = 4 });
        BagWriteOps.ApplyToPouch(pouch, new Dictionary<int, int> { [17] = 0, [18] = 9 });
        pouch.SetPouch(new byte[10 * 4]); // lanza si el arreglo o sus elementos no son del tipo esperado

        Assert.Equal(18, pouch.Items[0].Index);
        Assert.Equal(9, pouch.Items[0].Count);
        Assert.All(pouch.Items.Skip(1), i => Assert.Equal(0, i.Index));
    }
}
