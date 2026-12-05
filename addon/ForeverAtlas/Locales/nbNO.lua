local _, ns = ...
local locale = ns.Read(GetLocale, "string")
if locale ~= "nbNO" and locale ~= "nb" then return end

ns.L.sellHints = {
    title = "Salgstips fra observerte auksjoner",
    notice = "Kun veiledende. Prisbåndet er relativt til markedsverdien da varen ble lagt ut, ikke dagens pris. Varer som ikke vises, har ukjent salgstips.",
    unknown = "Salgstips: ukjent (ingen prisbånd med dekning i dagens data)",
    row = "Salgstips: %s · %.1f%% observert salgsandel (n=%d) · per %s",
    bands = { below = "Under markedsverdi", near = "Nær markedsverdi", above = "Over markedsverdi" },
    item = "Vare #%d",
    previous = "Forrige tips",
    next = "Neste tips",
}
