using Dalamud.Game;
using Lumina.Excel.Sheets;

namespace HDILOM;

// Textos do plugin. Ordem das colunas: PT, EN, JA, DE, FR.
internal static class Loc
{
    public static readonly string[] Languages = { "Português (padrão)", "English", "日本語", "Deutsch", "Français" };

    private static int Index => Plugin.Config.Language is >= 0 and < 5 ? Plugin.Config.Language : 0;

    // O jogo não tem dados em português: nesse caso os nomes de itens seguem o idioma do cliente.
    private static ClientLanguage? GameLanguage => Index switch
    {
        1 => ClientLanguage.English,
        2 => ClientLanguage.Japanese,
        3 => ClientLanguage.German,
        4 => ClientLanguage.French,
        _ => null,
    };

    public static string ItemName(uint id) =>
        Plugin.Data.GetExcelSheet<Item>(GameLanguage).GetRow(id).Name.ExtractText();

    public static string DyeName(uint id) =>
        Plugin.Data.GetExcelSheet<Stain>(GameLanguage).TryGetRow(id, out var s) ? s.Name.ExtractText() : "";

    public static string Slot(int index) => T(index switch
    {
        0 => Head, 1 => Body, 2 => Hands, 3 => Legs, 4 => Feet, 5 => Ears,
        6 => Neck, 7 => Wrists, 8 => RingRight, 9 => RingLeft, 10 => Weapon, _ => OffHand,
    });

    public static string T(string[] text) => text[Index];

    private static readonly string[] Head = { "Cabeça", "Head", "頭", "Kopf", "Tête" };
    private static readonly string[] Body = { "Corpo", "Body", "胴", "Rumpf", "Torse" };
    private static readonly string[] Hands = { "Mãos", "Hands", "手", "Hände", "Mains" };
    private static readonly string[] Legs = { "Pernas", "Legs", "脚", "Beine", "Jambes" };
    private static readonly string[] Feet = { "Pés", "Feet", "足", "Füße", "Pieds" };
    private static readonly string[] Ears = { "Brinco", "Earrings", "耳", "Ohrring", "Oreilles" };
    private static readonly string[] Neck = { "Colar", "Necklace", "首", "Hals", "Cou" };
    private static readonly string[] Wrists = { "Pulso", "Bracelets", "腕", "Armreif", "Poignets" };
    private static readonly string[] RingRight = { "Anel D", "Ring R", "右指", "Ring R", "Bague D" };
    private static readonly string[] RingLeft = { "Anel E", "Ring L", "左指", "Ring L", "Bague G" };
    private static readonly string[] Weapon = { "Arma", "Weapon", "武器", "Waffe", "Arme" };
    private static readonly string[] OffHand = { "2ª mão", "Off hand", "サブ", "Nebenh.", "Main sec." };

