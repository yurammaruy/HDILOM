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
        if (Look is null)
        {
            ImGui.TextUnformatted("Selecione um NPC e use /hdilom.");
            DrawOptions();
            return;
        }

        ImGui.TextUnformatted(Look.Name);
        ImGui.TextDisabled("NPC");
        ImGui.Separator();

        // Armas no topo.
        DrawSlot(10, "Arma");
        ImGui.SameLine();
        DrawSlot(11, "2ª mão");

        // Coluna esquerda, painel central, coluna direita.
        ImGui.BeginGroup();
        DrawSlot(0, "Cabeça");
        DrawSlot(1, "Corpo");
        DrawSlot(2, "Mãos");
        DrawSlot(3, "Pernas");
        DrawSlot(4, "Pés");
        ImGui.EndGroup();

        ImGui.SameLine();
        DrawCenter();
        ImGui.SameLine();

        ImGui.BeginGroup();
        DrawSlot(5, "Brinco");
        DrawSlot(6, "Colar");
        DrawSlot(7, "Pulso");
        DrawSlot(8, "Anel D");
        DrawSlot(9, "Anel E");
        ImGui.EndGroup();

        if (ImGui.Button("Experimentar tudo", new Vector2(-1, 0)))
        {
            foreach (var piece in Look.Pieces.Where(p => p.Items.Count > 0))
                plugin.TryOn(piece.Items[0].RowId, piece.Stain0, piece.Stain1);
        }

        DrawOptions();
    }

    private void DrawOptions()
    {
        var menu = Plugin.Config.RightClickMenu;
        if (ImGui.Checkbox("Menu no botão direito (NPCs)", ref menu))
        {
            Plugin.Config.RightClickMenu = menu;
            Plugin.Interface.SavePluginConfig(Plugin.Config);
        }

        // Bloquear pede confirmação, para evitar clique acidental.
        if (Look is not null)
        {
            if (ImGui.SmallButton("Não examinar este NPC"))
                ImGui.OpenPopup("confirmar");

            if (ImGui.BeginPopup("confirmar"))
            {
                ImGui.TextUnformatted($"Bloquear {Look.Name}?");
                if (ImGui.Button("Sim, bloquear"))
                {
                    Plugin.Config.BlockedNpcs.Add(Look.NpcId);
                    Plugin.Interface.SavePluginConfig(Plugin.Config);
                    Look = null;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.SameLine();
                if (ImGui.Button("Cancelar"))
                    ImGui.CloseCurrentPopup();

                ImGui.EndPopup();
            }
        }

        DrawBlocked();
    }

    private static void DrawBlocked()
    {
        var blocked = Plugin.Config.BlockedNpcs;
        if (blocked.Count == 0 || !ImGui.CollapsingHeader($"NPCs bloqueados ({blocked.Count})###bloqueados"))
            return;

        var names = Plugin.Data.GetExcelSheet<ENpcResident>();
        foreach (var id in blocked.ToArray())
        {
            var name = names.TryGetRow(id, out var npc) ? npc.Singular.ExtractText() : $"NPC {id}";
            if (ImGui.SmallButton($"Desbloquear##{id}"))
            {
                blocked.Remove(id);
                Plugin.Interface.SavePluginConfig(Plugin.Config);
            }

            ImGui.SameLine();
            ImGui.TextUnformatted(name);
        }
    }

    private void DrawSlot(int index, string label)
    {
        var piece = Look!.Pieces.FirstOrDefault(p => p.Index == index);
        var size = new Vector2(48, 48) * Scale;
        var pos = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();

        ImGui.PushID(index);
        if (ImGui.InvisibleButton("slot", size) && piece is not null)
            selected = piece;

        draw.AddRectFilled(pos, pos + size, ImGui.GetColorU32(Panel), 6);
        if (piece is { Items.Count: > 0 })
        {
            var icon = Plugin.Textures.GetFromGameIcon(new GameIconLookup(piece.Items[0].Icon)).GetWrapOrEmpty();
            draw.AddImage(icon.Handle, pos, pos + size);
        }
        else
        {
            // Vazio mostra o nome do espaço; "?" é peça exclusiva de NPC.
            var text = piece is null ? label : "?";
            var textSize = ImGui.CalcTextSize(text);
            draw.AddText(pos + (size - textSize) / 2, piece is null ? 0xFF808080 : 0xFFFFFFFF, text);
        }

        draw.AddRect(pos, pos + size, Frame, 6);

        if (piece is not null)
        {
            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(Name(piece));
                ImGui.TextDisabled(piece.Slot + Dyes(piece));
                ImGui.TextDisabled("Botão direito: opções");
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
            return;
        }

        var item = piece.Items[0];
        ImGui.TextDisabled(item.Name.ExtractText());
        ImGui.Separator();

        if (ImGui.Selectable("Experimentar"))
            plugin.TryOn(item.RowId, piece.Stain0, piece.Stain1);
        if (ImGui.Selectable("Link no chat"))
            Plugin.Chat.Print(SeString.CreateItemLink(item.RowId, false));
        if (ImGui.Selectable("Copiar nome"))
            ImGui.SetClipboardText(item.Name.ExtractText());
        if (ImGui.Selectable("Procurar item"))
            ItemFinderModule.Instance()->SearchForItem(item.RowId, true);

        // Outros itens com a mesma aparência.
        if (piece.Items.Count > 1 && ImGui.BeginMenu("Mesma aparência"))
        {
            foreach (var other in piece.Items.Skip(1))
                if (ImGui.MenuItem($"Experimentar: {other.Name.ExtractText()}##{other.RowId}"))
                    plugin.TryOn(other.RowId, piece.Stain0, piece.Stain1);
            ImGui.EndMenu();
        }
    }

    private void DrawCenter()
    {
        ImGui.PushStyleColor(ImGuiCol.ChildBg, Panel);
        if (ImGui.BeginChild("centro", new Vector2(190 * Scale, 264 * Scale), true))
        {
            if (selected is null)
            {
                ImGui.TextWrapped("Passe o mouse para ver o nome. Clique com o botão direito para experimentar.");
            }
            else
            {
                ImGui.TextDisabled(selected.Slot);
                if (selected.Items.Count > 0)
                {
                    var icon = Plugin.Textures.GetFromGameIcon(new GameIconLookup(selected.Items[0].Icon))
                        .GetWrapOrEmpty();
                    ImGui.Image(icon.Handle, new Vector2(80, 80) * Scale);
                }

                ImGui.TextWrapped(Name(selected) + Dyes(selected));
            }
        }

        ImGui.EndChild();
        ImGui.PopStyleColor();
    }

    private static string Name(GearPiece piece) => piece.Items.Count > 0
        ? piece.Items[0].Name.ExtractText()
        : $"Peça exclusiva de NPC ({piece.Model})";

    private static string Dyes(GearPiece piece)
    {
        var sheet = Plugin.Data.GetExcelSheet<Stain>();
        var text = "";
        foreach (var id in new[] { piece.Stain0, piece.Stain1 })
            if (id != 0 && sheet.TryGetRow(id, out var stain))
                text += $" | {stain.Name.ExtractText()}";
        return text;
    }
}
