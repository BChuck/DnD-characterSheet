namespace DndCharacterSheet;

// A page owns the current scope only while it is mounted. Outside a character
// screen, the reference keeps a separate set of browsing preferences.
internal sealed class ReferenceScope
{
    internal static readonly (string Id, string Title)[] Sourcebooks =
    [
        ("sword-coast", "Sword Coast Adventurer’s Guide"),
        ("tashas", "Tasha’s Cauldron of Everything"),
        ("xanathars", "Xanathar’s Guide to Everything (Deluxe)"),
        ("curse-of-strahd", HauntedOneRules.Source),
        ("mordenkainens", "Mordenkainen’s Tome of Foes"),
        ("eberron", "Eberron: Rising from the Last War"),
        ("strongholds", "Strongholds & Followers")
    ];

    internal sealed record Selection(bool Advanced, HashSet<string> Books, string Label);
    internal Selection? Current { get; set; }
    internal Microsoft.AspNetCore.Components.EventCallback Open { get; set; }

    internal static HashSet<string> ForSheet(CharacterReviewData sheet)
    {
        var books = PlayRules.Books(sheet);
        books.Remove("");
        foreach (var book in Sourcebooks)
            if (sheet.Books.Contains(book.Title)) books.Add(book.Id);
        return books;
    }

    internal static bool Includes(string code, bool advanced, HashSet<string> books) => code switch
    {
        "PHB" => !advanced,
        "A5E" => advanced,
        "TCE" => books.Contains("tashas"),
        "XGE" => books.Contains("xanathars"),
        "SCAG" => books.Contains("sword-coast"),
        "MTF" => books.Contains("mordenkainens"),
        _ => false
    };
}
