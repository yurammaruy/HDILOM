using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Lumina.Excel.Sheets;
using GameCharacter = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;

namespace HDILOM;

// Index: 0-9 = equipamentos, 10 = arma, 11 = mão secundária.
public sealed record GearPiece(int Index, IReadOnlyList<Item> Items, byte Stain0, byte Stain1, string Model)
{
    // Só preenchido quando não existe item com o mesmo modelo.
    public IReadOnlyList<SimilarItem> Similar { get; init; } = System.Array.Empty<SimilarItem>();

    // Item usado no ícone e no "Experimentar tudo": o exato ou a melhor sugestão.
    public uint? BestItem => Items.Count > 0 ? Items[0].RowId : Similar.Count > 0 ? Similar[0].RowId : null;
}

public sealed record NpcLook(string Name, uint NpcId, List<GearPiece> Pieces);

internal static unsafe class GearReader
{
    private const int GearSlots = 10;

    /// <summary>Só NPCs comuns (EventNpc) com modelo humano (ModelChara.Type = 1).</summary>
    public static bool CanExamine(IGameObject? obj)
    {
        if (obj is null || obj.ObjectKind != ObjectKind.EventNpc || obj.Address == 0)
            return false;

        var chara = (GameCharacter*)obj.Address;
        var modelId = (uint)chara->ModelContainer.ModelCharaId;

        // ModelChara 0 é o humano padrão; os demais precisam ser Type 1.
        if (modelId != 0 &&
            (!Plugin.Data.GetExcelSheet<ModelChara>().TryGetRow(modelId, out var model) || model.Type != 1))
            return false;

        if (Plugin.Config.BlockedNpcs.Contains(obj.BaseId))
            return false;

        var english = Plugin.Data.GetExcelSheet<ENpcResident>(Dalamud.Game.ClientLanguage.English);
        return !english.TryGetRow(obj.BaseId, out var npc) ||
               !ImportantNpcs.Names.Contains(npc.Singular.ExtractText());
    }

    public static NpcLook Read(IGameObject obj)
    {
        var chara = (GameCharacter*)obj.Address;
        var items = Plugin.Data.GetExcelSheet<Item>()
            .Where(i => i.EquipSlotCategory.RowId != 0)
            .ToList();
        var pieces = new List<GearPiece>();

        for (var slot = 0; slot < 2; slot++)
        {
            var w = chara->DrawData.Weapon((DrawDataContainer.WeaponSlot)slot).ModelId;
            if (w.Id == 0) continue;

            var key = w.Id | ((ulong)w.Type << 16) | ((ulong)w.Variant << 32);
            var off = slot == 1;
            var o = chara->DrawData.Weapon(DrawDataContainer.WeaponSlot.OffHand).ModelId;
            var offKey = o.Id | ((ulong)o.Type << 16) | ((ulong)o.Variant << 32);
            var found = items.Where(i =>
            {
                var c = i.EquipSlotCategory.Value;
                if (!off)
                    return c.MainHand == 1 && i.ModelMain == key && (i.ModelSub == 0 || i.ModelSub == offKey);
                // A mão secundária pode ser um escudo ou o "par" de uma arma.
                return (c.OffHand == 1 && i.ModelMain == key) || (c.MainHand == 1 && i.ModelSub == key);
            }).ToList();

            // Segunda metade de uma arma já listada: não repete.
            if (off && pieces.Count > 0 && found.Any(f => pieces[0].Items.Any(m => m.RowId == f.RowId)))
                continue;

            pieces.Add(new GearPiece(10 + slot, Sorted(found, w.Stain0, w.Stain1), w.Stain0, w.Stain1,
                $"w{w.Id:D4} b{w.Type:D4} v{w.Variant}")
            {
                Similar = found.Count > 0 ? System.Array.Empty<SimilarItem>() : Similarity.Find(
                    items.Where(i => off ? i.EquipSlotCategory.Value.OffHand == 1 : i.EquipSlotCategory.Value.MainHand == 1),
                    10 + slot, w.Id, w.Type, w.Variant),
            });
        }

        for (var slot = 0; slot < GearSlots; slot++)
        {
            var e = chara->DrawData.Equipment((DrawDataContainer.EquipmentSlot)slot);
            if (e.Id is 0 or 9903) continue; // vazio

            var key = e.Id | ((ulong)e.Variant << 16);
            var index = slot;
            var found = items.Where(i => i.ModelMain == key && Fits(i.EquipSlotCategory.Value, index)).ToList();
            pieces.Add(new GearPiece(index, Sorted(found, e.Stain0, e.Stain1), e.Stain0, e.Stain1, $"e{e.Id:D4} v{e.Variant}")
            {
                Similar = found.Count > 0 ? System.Array.Empty<SimilarItem>() : Similarity.Find(
                    items.Where(i => Fits(i.EquipSlotCategory.Value, index)), index, e.Id, 0, e.Variant),
            });
        }

        return new NpcLook(obj.Name.TextValue, obj.BaseId, pieces);
    }

    // Primeiro os itens que aceitam as mesmas tinturas do NPC.
    private static List<Item> Sorted(List<Item> items, byte stain0, byte stain1) =>
        items.OrderByDescending(i => i.DyeCount >= DyesNeeded(stain0, stain1)).ThenBy(i => i.RowId).ToList();

    public static int DyesNeeded(byte stain0, byte stain1) => stain1 != 0 ? 2 : stain0 != 0 ? 1 : 0;

    private static bool Fits(EquipSlotCategory c, int slot) => slot switch
    {
        0 => c.Head == 1,
        1 => c.Body == 1,
        2 => c.Gloves == 1,
        3 => c.Legs == 1,
        4 => c.Feet == 1,
        5 => c.Ears == 1,
        6 => c.Neck == 1,
        7 => c.Wrists == 1,
        _ => c.FingerL == 1 || c.FingerR == 1,
    };
}
