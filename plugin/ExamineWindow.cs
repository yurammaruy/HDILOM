using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Windowing;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Lumina.Excel.Sheets;

namespace HDILOM;

// Layout inspirado na tela "Examinar" do jogo.
internal sealed class ExamineWindow : Window
{
    private static readonly Vector4 Blue = new(0.07f, 0.03f, 0.50f, 0.97f);
    private static readonly Vector4 Panel = new(0.22f, 0.22f, 0.25f, 1f);
    private static readonly uint Frame = 0xFFD8B890; // cor no formato ABGR

    private readonly Plugin plugin;
    private NpcLook? look;
    private GearPiece? selected;

    public NpcLook? Look
    {
        get => look;
        set { look = value; selected = null; }
    }

    public ExamineWindow(Plugin plugin)
        : base("How does it look on me?###hdilom-examine", ImGuiWindowFlags.AlwaysAutoResize)
    {
        this.plugin = plugin;
    }

    private static float Scale => ImGui.GetIO().FontGlobalScale;

    public override void PreDraw() => ImGui.PushStyleColor(ImGuiCol.WindowBg, Blue);

    public override void PostDraw() => ImGui.PopStyleColor();

    public override void Draw()
    {
        if (!ImGui.BeginTabBar("abas"))
            return;

        if (ImGui.BeginTabItem($"{Loc.T(Loc.TabExamine)}###examinar"))
        {
            DrawExamine();
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem($"{Loc.T(Loc.TabLanguage)}###idioma"))
        {
            for (var i = 0; i < Loc.Languages.Length; i++)
                if (ImGui.RadioButton(Loc.Languages[i], Plugin.Config.Language == i))
                    plugin.SetLanguage(i);
            ImGui.EndTabItem();
        }

        ImGui.EndTabBar();
    }

    private void DrawExamine()
    {
        if (Look is null)
        {
            ImGui.TextUnformatted(Loc.T(Loc.SelectHint));
            DrawOptions();
            return;
        }

        ImGui.TextUnformatted(Look.Name);
        ImGui.TextDisabled("NPC");
        ImGui.Separator();

        // Armas no topo.
        DrawSlot(10);
        ImGui.SameLine();
        DrawSlot(11);

        // Coluna esquerda, painel central, coluna direita.
        ImGui.BeginGroup();
        DrawSlot(0);
        DrawSlot(1);
        DrawSlot(2);
        DrawSlot(3);
        DrawSlot(4);
        ImGui.EndGroup();

        ImGui.SameLine();
        DrawCenter();
        ImGui.SameLine();

        ImGui.BeginGroup();
        DrawSlot(5);
        DrawSlot(6);
        DrawSlot(7);
        DrawSlot(8);
        DrawSlot(9);
        ImGui.EndGroup();

        if (ImGui.Button(Loc.T(Loc.TryAll), new Vector2(-1, 0)))
        {
            foreach (var piece in Look.Pieces)
                if (piece.BestItem is { } best)
                    plugin.TryOn(best, piece.Stain0, piece.Stain1);
        }

        DrawOptions();
    }

