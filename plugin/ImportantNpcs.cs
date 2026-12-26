using System;
using System.Collections.Generic;

namespace HDILOM;

// O jogo não tem uma marca de "NPC importante", então usamos uma lista
// com os nomes em inglês (funciona em qualquer idioma do cliente).
// Para proteger outro personagem, basta adicionar o nome aqui.
internal static class ImportantNpcs
{
    public static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "Alphinaud", "Alisaie", "Y'shtola", "Thancred", "Urianger", "Estinien", "G'raha Tia",
        "Krile", "Tataru", "Yda", "Lyse", "Papalymo", "Minfilia", "Ryne", "Gaia", "Moenbryda",
        "Cid", "Nero", "Biggs", "Wedge", "Merlwyb", "Kan-E-Senna", "Raubahn", "Nanamo Ul Namo",
        "Pipin", "Aymeric", "Lucia", "Hilda", "Haurchefant", "Ysayle", "Count Edmont de Fortemps",
        "Hien", "Yugiri", "Gosetsu", "Gaius", "Jullus", "Fourchenault", "Ameliance",
        "Emet-Selch", "Hythlodaeus", "Venat", "Hermes", "Meteion", "Elidibus", "Zenos", "Zero",
        "Vrtra", "Varshahn", "Wuk Lamat", "Koana", "Erenville", "Gulool Ja Ja", "Bakool Ja Ja",
        "Zoraal Ja", "Sphene", "Otis", "Hildibrand", "Nashu Mhakaracca", "Godbert",
    };
}
