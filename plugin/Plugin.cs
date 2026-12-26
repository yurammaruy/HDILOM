using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.Game.Gui.ContextMenu;
using Dalamud.Hooking;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HDILOM;

public sealed unsafe class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface Interface { get; private set; } = null!;
    [PluginService] internal static ICommandManager Commands { get; private set; } = null!;
    [PluginService] internal static IContextMenu ContextMenu { get; private set; } = null!;
    [PluginService] internal static IObjectTable Objects { get; private set; } = null!;
    [PluginService] internal static ITargetManager Targets { get; private set; } = null!;
    [PluginService] internal static IDataManager Data { get; private set; } = null!;
    [PluginService] internal static ITextureProvider Textures { get; private set; } = null!;
    [PluginService] internal static IChatGui Chat { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IGameInteropProvider Interop { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    internal static Configuration Config { get; private set; } = null!;

    private const string Command = "/hdilom";

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    private readonly WindowSystem windows = new("HDILOM");
    private readonly ExamineWindow window;
    private readonly Hook<TargetSystem.Delegates.InteractWithObject> interactHook;
    private readonly Queue<(uint Item, byte Stain0, byte Stain1)> tryOnQueue = new();

    private long lastRightClick;
    private long nextTryOn;
    private ulong popupTarget;
    private bool openPopup;

    public Plugin()
    {
        Config = Interface.GetPluginConfig() as Configuration ?? new Configuration();
        window = new ExamineWindow(this);
        windows.AddWindow(window);

        interactHook = Interop.HookFromAddress<TargetSystem.Delegates.InteractWithObject>(
            (nint)TargetSystem.MemberFunctionPointers.InteractWithObject, OnInteract);
        interactHook.Enable();

        AddCommand();
        ContextMenu.OnMenuOpened += OnMenuOpened;
        Framework.Update += OnUpdate;
        Interface.UiBuilder.Draw += Draw;
        Interface.UiBuilder.OpenMainUi += OpenWindow;
        Interface.UiBuilder.OpenConfigUi += OpenWindow;
    }

    public void Dispose()
    {
        interactHook.Dispose();
        Commands.RemoveHandler(Command);
        ContextMenu.OnMenuOpened -= OnMenuOpened;
        Framework.Update -= OnUpdate;
        Interface.UiBuilder.Draw -= Draw;
        Interface.UiBuilder.OpenMainUi -= OpenWindow;
        Interface.UiBuilder.OpenConfigUi -= OpenWindow;
        windows.RemoveAllWindows();
    }

    internal void TryOn(uint item, byte stain0, byte stain1) => tryOnQueue.Enqueue((item, stain0, stain1));

    private void AddCommand() =>
        Commands.AddHandler(Command, new CommandInfo(OnCommand) { HelpMessage = Loc.T(Loc.CommandHelp) });

    internal void SetLanguage(int language)
    {
        Config.Language = language;
        Interface.SavePluginConfig(Config);
        Commands.RemoveHandler(Command);
        AddCommand();
    }

    private void OpenWindow() => window.IsOpen = true;

    private void Examine(Dalamud.Game.ClientState.Objects.Types.IGameObject? obj)
    {
        if (!GearReader.CanExamine(obj))
        {
            Chat.Print($"[How does it look on me?] {Loc.T(Loc.CannotExamine)}");
            return;
        }

        window.Look = GearReader.Read(obj!);
        window.IsOpen = true;
    }

    private void OnCommand(string command, string args)
    {
        if (Targets.Target is null) OpenWindow();
        else Examine(Targets.Target);
    }

    // Menu nativo (quando o jogo abre um para o NPC).
    private void OnMenuOpened(IMenuOpenedArgs args)
    {
        if (args.Target is not MenuTargetDefault { TargetObject: { } obj } || !GearReader.CanExamine(obj))
            return;

        var id = obj.GameObjectId;
        args.AddMenuItem(new MenuItem
        {
            Name = Loc.T(Loc.TabExamine),
            PrefixChar = 'H',
            OnClicked = _ => Examine(Find(id)),
        });
    }

    // O botão direito em um NPC chama a interação: mostramos nosso menu antes.
    private ulong OnInteract(TargetSystem* self, GameObject* obj, bool checkLineOfSight)
    {
        try
        {
            if (Config.RightClickMenu && obj != null && Environment.TickCount64 - lastRightClick < 250)
            {
                var found = Objects.FirstOrDefault(o => o.Address == (nint)obj);
                if (GearReader.CanExamine(found))
                {
                    popupTarget = found!.GameObjectId;
                    openPopup = true;
                    lastRightClick = 0;
                    return 0;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Falha ao abrir o menu do NPC");
        }

        return interactHook.Original(self, obj, checkLineOfSight);
    }

    private Dalamud.Game.ClientState.Objects.Types.IGameObject? Find(ulong id)
        => Objects.FirstOrDefault(o => o.GameObjectId == id);

    private void OnUpdate(IFramework framework)
    {
        var now = Environment.TickCount64;
        if ((GetAsyncKeyState(0x02) & 0x8000) != 0)
            lastRightClick = now;

        // Um item por vez, para o provador do jogo acompanhar.
        if (now >= nextTryOn && tryOnQueue.TryDequeue(out var next))
        {
            AgentTryon.TryOn(0, next.Item, next.Stain0, next.Stain1, 0, false);
            nextTryOn = now + 250;
        }
    }

    private void Draw()
    {
        windows.Draw();

        if (openPopup)
        {
            ImGui.OpenPopup("##hdilom-menu");
            openPopup = false;
        }

        if (!ImGui.BeginPopup("##hdilom-menu"))
            return;

        if (ImGui.Selectable(Loc.T(Loc.TabExamine)))
            Examine(Find(popupTarget));

        if (ImGui.Selectable(Loc.T(Loc.Talk)) && Find(popupTarget) is { } npc)
            interactHook.Original(TargetSystem.Instance(), (GameObject*)npc.Address, true);

        ImGui.EndPopup();
    }
}