    public static readonly string[] TabExamine = { "Examinar", "Examine", "調べる", "Untersuchen", "Examiner" };
    public static readonly string[] TabLanguage = { "Idioma", "Language", "言語", "Sprache", "Langue" };
    public static readonly string[] Talk = { "Conversar", "Talk", "話す", "Ansprechen", "Parler" };
    public static readonly string[] CannotExamine = { "Esse alvo não pode ser examinado.", "This target cannot be examined.", "この対象は調べられません。", "Dieses Ziel kann nicht untersucht werden.", "Cette cible ne peut pas être examinée." };
    public static readonly string[] CommandHelp = { "Examina o NPC selecionado.", "Examine the targeted NPC.", "ターゲット中のNPCを調べます。", "Untersucht den anvisierten NPC.", "Examine le PNJ ciblé." };
    public static readonly string[] SelectHint = { "Selecione um NPC e use /hdilom.", "Target an NPC and use /hdilom.", "NPCをターゲットして /hdilom を使ってください。", "NPC anvisieren und /hdilom nutzen.", "Ciblez un PNJ et utilisez /hdilom." };
    public static readonly string[] TryAll = { "Experimentar tudo", "Try on everything", "すべて試着", "Alles anprobieren", "Tout essayer" };
    public static readonly string[] TryOn = { "Experimentar", "Try on", "試着", "Anprobieren", "Essayer" };
    public static readonly string[] Link = { "Link no chat", "Link in chat", "チャットにリンク", "Im Chat verlinken", "Lien dans le chat" };
    public static readonly string[] Copy = { "Copiar nome", "Copy name", "名前をコピー", "Namen kopieren", "Copier le nom" };
    public static readonly string[] Search = { "Procurar item", "Search for item", "アイテムを探す", "Gegenstand suchen", "Rechercher l'objet" };
    public static readonly string[] RightClickOption = { "Menu no botão direito (NPCs)", "Right-click menu (NPCs)", "右クリックメニュー（NPC）", "Rechtsklick-Menü (NPCs)", "Menu clic droit (PNJ)" };
    public static readonly string[] Block = { "Não examinar este NPC", "Never examine this NPC", "このNPCを調べない", "Diesen NPC nie untersuchen", "Ne plus examiner ce PNJ" };
    public static readonly string[] BlockQuestion = { "Bloquear {0}?", "Block {0}?", "{0}をブロックしますか？", "{0} blockieren?", "Bloquer {0} ?" };
    public static readonly string[] Yes = { "Sim, bloquear", "Yes, block", "ブロックする", "Ja, blockieren", "Oui, bloquer" };
    public static readonly string[] Cancel = { "Cancelar", "Cancel", "キャンセル", "Abbrechen", "Annuler" };
    public static readonly string[] Blocked = { "NPCs bloqueados", "Blocked NPCs", "ブロック中のNPC", "Blockierte NPCs", "PNJ bloqués" };
    public static readonly string[] Unblock = { "Desbloquear", "Unblock", "解除", "Freigeben", "Débloquer" };
    public static readonly string[] HoverHint = { "Botão direito: opções", "Right-click: options", "右クリック：メニュー", "Rechtsklick: Optionen", "Clic droit : options" };
    public static readonly string[] CenterHint = { "Clique em uma peça para ver detalhes. Botão direito para experimentar.", "Click a piece for details. Right-click to try it on.", "装備をクリックで詳細、右クリックで試着。", "Teil anklicken für Details, Rechtsklick zum Anprobieren.", "Cliquez sur une pièce pour les détails, clic droit pour l'essayer." };
    public static readonly string[] Exclusive = { "Peça exclusiva de NPC", "NPC-only piece", "NPC専用装備", "Nur für NPCs", "Pièce réservée aux PNJ" };
    public static readonly string[] Identical = { "Aparência idêntica (sugestões)", "Identical look (suggestions)", "同じ見た目（おすすめ）", "Identisches Aussehen (Vorschläge)", "Apparence identique (suggestions)" };
    public static readonly string[] IdenticalNote = { "Mesmo modelo e textura da peça acima. Clique para experimentar.", "Same model and texture as the piece above. Click to try on.", "上の装備と同じモデル・テクスチャ。クリックで試着。", "Gleiches Modell und gleiche Textur wie oben. Zum Anprobieren klicken.", "Même modèle et même texture que ci-dessus. Cliquez pour essayer." };
    public static readonly string[] NoSimilar = { "Nenhum item de jogador usa este modelo.", "No player item uses this model.", "このモデルを使うプレイヤー装備はありません。", "Kein Spielergegenstand nutzt dieses Modell.", "Aucun objet joueur n'utilise ce modèle." };

    // Na ordem dos graus de SimilarItem.Level.
    public static readonly string[][] Levels =
    {
        new[] { "Visual idêntico", "Identical look", "見た目が同じ", "Identisches Aussehen", "Apparence identique" },
        new[] { "Mesma cor, detalhes diferentes", "Same colors, details differ", "同じ色、細部が違う", "Gleiche Farben, andere Details", "Mêmes couleurs, détails différents" },
        new[] { "Mesmo formato, outra cor", "Same shape, other colors", "同じ形、色違い", "Gleiche Form, andere Farben", "Même forme, autres couleurs" },
    };

    public static readonly string[] NoDye = { "não aceita todas as tinturas do NPC", "cannot take all of the NPC's dyes", "NPCの染色をすべて再現できません", "nicht alle NPC-Färbungen möglich", "n'accepte pas toutes les teintures du PNJ" };
}