    private void DrawOptions()
    {
        var menu = Plugin.Config.RightClickMenu;
        if (ImGui.Checkbox(Loc.T(Loc.RightClickOption), ref menu))
        {
            Plugin.Config.RightClickMenu = menu;
            Plugin.Interface.SavePluginConfig(Plugin.Config);
        }

        // Bloquear pede confirmação, para evitar clique acidental.
        if (Look is not null)
        {
            if (ImGui.SmallButton(Loc.T(Loc.Block)))
                ImGui.OpenPopup("confirmar");

            if (ImGui.BeginPopup("confirmar"))
            {
                ImGui.TextUnformatted(string.Format(Loc.T(Loc.BlockQuestion), Look.Name));
                if (ImGui.Button(Loc.T(Loc.Yes)))
                {
                    Plugin.Config.BlockedNpcs.Add(Look.NpcId);
                    Plugin.Interface.SavePluginConfig(Plugin.Config);
                    Look = null;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.SameLine();
                if (ImGui.Button(Loc.T(Loc.Cancel)))
                    ImGui.CloseCurrentPopup();

                ImGui.EndPopup();
            }
        }

        DrawBlocked();
    }

    private static void DrawBlocked()
    {
        var blocked = Plugin.Config.BlockedNpcs;
        if (blocked.Count == 0 || !ImGui.CollapsingHeader($"{Loc.T(Loc.Blocked)} ({blocked.Count})###bloqueados"))
            return;

        var names = Plugin.Data.GetExcelSheet<ENpcResident>();
        foreach (var id in blocked.ToArray())
        {
            var name = names.TryGetRow(id, out var npc) ? npc.Singular.ExtractText() : $"NPC {id}";
            if (ImGui.SmallButton($"{Loc.T(Loc.Unblock)}##{id}"))
            {
                blocked.Remove(id);
                Plugin.Interface.SavePluginConfig(Plugin.Config);
            }

            ImGui.SameLine();
            ImGui.TextUnformatted(name);
        }
    }

    private void DrawSlot(int index)
    {
        var piece = Look!.Pieces.FirstOrDefault(p => p.Index == index);
        var size = new Vector2(48, 48) * Scale;
        var pos = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();

        ImGui.PushID(index);
        if (ImGui.InvisibleButton("slot", size) && piece is not null)
            selected = piece;

        draw.AddRectFilled(pos, pos + size, ImGui.GetColorU32(Panel), 6);
        if (piece?.BestItem is { } best)
        {
            var icon = Icon(best);
            draw.AddImage(icon, pos, pos + size);
        }
        else
        {
            // Vazio mostra o nome do espaço; "?" é peça exclusiva de NPC.
            var text = piece is null ? Loc.Slot(index) : "?";
            var textSize = ImGui.CalcTextSize(text);
            draw.AddText(pos + (size - textSize) / 2, piece is null ? 0xFF808080 : 0xFFFFFFFF, text);
        }

        draw.AddRect(pos, pos + size, Frame, 6);

        // Moldura laranja com "~": o ícone é de uma sugestão, não da peça do NPC.
        if (piece is { Items.Count: 0, Similar.Count: > 0 })
        {
            draw.AddRect(pos, pos + size, 0xFF0080FF, 6, ImDrawFlags.None, 3);
            draw.AddRectFilled(pos, pos + new Vector2(14, 16) * Scale, 0xFF0080FF, 4);
            draw.AddText(pos + new Vector2(3, 0), 0xFF000000, "~");
        }

        // Selo dourado: há outros itens com aparência idêntica.
        if (piece is { Items.Count: > 1 })
        {
            var badge = $"+{piece.Items.Count - 1}";
            var corner = pos + size - ImGui.CalcTextSize(badge) - new Vector2(3, 1);
            draw.AddRectFilled(corner - new Vector2(3, 0), pos + size, 0xFF20C0FF, 4);
            draw.AddText(corner, 0xFF000000, badge);
        }

        if (piece is not null)
        {
            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(Name(piece));
                ImGui.TextDisabled(Loc.Slot(piece.Index) + Dyes(piece));
                ImGui.TextDisabled(Loc.T(Loc.HoverHint));
                ImGui.EndTooltip();
            }

            if (ImGui.BeginPopupContextItem("menu"))
            {
                selected = piece;
                DrawMenu(piece);
                ImGui.EndPopup();
            }
        }

        ImGui.PopID();
    }

    private unsafe void DrawMenu(GearPiece piece)
    {
        if (piece.Items.Count == 0)
        {
            ImGui.TextUnformatted(Name(piece));
            DrawSimilar(piece, true);
            return;
        }

        var item = piece.Items[0];
        ImGui.TextDisabled(Loc.ItemName(item.RowId));
        ImGui.Separator();

        if (ImGui.Selectable(Loc.T(Loc.TryOn)))
            plugin.TryOn(item.RowId, piece.Stain0, piece.Stain1);
        if (ImGui.Selectable(Loc.T(Loc.Link)))
            Plugin.Chat.Print(SeString.CreateItemLink(item.RowId, false));
        if (ImGui.Selectable(Loc.T(Loc.Copy)))
            ImGui.SetClipboardText(Loc.ItemName(item.RowId));
        if (ImGui.Selectable(Loc.T(Loc.Search)))
            ItemFinderModule.Instance()->SearchForItem(item.RowId, true);

        // Outros itens com a mesma aparência.
        if (piece.Items.Count > 1 && ImGui.BeginMenu(Loc.T(Loc.Identical)))
        {
            foreach (var other in piece.Items.Skip(1))
                if (ImGui.MenuItem($"{Loc.T(Loc.TryOn)}: {Loc.ItemName(other.RowId)}##{other.RowId}"))
                    plugin.TryOn(other.RowId, piece.Stain0, piece.Stain1);
            ImGui.EndMenu();
        }
    }

