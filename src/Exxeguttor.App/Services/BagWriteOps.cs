using PKHeX.Core;

namespace Exxeguttor.App.Services;

/// <summary>
/// Escribe cantidades de la Mochila en el <see cref="SaveFile"/> en memoria. Está en App (y no en la UI)
/// para poder probarlo con tests, juego por juego.
///
/// Reglas (leídas del código de PKHeX.Core, <c>Saves/Substructures/Inventory</c>):
///  · Cada generación usa su propio subtipo de <see cref="InventoryItem"/> y su arreglo está tipado con él
///    (Gen 7 en adelante). Nunca se mete un <c>new InventoryItem</c> genérico: se modifica la ranura
///    existente o se pide una con <see cref="InventoryPouch.GetEmpty"/>.
///  · Escarlata/Púrpura y Z-A tienen una ranura fija por objeto: quitar es dejar la cantidad en 0.
///  · El resto son listas: quitar un objeto sube a los siguientes, para no dejar huecos en medio.
///  · MT/MO de Oro/Plata/Cristal: PKHeX solo escribe las que siguen en la lista (ver <c>Remove</c>).
/// </summary>
public static class BagWriteOps
{
    /// <summary>
    /// Aplica los cambios de varias categorías de una vez, todo o nada: si algún objeto no entra
    /// (bolsillo lleno u objeto que el save no admite) no se escribe nada.
    /// </summary>
    /// <returns>Los índices que NO quedaron guardados. Vacío si todo se guardó.</returns>
    public static IReadOnlyList<int> Apply(SaveFile save, IReadOnlyList<BagChange> changes)
    {
        if (changes.All(c => c.Quantities.Count == 0)) return Array.Empty<int>();

        // PKHeX 26: Inventory devuelve una bolsa NUEVA cargada del save en cada acceso. Se edita esa
        // misma instancia y se vuelca con CopyTo; el save no se toca hasta entonces.
        var bag = save.Inventory;
        var inventory = bag.Pouches;
        var targets = changes.Select(c => (Change: c, Pouch: FindPouch(inventory, c.Type, c.IsAlternateStorage)))
            .ToList();
        var missing = targets.Where(t => t.Pouch == null).SelectMany(t => t.Change.Quantities.Keys).ToList();
        if (missing.Count > 0) return missing;

        // Primero todas las bajas (dos categorías pueden compartir bolsillo), para dejar ranuras libres.
        foreach (var removals in new[] { true, false })
            foreach (var (change, pouch) in targets)
                ApplyToPouch(pouch!, change.Quantities.Where(q => q.Value <= 0 == removals)
                    .ToDictionary(q => q.Key, q => q.Value));

        var noRoom = targets.SelectMany(t => t.Change.Quantities
                .Where(q => q.Key > 0 && q.Value > 0)
                .Where(q => !t.Pouch!.Items.Any(i => i.Index == q.Key && i.Count > 0))
                .Select(q => q.Key))
            .Distinct().ToList();
        if (noRoom.Count > 0) return noRoom;

        bag.CopyTo(save);

        // Se relee del save (bolsa nueva): lo que no coincida con lo pedido se informa, nunca se pierde en silencio.
        var written = save.Inventory.Pouches;
        return changes.SelectMany(c =>
            {
                var pouch = FindPouch(written, c.Type, c.IsAlternateStorage)!;
                return c.Quantities
                    .Where(q => q.Key > 0)
                    .Where(q => !IsSaved(pouch.Items.Where(i => i.Index == q.Key).Sum(i => i.Count), Math.Max(q.Value, 0)))
                    .Select(q => q.Key);
            })
            .Distinct().ToList();
    }

    /// <summary>Cambios de una sola categoría: índice de objeto de PKHeX → cantidad (0 = quitar), en el
    /// bolsillo de <paramref name="type"/> o en el almacén aparte si <paramref name="isAlternateStorage"/>.</summary>
    public static IReadOnlyList<int> Apply(SaveFile save, InventoryType type, bool isAlternateStorage,
        IReadOnlyDictionary<int, int> quantities) =>
        Apply(save, new[] { new BagChange(type, isAlternateStorage, quantities) });

    /// <summary>False si el save no tiene dónde guardar este objeto: en Escarlata/Púrpura y Z-A cada objeto
    /// admitido por PKHeX.Core tiene su ranura, y cualquier otro se descarta al escribir. Además, en Z-A
    /// PKHeX siempre deja en 0 el objeto clave <see cref="ZaTastyTrash"/>. La Mochila no los ofrece.</summary>
    internal static bool CanStore(InventoryPouch pouch, int itemId) => pouch switch
    {
        InventoryPouch9 => pouch.CanContain((ushort)itemId),
        InventoryPouch9a => pouch.CanContain((ushort)itemId)
            && !(pouch.Type == InventoryType.KeyItems && itemId == ZaTastyTrash),
        _ => true,
    };

