using System.Collections.Generic;
using Dalamud.Configuration;

namespace HDILOM;

public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    // Mostra o menu "Examinar / Conversar" ao clicar com o botão direito no NPC.
    public bool RightClickMenu { get; set; } = true;

    // 0 = PT, 1 = EN, 2 = JA, 3 = DE, 4 = FR (ver Loc.cs).
    public int Language { get; set; }

    // NPCs bloqueados pelo próprio jogador (ID do ENpcResident).
    public HashSet<uint> BlockedNpcs { get; set; } = new();
}