    private void DrawCenter()
    {
        ImGui.PushStyleColor(ImGuiCol.ChildBg, Panel);
        if (ImGui.BeginChild("centro", new Vector2(230 * Scale, 264 * Scale), true))
        {
            if (selected is null)
            {
                ImGui.TextWrapped(Loc.T(Loc.CenterHint));
            }
            else
            {
                ImGui.TextDisabled(Loc.Slot(selected.Index));
                if (selected.BestItem is { } best)
                {
                    var icon = Icon(best);
                    ImGui.Image(icon, new Vector2(80, 80) * Scale);
                }

                ImGui.TextWrapped(Name(selected) + Dyes(selected));
                DrawIdentical(selected);
                DrawSimilar(selected, false);
            }
        }

        ImGui.EndChild();
        ImGui.PopStyleColor();
    }

    private void DrawIdentical(GearPiece piece)
    {
        if (piece.Items.Count < 2)
            return;

        ImGui.Separator();
        ImGui.PushStyleColor(ImGuiCol.Text, 0xFF20C0FF);
        ImGui.TextWrapped(Loc.T(Loc.Identical));
        ImGui.PopStyleColor();
        ImGui.TextWrapped(Loc.T(Loc.IdenticalNote));

        var needed = GearReader.DyesNeeded(piece.Stain0, piece.Stain1);
        foreach (var other in piece.Items.Skip(1))
        {
            ImGui.Bullet();
            if (ImGui.Selectable($"{Loc.ItemName(other.RowId)}##{other.RowId}"))
                plugin.TryOn(other.RowId, piece.Stain0, piece.Stain1);
            if (other.DyeCount < needed)
                ImGui.TextDisabled(Loc.T(Loc.NoDye));
        }
    }

    // Sugestões para peças exclusivas, separadas por grau de semelhança.
    private unsafe void DrawSimilar(GearPiece piece, bool inMenu)
    {
        if (piece.Items.Count > 0)
            return;

        ImGui.Separator();
        if (piece.Similar.Count == 0)
        {
            if (inMenu) ImGui.TextUnformatted(Loc.T(Loc.NoSimilar));
            else ImGui.TextWrapped(Loc.T(Loc.NoSimilar));
            return;
        }

        var needed = GearReader.DyesNeeded(piece.Stain0, piece.Stain1);
        var level = -1;
        foreach (var similar in piece.Similar)
        {
            if (similar.Level != level)
            {
                level = similar.Level;
                ImGui.PushStyleColor(ImGuiCol.Text, 0xFF0080FF);
                var title = "~ " + Loc.T(Loc.Levels[level]);
                if (inMenu) ImGui.TextUnformatted(title);
                else ImGui.TextWrapped(title);
                ImGui.PopStyleColor();
            }

            var name = Loc.ItemName(similar.RowId);
            if (inMenu)
            {
                if (ImGui.BeginMenu($"{name}##{similar.RowId}"))
                {
                    if (ImGui.MenuItem(Loc.T(Loc.TryOn)))
                        plugin.TryOn(similar.RowId, piece.Stain0, piece.Stain1);
                    if (ImGui.MenuItem(Loc.T(Loc.Link)))
                        Plugin.Chat.Print(SeString.CreateItemLink(similar.RowId, false));
                    if (ImGui.MenuItem(Loc.T(Loc.Copy)))
                        ImGui.SetClipboardText(name);
                    if (ImGui.MenuItem(Loc.T(Loc.Search)))
                        ItemFinderModule.Instance()->SearchForItem(similar.RowId, true);
                    ImGui.EndMenu();
                }
            }
            else
            {
                ImGui.Bullet();
                if (ImGui.Selectable($"{name}##{similar.RowId}"))
                    plugin.TryOn(similar.RowId, piece.Stain0, piece.Stain1);
            }

            if (Plugin.Data.GetExcelSheet<Item>().GetRow(similar.RowId).DyeCount < needed)
                ImGui.TextDisabled(Loc.T(Loc.NoDye));
        }
    }

    private static Dalamud.Bindings.ImGui.ImTextureID Icon(uint itemId) => Plugin.Textures
        .GetFromGameIcon(new GameIconLookup(Plugin.Data.GetExcelSheet<Item>().GetRow(itemId).Icon))
        .GetWrapOrEmpty().Handle;

    private static string Name(GearPiece piece) => piece.Items.Count > 0
        ? Loc.ItemName(piece.Items[0].RowId)
        : $"{Loc.T(Loc.Exclusive)} ({piece.Model})";

    private static string Dyes(GearPiece piece)
    {
        var text = "";
        foreach (var id in new[] { piece.Stain0, piece.Stain1 })
            if (id != 0)
                text += $" | {Loc.DyeName(id)}";
        return text;
    }
}
