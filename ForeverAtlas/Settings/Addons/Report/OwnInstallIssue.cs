namespace ForeverAtlas.Settings.Addons.Report;

/// <summary>Fixed, bilingual install guidance shared with the Connector. No filesystem text crosses this boundary.</summary>
public sealed record OwnInstallIssue(string Code, string En, string Nb)
{
    static readonly OwnInstallIssue[] _known =
    [
        new("nested-folder", "Remove the extra layer so the TOC is directly in Interface/AddOns/ForeverAtlas.", "Fjern det ekstra mappenivået, slik at TOC-filen ligger direkte i Interface/AddOns/ForeverAtlas."),
        new("wrong-game-folder", "Use the Forever game's Interface/AddOns folder, not Retail or Classic. Check addonsInstall.", "Bruk Forever-spillets Interface/AddOns-mappe, ikke Retail eller Classic. Kontroller addonsInstall."),
        new("duplicates", "Multiple copies found. Keep one current copy in Forever's AddOns folder.", "Flere kopier funnet. Behold én oppdatert kopi i Forever-spillets AddOns-mappe."),
        new("duplicates-different-versions", "Copies with different TOC versions found. Keep one current copy in Forever's AddOns folder.", "Fant kopier med ulike TOC-versjoner. Behold én oppdatert kopi i Forever-spillets AddOns-mappe."),
        new("account-folder-copy", "WTF/Account is not an addon folder. Install under the Forever game's Interface/AddOns.", "WTF/Account er ikke en addonmappe. Installer under Forever-spillets Interface/AddOns."),
        new("toc-missing", "Atlas's TOC is missing. Extract the entire addon and put its TOC directly in Interface/AddOns/ForeverAtlas.", "Atlas mangler TOC-filen. Pakk ut hele addonet slik at TOC-filen ligger direkte i Interface/AddOns/ForeverAtlas."),
        new("not-installed", "Place the ForeverAtlas folder in the Forever game's Interface/AddOns and restart the game.", "Legg mappen ForeverAtlas i Forever-spillets Interface/AddOns og start spillet på nytt."),
        new("no-saved-variables", "Atlas is installed but has no SavedVariables yet. Enable it, log in to a character, then log out once or use /reload.", "Atlas er installert, men har ingen SavedVariables ennå. Aktiver addonet, logg inn på en karakter og logg ut én gang eller bruk /reload."),
        new("scan-incomplete", "Some folders could not be checked. Check permissions, links and the approved game folders.", "Noen mapper kunne ikke kontrolleres. Kontroller tillatelser, lenker og de godkjente spillmappene."),
    ];

    public static OwnInstallIssue[]? Describe(string[]? codes) => codes is null ? null :
        _known.Where(issue => codes.Take(16).Contains(issue.Code, StringComparer.Ordinal)).ToArray();
}