    /// <summary>«Tasty Trash» (Z-A): ver <c>InventoryPouch9a.SetPouch</c>.</summary>
    private const int ZaTastyTrash = 2598;

    /// <summary>Modifica las ranuras de un bolsillo (sin escribirlo en el save). Separado para poder probar
    /// los tipos de bolsillo de los juegos sin save en blanco (Leyendas Arceus, Colosseum/XD).</summary>
    internal static void ApplyToPouch(InventoryPouch pouch, IReadOnlyDictionary<int, int> quantities)
    {
        // Primero las bajas, para que dejen ranuras libres a las altas.
        foreach (var (itemId, quantity) in quantities.OrderBy(q => q.Value > 0))
        {
            if (itemId <= 0) continue;
            var slot = Array.FindIndex(pouch.Items, i => i.Index == itemId);

            if (quantity <= 0)
            {
                if (slot >= 0) Remove(pouch, slot);
            }
            else if (slot >= 0)
            {
                SetExisting(pouch.Items[slot], quantity);
            }
            else
            {
                Add(pouch, itemId, quantity);
            }
        }
    }

    /// <summary>Hay objetos que el juego solo permite una vez (claves de Oro/Plata/Cristal, MT de Espada,
    /// megapiedras de Let's Go…): PKHeX deja la cantidad en 1 y eso cuenta como guardado.</summary>
    private static bool IsSaved(int written, int requested) =>
        written == requested || (written == 1 && requested > 1);

    /// <summary>Mismo criterio de elección que <see cref="ItemInventoryService"/> al leer: el almacén
    /// aparte es un único bolsillo físico; en la mochila, si la categoría no tiene bolsillo propio se usa
    /// el genérico <see cref="InventoryType.Items"/>.</summary>
    internal static InventoryPouch? FindPouch(IReadOnlyList<InventoryPouch> inventory, InventoryType type, bool isAlternateStorage) =>
        isAlternateStorage
            ? inventory.FirstOrDefault(p => p.Type is InventoryType.PCItems or InventoryType.FreeSpace)
            : inventory.FirstOrDefault(p => p.Type == type)
                ?? inventory.FirstOrDefault(p => p.Type == InventoryType.Items);

    private static void SetExisting(InventoryItem item, int quantity)
    {
        // Un objeto que estaba en 0 se marca como recién obtenido, salvo en Escarlata/Púrpura si ya se
        // había obtenido antes (se respetan sus marcas).
        if (item.Count == 0 && item is not InventoryItem9 { IsObtained: true })
            item.SetNewDetails(quantity);
        else
            item.Count = quantity;
    }

    private static void Add(InventoryPouch pouch, int itemId, int quantity)
    {
        // Escarlata/Púrpura y Z-A: si el objeto no tiene ranura propia, PKHeX no lo admite.
        if (pouch is InventoryPouch9 or InventoryPouch9a) return; // lo informa la relectura

        var items = pouch.Items;
        var slot = Array.FindIndex(items, i => i.Index == 0);
        if (slot < 0) slot = Array.FindIndex(items, i => i.Count == 0);
        if (slot < 0) return; // bolsillo lleno: lo informa la relectura

        var item = pouch.GetEmpty(itemId, quantity);
        item.SetNewDetails(quantity);
        items[slot] = item;
    }

    private static void Remove(InventoryPouch pouch, int slot)
    {
        var items = pouch.Items;
        if (pouch is InventoryPouch9 or InventoryPouch9a)
        {
            items[slot].Count = 0; // la ranura es del objeto; conserva sus marcas
            return;
        }
        if (pouch is InventoryPouchGB && pouch.Type == InventoryType.TMHMs)
        {
            // PKHeX guarda aquí un byte por MT/MO y no limpia las que faltan en la lista; además descarta
            // las de cantidad 0 antes de escribir. 0x100 sigue en la lista y se escribe como el byte 0.
            items[slot].Count = 0x100;
            return;
        }
        Array.Copy(items, slot + 1, items, slot, items.Length - slot - 1);
        items[^1] = pouch.GetEmpty();
    }
}

/// <summary>Cantidades editadas de una categoría de la Mochila (o del almacén aparte).</summary>
public sealed record BagChange(InventoryType Type, bool IsAlternateStorage, IReadOnlyDictionary<int, int> Quantities);
