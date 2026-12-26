using System;
using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HDILOM;

// Grau: 0 = visual idêntico, 1 = mesma cor/textura com detalhes diferentes,
// 2 = mesmo formato com outra cor/textura.
public sealed record SimilarItem(uint RowId, int Level);

// Para peças exclusivas de NPC: procura itens que usam o MESMO modelo 3D e compara,
// no arquivo .imc do jogo, o que muda entre as variantes (material, decalque, partes e efeitos).
internal static class Similarity
{
    private const int Max = 10;

    private readonly record struct Imc(byte Material, byte Decal, ushort Parts, byte Vfx, byte Animation);

    // slot: 0-9 = equipamentos, 10-11 = armas. type só é usado em armas.
    public static List<SimilarItem> Find(IEnumerable<Item> slotItems, int slot, ushort id, ushort type, ushort variant)
    {
        var weapon = slot >= 10;
        var data = Load(slot, id, type);
        var target = data is null ? null : Read(data, slot, variant);
        var result = new List<(SimilarItem Item, int Variant)>();

        foreach (var item in slotItems)
        {
            var model = item.ModelMain;
            if ((ushort)model != id || (weapon && (ushort)(model >> 16) != type))
                continue;

            var other = (ushort)(model >> (weapon ? 32 : 16));
            var entry = data is null ? null : Read(data, slot, other);
            var level = 2;
            if (target is { } a && entry is { } b && a.Material == b.Material && a.Decal == b.Decal)
                level = a == b && !weapon ? 0 : 1; // armas em par podem diferir: nunca "idêntico"

            result.Add((new SimilarItem(item.RowId, level), other));
        }

        return result
            .OrderBy(r => r.Item.Level)
            .ThenBy(r => Math.Abs(r.Variant - variant))
            .ThenBy(r => r.Item.RowId)
            .Take(Max)
            .Select(r => r.Item)
            .ToList();
    }

    private static byte[]? Load(int slot, ushort id, ushort type)
    {
        var path = slot switch
        {
            >= 10 => $"chara/weapon/w{id:D4}/obj/body/b{type:D4}/b{type:D4}.imc",
            >= 5 => $"chara/accessory/a{id:D4}/a{id:D4}.imc",
            _ => $"chara/equipment/e{id:D4}/e{id:D4}.imc",
        };
        return Plugin.Data.GetFile(path)?.Data;
    }

    // Formato: u16 variantes, u16 máscara de partes; depois blocos de 6 bytes por parte.
    // O bloco 0 é o padrão e o bloco N é a variante N.
    private static Imc? Read(byte[] data, int slot, ushort variant)
    {
        if (data.Length < 4 || variant > BitConverter.ToUInt16(data, 0))
            return null;

        var parts = System.Numerics.BitOperations.PopCount((uint)BitConverter.ToUInt16(data, 2));
        var part = slot >= 10 ? 0 : slot % 5;
        var offset = 4 + 6 * (variant * parts + part);
        if (part >= parts || offset + 6 > data.Length)
            return null;

        // Os 10 bits baixos são as partes visíveis; o resto é som.
        var attributes = (ushort)(BitConverter.ToUInt16(data, offset + 2) & 0x3FF);
        return new Imc(data[offset], data[offset + 1], attributes, data[offset + 4], data[offset + 5]);
    }
}
