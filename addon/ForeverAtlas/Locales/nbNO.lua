local _, ns = ...
local locale = ns.Read(GetLocale, "string")
if locale ~= "nbNO" and locale ~= "nb" then return end

ns.L.slashHelp = "Bruk /fatlas, /fatlas status, /fatlas stale, /fatlas due [karakter], /fatlas session eller /fatlas export."
ns.L.relativeAge = { justNow = "akkurat nå", past = "for %d %s siden", day = "d.", hour = "t.", minute = "min." }
ns.L.due = {
    title = "Lagret agenda for %s · Lagret %s",
    stale = " · utdatert; oppdater agendaeksporten i appen.",
    row = "%s · %s: %s",
    staleSnapshot = " (utdatert øyeblikksbilde)",
    empty = "Ingen kommende frister i de lagrede dataene.",
    unknownCharacter = "Ingen lokalt observerte karakterer har det navnet.",
    ambiguous = "Flere observerte karakterer har det navnet. Logg inn på karakteren og bruk /fatlas due uten navn.",
    unavailable = "Ingen gyldig lagret agenda for den karakteren. Eksporter agendaen i appen, skriv den med Connector og last inn på nytt manuelt.",
    kinds = {
        ["profession-cooldown"] = "Nedkjølingstid for yrke", ["lockout-reset"] = "Nullstilling av låsing", ["timer-due"] = "Tidsfrist",
        ["mail-expiry"] = "Post utløper", reminder = "Påminnelse", ["gold-goal"] = "Frist for gullmål",
    },
}
ns.L.stale = {
    title = "Manglende observasjoner eller øyeblikksbilder eldre enn %d dager på denne karakteren:",
    noGaps = "Ingen manglende observasjoner eller øyeblikksbilder eldre enn %d dager i aktiverte, støttede deler.",
    noCharacter = "Ingen observasjon av denne karakteren ennå.",
    noClock = "Kan ikke sjekke alderen på observasjonene: Klokken er utilgjengelig.",
    disabled = "Karakterobservasjon er slått av i innstillingene.",
    row = "%s (%s): %s",
    unknown = "mangler gyldig observasjonstidspunkt", stale = "utdatert", staleAge = "utdatert, registrert %s",
    sections = {
        bags = "Vesker", bank = "Bank", mail = "Post", auctionMail = "Auksjonspost", equipment = "Utstyr",
        money = "Gullbeholdning", currencies = "Valutaer", professions = "Yrker", recipes = "Oppskrifter og nedkjølingstider",
        stats = "Karakterstatistikk", talents = "Talenter", quests = "Oppdragslogg", questHistory = "Fullførte oppdrag",
        reputation = "Omdømme", lockouts = "Lockouts", auctions = "Auksjoner", worldBuffs = "Verdensforsterkninger",
        playedTime = "Nivå og erfaring", mounts = "Riddyr", clientBuild = "Klientbygg",
        legacyPoints = "Legacy-poeng", wellRested = "Well Rested", legacyChallenges = "Legacy-utfordringer", libraryBooks = "Bibliotekbøker",
    },
    actions = {
        login = "Logg inn på denne karakteren med addonen aktivert.",
        bank = "Åpne den personlige banken på denne karakteren.",
        mail = "Åpne postkassen på denne karakteren.",
        professions = "Åpne yrkesvinduene dine på denne karakteren.",
        lockouts = "Åpne raidinformasjonspanelet på denne karakteren.",
        auctions = "Åpne egne auksjonsoppføringer på denne karakteren.",
        libraryBooks = "Lever inn et bibliotekboksoppdrag på denne karakteren med addonen aktivert.",
    },
}

ns.L.agendaKinds["timer-due"] = "Tidsfrist"
ns.L.loginAgenda = {
    enable = "Vis lagret agenda ved innlogging", disable = "Skjul lagret agenda ved innlogging",
    title = "Forever Atlas · Innloggingsagenda", dismiss = "Lukk", cacheAge = "Lagret: %s · ikke i sanntid",
    expired = " · utdatert; oppdater agendaeksporten i appen.", stale = " · utdatert", unknownAge = "ukjent alder",
    dates = "Tidsfrister og post som utløper de neste 24 timene", noDates = "Ingen kommende tidsfrister eller post i denne eksporten.",
    checklist = "Lagret innloggingssjekkliste", noChecklist = "Ingen sjekklistepunkter i denne eksporten.",
    checklistUnavailable = "Denne eksporten inneholder ingen innloggingssjekkliste.",
    kindLabel = "%s: %s", dateRow = "%s · %s", evidenceRow = "%s · %s",
    rows = {
        mail = "Post utløper: %s", repair = "Trenger reparasjon", bags = "Lite veskeplass: %d/%d ledige",
        ["bags-unknown"] = "Ukjent veskeplass", cooldown = "Klar ved siste observasjon: %s",
        ["cooldown-inferred"] = "Kan være klar: %s", timer = "Tidspunkt nådd ved siste observasjon: %s",
        ["timer-inferred"] = "Tidspunktet kan være nådd: %s", reminder = "Påminnelse som forfaller: %s",
        today = "Dagens forslag: %s", ["today-verify"] = "Sjekk dagens forslag: %s",
    },
    verify = {
        mail = "Sjekk posten (registrert utløp: %s)", repair = "Sjekk holdbarhet", bags = "Sjekk veskeplass (registrert: %d/%d ledige)",
        cooldown = "Sjekk nedkjølingstid: %s", ["cooldown-inferred"] = "Sjekk nedkjølingstid: %s",
        timer = "Sjekk tidspunktet: %s", ["timer-inferred"] = "Sjekk tidspunktet: %s", today = "Sjekk dagens forslag: %s",
    },
}

ns.L.dataBroker = {
    due = "Atlas: %d forfaller", suggested = "Atlas: %d forslag", unknown = "Atlas: ?",
    agenda = "Agenda", recommendations = "Anbefalinger", age = "%s · Alder på lagrede data: %s",
    dueWindow = "Lagrede agendapunkter som forfaller de neste 24 timene", cached = "Lagrede forslag, ikke råd i sanntid",
    agendaRow = "%s · %s", expired = "Lagrede data er utløpt.", unavailable = "Ingen gyldige lagrede data for denne karakteren.",
    crossAlt = "Neste frister på tvers av lagrede karakterer · alder på observasjonene", noDue = "Ingen kommende frister i denne eksporten.",
    altRow = "%s · %s · %s · %s", workspace = "Arbeidsområde",
    open = "Klikk for å åpne Forever Atlas.",
}

ns.L.tooltipAlsoOn = {
    row = "Også hos: %s %s (%s siden)",
    locations = { bags = "vesker %d", bank = "bank %d", mail = "post %d", auction = "auksjon %d" },
}

ns.L.holdingsSearch = {
    title = "Hvor er den?", input = "Søk i lagret beholdning etter gjenstandsnavn eller ID",
    age = "Beholdning eksportert %s",
    coverage = "Bare observerte antall vises. Øvrig beholdning er ukjent. Prøv gjenstands-ID-en hvis navnet mangler.",
    unavailable = "Ingen gyldig lagret beholdning for denne karakteren. Eksporter den fra Beholdning i appen.",
    deferred = "Beholdningssøk overlates til %s så lenge den er lastet inn.",
    noMatch = "Ingen treff i de lagrede dataene. Beholdningen kan være ukjent eller utdatert.",
    namedItem = "%s (#%d)", itemId = "Gjenstand #%d", owner = "%s · %s · Eldste observasjon: %s",
    more = "Viser %d av %d treff. Avgrens søket for å se flere.",
}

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
