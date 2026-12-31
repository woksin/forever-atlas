local _, ns = ...
local locale = ns.Read(GetLocale, "string")
if locale ~= "nbNO" and locale ~= "nb" then return end

ns.L.storage.sections.pvpProgress = "PvP-rang og ære (ubekreftet)"
ns.L.slashCommands = {
    title = "Skråstrekkommandoer", row = "%s · %s · %s", character = "[karakter]",
    cacheRequired = "Krever lagret eksport", cacheOptional = "Krever ikke lagret eksport",
    suggest = "Ukjent Atlas-kommando. Mente du %s? Bruk %s for å se alle kommandoene.",
    unknown = "Ukjent Atlas-kommando. Bruk %s for å se alle kommandoene.",
    open = "Åpne Nå-siden.", help = "Vis tilgjengelige kommandoer.",
    status = "Vis status for lokal eksport og innsamling.", stale = "Vis manglende eller gamle observasjoner og hvordan de kan oppdateres.",
    cost = "Vis målt ressursbruk for dette tillegget.", due = "Vis kommende lagrede agendafrister for deg eller en navngitt karakter.",
    panel = "Vis eller skjul det kompakte panelet for agenda og innkjøp.",
    plan = "Vis eller skjul øktplanen.",
    session = "Åpne kontrollene for manuelle farmøkter.", export = "Klargjør en lokal SavedVariables-eksport.",
    watch = "Administrer oppdrag du følger. Utelat argumenter for å se syntaksen.",
    repeatable = "Administrer antakelser om gjentakende oppdrag. Utelat argumenter for å se syntaksen.",
    note = "Lagre et privat journalnotat eller åpne notatfeltet.", noteArgument = "[tekst]",
}
ns.L.planHud = {
    title = "Øktplan", missing = "Ingen plan er eksportert.", unavailable = "Ingen gyldig øktplan for denne innloggingen. Eksporter en gjeldende plan og last inn på nytt manuelt.",
    step = "Steg %d/%d · %s · %02d:%02d igjen", upcoming = "Neste: %s", next = "Neste", skip = "Hopp over", finish = "Avslutt planen",
    expired = "Tiden er ute for %s. Velg Neste eller Hopp over når du er klar.",
    debrief = "Plan: %d min · observert siden start: %s · mynter: %s · XP: %s · fullført: %d · hoppet over: %d",
}
ns.L.dingSplit = {
    elapsed = "Nivå %d etter %s spilt", comparison = "%s (%s%s mot din beste tid)",
    hours = "%dt %dm", minutes = "%dm", seconds = "%ds",
    enable = "Vis nivåtider", disable = "Skjul nivåtider",
}
ns.L.quickNote = {
    title = "Privat journalnotat", save = "Lagre", cancel = "Avbryt",
    saved = "Notatet er lagret lokalt. Importer det i appen etter utlogging eller ny innlasting.",
    savedAtLimit = "Notatet er lagret lokalt og erstatter karakterens eldste lokale notat.",
    invalid = "Skriv inn ren notattekst (opptil 500 byte).", unavailable = "Kunne ikke lagre eller åpne et notat akkurat nå.",
}
ns.L.craftQueue = "Produksjonskø"
ns.L.craftQueueText = {
    unavailable = "Ingen gyldig produksjonskø for denne karakteren og spillversjonen. Eksporter fra Verksted og last inn grensesnittet på nytt manuelt.",
    cachedAt = "Produksjonskø eksportert %s", empty = "Ingen uavkryssede produksjonssteg ble eksportert for denne karakteren.",
    notice = "Lag gjenstandene manuelt. Avkryssing anslår fremdrift fra økninger i sekkene etter at panelet ble åpnet. Flytting og kjøp kan også telle. Ingenting sendes tilbake til appen.",
    recipe = "Oppskrift nr. %d", row = "%d. %s: %.0f × %s", intermediate = "Mellomprodukt", final = "Sluttprodukt",
    checked = "[x] Økning i sekkene observert", pending = "[ ] Venter på nok nye gjenstander i sekkene",
    unknownOutput = "[ ] Ukjent produkt. Kryss av steget i appen.", noCount = "[ ] Sekkebeholdningen er ukjent",
}
ns.L.addonCost = {
    notSaved = "Ingen måling av tilleggets ressursbruk ble lagret.", unknown = "ukjent",
    row = "Delvis, ubekreftet måling: mellomlagret minnebruk %s, samlet CPU-tid %s, anslått størrelse på SavedVariables %s.",
    verdict = "Gjør Atlas spillet tregere? Ukjent. Tallene alene gir ikke svar.",
    scans = "Skanninger denne økten: %d utsatt, %d forkastet (ikke observert), %d kjørt.",
}
ns.L.repeatableQuests = {
    help = "Ubekreftede antakelser: /fatlas repeatable ID daily|weekly KOBBER|- RYKTE|- flag|noflag. Bruk flag bare hvis du tror fullføringsflagget nullstilles. Fjern: /fatlas repeatable remove ID.",
    limit = "Du kan angi opptil 16 gjentakende oppdrag.", saved = "Antakelser om gjentakende oppdrag ble lagret.",
}
ns.L.watch = {
    help = "Følg oppdrag: /fatlas watch 123, 456; etikett; valgfri gruppe (oppdragslenker virker også). Fjern: /fatlas watch remove 123, 456. Vis listen: /fatlas watch list.",
    limit = "Du kan følge opptil 64 oppdrags-ID-er.", saved = "Oppdragslisten er lagret.", empty = "Ingen oppdrag følges.",
}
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
        bags = "Vesker", bank = "Bank", mail = "Post", auctionMail = "Auksjonspost", equipment = "Utstyr", itemSetProgress = "Gjenstandssett (ubekreftede verktøytipsdata)", repairQuote = "Reparasjonspris (ubekreftede klientdata)",
        money = "Gullbeholdning", currencies = "Valutaer", professions = "Yrker", recipes = "Oppskrifter og nedkjølingstider",
        stats = "Karakterstatistikk", talents = "Talenter", specSnapshot = "Spesialisering (ubekreftet)", quests = "Oppdragslogg", questHistory = "Fullførte oppdrag",
        questItemNeeds = "Oppdragsmål",
    gatheringNodes = "Egne sankesteder",
    questRewardOffers = "Tilbudte oppdragsbelønninger",
    reputation = "Omdømme", lockouts = "Lockouts", auctions = "Auksjoner", worldBuffs = "Verdensforsterkninger",
        realmClock = "Servertid (ubekreftet)",
        playedTime = "Nivå og erfaring", hearth = "Bindested og hjemstein", flightMaps = "Flyrutekart", companions = "Kjæledyr", titles = "Titler", toys = "Leker", mounts = "Riddyr", clientBuild = "Klientbygg",
        addonCost = "Ressursbruk for Forever Atlas (ubekreftet)",
        pvpProgress = "PvP-rang og ære (ubekreftet)",
        legacyPoints = "Legacy-poeng", wellRested = "Well Rested", legacyChallenges = "Legacy-utfordringer", libraryBooks = "Bibliotekbøker",
    },
    actions = {
        addonCost = "Bruk /fatlas cost på denne karakteren.",
        login = "Logg inn på denne karakteren med addonen aktivert.",
        bank = "Åpne den personlige banken på denne karakteren.",
        repairQuote = "Åpne en reparatør på denne karakteren.",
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

ns.L.storage.sections.auctionPosts = "Publiserte auksjoner"
ns.L.storage.sections.realmClock = "Servertid (ubekreftet)"
ns.L.storage.sections.hearth = "Bindested og hjemstein"
ns.L.storage.sections.flightMaps = "Flyrutekart"

ns.L.tooltipAlsoOn = {
    row = "Også hos: %s %s (%s)",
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

ns.L.opportunityChecklist = {
    title = "Sjekkliste for muligheter",
    notice = "Kun manuell sjekk. Kontroller gjeldende auksjoner og stabelstørrelser selv.",
    item = "%s (#%d) · %d stk.",
    price = "Maks. enhetspris: %.0f kobber",
    priceLot = "Maks. enhetspris: %.0f kobber per %.0f stk.",
    priceInApp = "Pris: se appen",
    evidence = "Datagrunnlagets alder ved eksport: %s · utløper %s",
    bands = { ["under-hour"] = "Under én time", ["under-day"] = "1–24 timer", ["day-or-more"] = "Ett døgn eller mer" },
}

ns.L.noAdviceReason = "%s — %s."
ns.L.tabs = { now = "Nå", inventory = "Vesker", goals = "Mål", session = "Økt", more = "Mer" }
ns.L.today, ns.L.agenda, ns.L.shopping, ns.L.raidPrep, ns.L.sell = "I dag", "Agenda", "Handleliste", "Raidforberedelser", "Selg"
ns.L.characters, ns.L.professions, ns.L.timers = "Karakterer", "Yrker", "Tidtakere"
ns.L.guide, ns.L.settings, ns.L.hub, ns.L.route = "Guide / handleliste", "Innstillinger", "Atlas-oversikt", "Rute"
ns.L.moreBack = "< Tilbake til Mer"
ns.L.now = {
    due = "Neste frist: %s", mail = "Post utløper: %s", mailSeen = "%s (innboks sett %s)", goal = "Neste steg mot mål: %s",
    route = "Rute, første stopp: %s", advice = "Råd laget %s", unknown = "ukjent", nothing = "ingen oppført",
    oldCache = "ukjent (lagret eksport er gammel)",
    oldAdvice = "Rådene er gamle (laget %s): eksporter nye råd i appen, og skriv /reload.",
    noAdvice = "%s: eksporter nye råd i appen, og skriv /reload.",
}
ns.L.adviceReasons = {
    invalidScope = "Ugyldig omfang for rådene", invalidTimestamps = "Ugyldige tidspunkter i rådene", unsupportedSchema = "Rådene bruker et skjema som ikke støttes",
    invalidContent = "Ugyldig innhold i rådene", none = "Ingen råd fra følgeappen", duplicateStep = "Gjentatt guidetrinn",
    invalidItemCache = "Ugyldig lagret gjenstandsliste", scopeUnavailable = "Omfanget for rådene er utilgjengelig",
    scopeMismatch = "Rådene tilhører en annen karakter, konto eller spillbygg",
    noGuideSteps = "Anbefalinger fra Connector inneholder ikke guidetrinn eller nettopriser for markedet",
    clockUnavailable = "Klokken for rådene er utilgjengelig, eller rådene er ikke gyldige ennå", expired = "Rådene fra følgeappen er utløpt",
}
ns.L.ageUnknown = "ukjent"
ns.L.currentSuffix = " (nåværende)"
ns.L.unknownCharacter = "Ukjent karakter"
ns.L.itemFallback = "Gjenstand #%s"
ns.L.durationDays = "%dd %dt"
ns.L.partialSources = "; delvise kilder"
ns.L.locationNames = { bags = "vesker", bank = "bank", mail = "post", equipment = "utstyr" }
ns.L.completeness = { complete = "komplett", partial = "delvis", unknown = "ukjent", disabled = "av", observed = "observert" }
ns.L.paging = { page = "Side %s av %s", previous = "Forrige side", next = "Neste side" }
ns.L.windowText = {
    up = "Opp", down = "Ned", footer = "LAGREDE ØYEBLIKKSBILDER  /  DATAENE ER IKKE I SANNTID  /  /fatlas export",
    afterCombat = "Åpne Forever Atlas etter kamp.", unavailable = "Forever Atlas-vinduet er utilgjengelig.",
}
ns.L.chat = {
    noExport = "Ingen observerte karakterer, eller eksporttidspunktet er utilgjengelig.", writtenOnLogout = "dataene skrives ved utlogging eller /reload",
    selectImport = "Velg ForeverAtlas.lua i følgeappens manuelle import. Ingen data er sendt.",
    privateExport = "Privat eksport. Inneholder personopplysninger. Behold den til eget bruk.",
    status = "skjema %d, generasjon %d, karakterer %d.", statusRow = "%s: %s (%s)", secondsOld = "%d s gammel", ageUnknown = "ukjent alder",
    savedVariablesChanged = "SavedVariables er utilgjengelig eller støttes ikke; eksisterende data ble ikke endret.",
    savedVariables = "SavedVariables er utilgjengelig eller støttes ikke.",
    slashRegistered = "Skråstrekkommandoen er allerede registrert; bruk Forever Atlas-knappen ved minikartet.",
    slashTaken = "/fatlas er allerede registrert av en annen addon; bruk Forever Atlas-knappen ved minikartet.",
}
ns.L.exportState = {
    notPrepared = "ikke klargjort", unknown = "ukjent", unavailable = "utilgjengelig",
    export = "Sist klargjorte eksport: %s · generasjon %s", import = "Siste import fra følgeappen: %s", advice = "Siste råd: %s",
}
ns.L.commandCenter = {
    title = "Kommandosentral", withoutCompanion = "Lokale observasjoner og farmjournalen fungerer uten følgeappen.",
    bank = "Åpne den personlige banken din for å observere innholdet.",
    mail = "Åpne postkassen for å observere gjenstander og penger i posten etter at innboksen er oppdatert. Pengeavlesningen er ubekreftet på Forever.",
    professions = "Åpne dine egne yrkesvinduer for å observere ferdigheter og oppskrifter.",
    lockouts = "Åpne spillets raidinformasjonspanel for å oppdatere lockouts, der det støttes.",
    actions = "Lagrede handlinger · %s", source = "%s · modell %s · %s", noActions = "Ingen handlinger i denne planen.",
    reason = "%s (%s sikkerhet; %s)", prerequisite = "Forutsetning: %s", assumes = "Forutsetter: %s", alternative = "Alternativ: %s",
    itemsTitle = "Lagrede gjenstandsanbefalinger · %s", build = "Spillbygg: %s", noItems = "Ingen gjenstandsanbefalinger i disse dataene.",
    item = "%s. %s (#%s)", reasonCode = "Årsak: %s", copper = "Kobber: %s", copperCached = "%s (lagret)",
}
ns.L.charactersPanel = {
    notice = "Bare karakterer observert på denne kontoen. Lagring som ikke er åpnet eller er utilgjengelig, er ikke tom.",
    title = "%s · %s", level = "Nivå %s", levelUnknown = "Ukjent nivå",
    summary = "%s / %s · %s observert · %s", classUnknown = "Ukjent klasse", factionUnknown = "Ukjent fraksjon",
    seen = "Sett %s · Vesker %s · Bank %s · Post %s",
}
ns.L.inventoryPanel = {
    notice = "Bare observerte vesker, bank, post og utstyr. Bruk gjenstands-ID når klienten ikke har lagret et navn.",
    none = "Ingen observerte gjenstander samsvarer.", item = "%s (#%s) · %s observert", position = "%s ×%s", ownerRow = "%s — %s | %s%s",
    more = "Flere observerte karakterer har denne gjenstanden.", dated = "%s %s",
    groups = { bag = "veske", bank = "bank", mail = "post", equipped = "utstyrt" },
}
ns.L.professionsPanel = {
    notice = "Åpne dine egne yrkesvinduer for å oppdatere. Observerte oppskriftslister er ufullstendige og ingen garanti for tilgjengelighet.",
    expanded = "[-] %s · %s oppskrifter observert · %s", collapsed = "[+] %s · %s oppskrifter observert · %s",
    recipe = "Oppskrift #%s · %s", recipeNumber = "Oppskrift #%s", noOutput = "Ingen kjent gjenstand som resultat",
    listUnknown = "%s · ukjent oppskriftsliste", none = "Ingen yrkesobservasjoner ennå.", unknownRecipe = "Ukjent oppskrift",
}
ns.L.timersPanel = {
    notice = "Øyeblikksbilder av denne og andre karakterer. Nullstilling og klartider er ikke garantert etter siste observasjon.",
    refresh = "Oppdater denne visningen (ingen spillforespørsler)", coverage = "Lockouts: %s · Oppskrifter: %s", row = "%s — %s",
    recipeRow = "%s — %s · %s", more = "Flere tidtakere er lagret i den lokale eksporten.",
    noLockouts = "Ingen lockout-rader i dette øyeblikksbildet.", noCooldowns = "Ingen nedkjølingstider for oppskrifter observert.",
    none = "Ingen tidtakere observert. Åpne yrkes- eller raidinformasjonspanelet for å oppdatere.",
    notLocked = "Ikke låst ved observasjonen", readyUnknown = "Ukjent klartid", readyAtObservation = "Klar ved observasjonen",
    inferredReady = "Antatt klar · sjekk i spillet", due = "Klar om %s (øyeblikksbilde)",
}
ns.L.guidePanel = {
    scope = "For %s · %s · %s", notice = "Klikk på et trinn for å merke det manuelt. Ingen kjøp, bevegelser eller andre handlinger i spillet utføres.",
    empty = "Ingen guidetrinn i denne planen.", done = "[Ferdig] %s. %s%s", pending = "[ ] %s. %s%s", detail = " — %s × %s",
}
ns.L.sessionPanel = {
    search = "Søk etter gjenstander med navn eller gjenstands-ID", clear = "Tøm", cost = "Manuell kostnad (kobber)",
    note = "Lokalt notat (ingen privat informasjon)", save = "Lagre", saved = "Detaljene er lagret for denne økten.",
    invalid = "Bruk en hel, ikke-negativ kostnad og et vanlig notat, eller la feltene stå tomme.",
    afterCombat = "Endre økten etter kamp.",
    ghostRoute = "Sammenligningsrute: %s", ghostNone = "Ingen rute",
    ghostEstimate = "Tilleggets anslag: %s/t", ghostUsual = "Din vanlige realiserte takt: %s/t · %s", ghostBest = "Din beste realiserte takt: %s/t · %s",
    ghostAhead = "%s/t foran", ghostBehind = "%s/t bak", ghostEven = "samme takt",
    ghostPossibleBest = "mulig ny rekord (bekreftes etter import)",
    valueUnavailable = "Foreløpig verdi er utilgjengelig uten priser fra følgeappen for dette omfanget.",
    valueOutOfRange = "Foreløpig verdi er utenfor visningsområdet.", valueNone = "Ingen lagret verdi for disse gjenstands-ID-ene.",
    value = "Foreløpig bytteverdi, ikke realisert inntekt: %s · %s/%s rader med pris · %s · %s",
    elapsed = "Medgått tid: %s · Observert rått gull (netto endring i pungen): %s",
    gainsNote = "Veskegevinster kan inkludere handler, uttak eller flytting mellom lagringssteder. Kjøp påvirker pungen. Dette er ikke fortjeneste.",
    receiptNote = "Lootmottak er klientrapporter og er ikke verifisert i Forever. Bevegelser i pungen er ikke fortjeneste.", noReceipts = "Ingen bekreftede lootmottak registrert.",
    manualCost = "Manuell kostnad (trekkes ikke fra automatisk): %s", noteRow = "Notat: %s",
    gaps = "Noen observasjoner var utilgjengelige eller avkortet.", noGains = "Ingen veskegevinster observert.",
    gainsUnknown = "Ukjente veskegevinster: Ingen sammenlignbare fulle øyeblikksbilder ennå.", lootRow = "%s × %s",
    running = "Økten pågår", paused = "Økten er satt på pause", pause = "Pause", resume = "Fortsett", finish = "Avslutt og arkiver",
    journal = "Farmjournal", pausedElsewhere = "Det finnes en pauset økt på %s. Fullfør den på den karakteren.",
    start = "Start en økt", enable = "Slå på karakteridentitet og øktinnsamling i innstillingene for å starte.",
    counted = "Bare tid mens økten pågår telles. Å laste inn på nytt eller logge ut setter økten på pause.",
    last = "Sist fullført · %s · %s", earlier = "Tidligere økter lagret lokalt", earlierRow = "%s · %s · %s · %s",
}
ns.L.storage.sections.xpGains = "Perioder med erfaringsgevinst"
ns.L.storage.sections.deaths = "Dødslogg"
ns.L.storage.sections.playSessions = "Automatiske spilløktskvitteringer"
ns.L.playersMet = {
    note = "Valgfritt: husk spillere i dine egne grupper i 30 dager. Aktiver også historikk i arbeidsområdet i appen. Slår du av funksjonen, slettes historikken i tillegget.",
    enable = "Registrer spillere du har møtt",
    disable = "Stopp registreringen og slett historikken i tillegget",
}
ns.L.qolTitle = "Hjelpefunksjoner"
ns.L.qolOptions = {
    { "mailSummary", "postoversikt" }, { "vendorJunk", "salgsråd for grå gjenstander" },
    { "vendorRepair", "reparasjonsestimat hos selger" }, { "tooltipItemLevel", "grunnleggende gjenstandsnivå i verktøytips" },
    { "questRewards", "salgsverdi for oppdragsbelønninger" },
}
ns.L.questRewards = {
    title = "Salgsverdi for oppdragsbelønninger · ubekreftet", unavailable = "Klienten oppgir ikke valgbare belønninger.",
    row = "%d. %s · salgsverdi per stk.: %s · %s", unnamed = "Belønning", priceUnknown = "ukjent",
    wanted = "På ønskelisten (ved eksport)", notWanted = "Ikke på ønskelisten (ved eksport)", wantedUnknown = "Ønskelistestatus ukjent",
}
ns.L.qolEnable = "Slå på %s"
ns.L.qolDisable = "Slå av %s"
ns.L.qolDeferred = "%s: Av mens %s er lastet inn, for å unngå overlappende funksjoner."
ns.L.qolRepairLimit = "Varselgrense for reparasjon: %d gull."
ns.L.qolRepairDecrease = "Senk varselgrensen for reparasjon med 1 gull"
ns.L.qolRepairIncrease = "Hev varselgrensen for reparasjon med 1 gull"
ns.L.storage.sections.trainerVisits = "Trenerbesøk"
ns.L.storage.sections.questItemNeeds = "Oppdragsmål"
ns.L.storage.sections.gatheringNodes = "Egne sankesteder"
ns.L.storage.sections.activeBuffs = "Aktive forsterkninger"
ns.L.storage.sections.personalWorldBuffs = "Personlig logg over verdensforsterkninger"
ns.L.storage.sections.questRewardOffers = "Tilbudte oppdragsbelønninger"
ns.L.storage.sections.rareSightings = "Observasjoner av sjeldne og elitefiender"
ns.L.storage.sections.hunterPets = "Jegerkjæledyr"
ns.L.storage.sections.disenchantYields = "Utbytte fra disenchant"
ns.L.storage.sections.instanceRecaps = "Instansrunder"
ns.L.storage.sections.ownLoot = "Eget mottatt bytte"
ns.L.storage.sections.professionSkillLines = "Observerte yrkesferdigheter"
ns.L.storage.sections.recipeBands = "Oppskriftsvanskelighet (ubekreftet Forever-API)"
ns.L.storage.sections.weaponSkillLines = "Våpen, forsvar og andre ferdigheter (ubekreftet)"
ns.L.storage.sections.companions = "Kjæledyr"
ns.L.storage.sections.titles = "Titler"
ns.L.storage.sections.toys = "Leker"
ns.L.storage.sections.recipeVendorSightings = "Oppskrifter og varer sett hos selgere"
ns.L.storage.sections.watchedQuests = "Avlesninger av fulgte oppdrag"
ns.L.storage.sections.repeatableQuests = "Gjentakende oppdrag"
ns.L.settingsPanel = {
    syncTitle = "Lokal synkronisering og personvern",
    syncNote = "Klienten skriver SavedVariables ved utlogging eller vanlig /reload. Addonen sender aldri data og utløser aldri en innlasting på nytt.",
    prepare = "Klargjør eksport · /fatlas export", limitReached = "Lagringsgrensen er nådd. Noen nye observasjoner ble ikke lagret.",
    captureFailed = "Noen klienthendelser eller observasjoner feilet. Logg ut og importer eksporten; Datadekning viser registrerte observatørfeil. Rå feilmeldinger lagres ikke.",
    windowTitle = "Vindu og startknapp", scale = "Ønsket skala: %.0f%% (tilpasses skjermen automatisk)",
    characterOnly = "Bruk innstillingene bare for denne karakteren",
    characterScope = "Du redigerer innstillingene for denne karakteren. Valg uten en egen innstilling følger kontostandarden.",
    accountScope = "Du redigerer kontostandarden. Slå på karakterinnstillingene igjen for å bruke karakterens lagrede valg.",
    scopeNote = "Observasjonskategorier, personverninnstillinger og listen over varer som aldri skal selges, deles alltid på kontoen.",
    decrease = "Reduser skala", increase = "Øk skala", showLauncher = "Vis knapp ved minikartet", hideLauncher = "Skjul knapp ved minikartet",
    categories = "Observasjonskategorier",
    categoriesNote = "Å slå av en kategori stopper nye observasjoner, men fjerner ikke tidligere øyeblikksbilder. Velg kategoriene som skal importeres i følgeappen.",
    on = "På", off = "Av", suspended = "Satt på vent", state = "[%s] %s",
    tooltips = "Tooltip-moduler", noHook = "Fant ingen støttet krok for gjenstands-tooltips i denne klienten.",
    overlap = "Linjer som overlapper, viker for kjente innlastede addoner; ingen data fra tredjeparter leses.", deferred = "Overlatt til %s",
    diagnostics = "Diagnostikk og tilbakestilling av data", hideDiagnostics = "Skjul diagnostikk av funksjoner", showDiagnostics = "Vis diagnostikk av funksjoner",
    capability = "%s: %s", apiPresent = "API finnes", apiUnavailable = "utilgjengelig",
    resetNote = "Dette sletter alle Atlas-observasjoner og -økter her og endrer importidentiteten. Kopier som allerede er importert, kan ikke slettes. Aktivert innsamling kan starte på nytt umiddelbart.",
    confirmReset = "Bekreft tilbakestilling av alle lokale Atlas-observasjoner", cancelReset = "Avbryt tilbakestilling", reset = "Tilbakestill alle lokale observasjoner…",
}
ns.L.tooltipPrices = {
    option = "Lagret markedspris med alder og kilde",
    current = "Atlas: %s (%s, %s, %s)", stale = "Atlas: %s (utdatert, %s, %s, %s)",
    sources = { ["own-scan"] = "egen skanning" },
    scan = "%d skanning", scans = "%d skanninger", day = "%d dag", days = "%d dager",
    depth = "%s over %s", warming = "varmer opp · %s",
    trend = " · %s mot 7-dagersmedianen",
    bestUse = {
        craft = "Beste bruk: lag %s (+%s) · %s", ["keep-for-goal"] = "Beste bruk: behold til mål · %s",
        vendor = "Beste bruk: selg til forhandler · %s", sell = "Beste bruk: selg · %s",
    },
}
ns.L.tooltipLastTrade = {
    option = "Du solgte eller kjøpte sist",
    sold = "Du solgte sist: %s per stk. · %s (%s)", bought = "Du kjøpte sist: %s per stk. · %s (%s)",
    none = "Du solgte eller kjøpte sist: ingen registrering", dateFormat = "%d.%m.%Y",
}
ns.L.tooltipText = {
    observedTotal = "Observert totalt: %s (øyeblikksbilder, kan være ufullstendig)", owner = "%s: %s (%s)",
    moreLocations = "Flere plasseringer i Beholdningssøk", crafters = "Observerte produsenter: %s%s",
    vendor = "Selger (lagret): %s", market = "Marked netto (estimat): %s", disenchant = "Disenchant (estimat): %s",
    transfer = "Overføring: %s", reserved = "Reservert: %s", upgrade = "Oppgraderingstips (%s sikkerhet): %s",
    cache = "Lagret · %s · %s · %s",
}

ns.L.storage.sections.eventCalendar = "Ubekreftede kalenderobservasjoner"
ns.L.storage.sections.apiCapabilities = "Ubekreftet sjekk av klient-API-er"
ns.L.storage.sections.addonCost = "Ressursbruk for Forever Atlas (ubekreftet)"
ns.L.storage.sections.observerErrors = "Feil i addonobservatører"
ns.L.storage.sections.guildBank = "Laugslager (referanse)"
ns.L.storage.sections.repairQuote = "Reparasjonspris (ubekreftede klientdata)"
ns.L.storage.sections.specSnapshot = "Spesialisering (ubekreftet)"

-- Titles of the observation categories and tooltip modules shown in Settings.
local collectionTitles = {
    watchedQuests = "Avlesninger av fulgte oppdrag", repeatableQuests = "Gjentakende oppdrag", trainerVisits = "Trenerbesøk", ownLoot = "Eget mottatt bytte", recipeVendorSightings = "Oppskrifter og varer sett hos selgere",
    identity = "Karakteridentitet (kreves for innsamling)", bags = "Vesker", bank = "Personlig bank", guildBank = "Viste faner i laugslageret (referanse)",
    mail = "Postvedlegg og auksjonsfakturaer", outgoingMail = "Sendt post", equipment = "Utstyr", itemSetProgress = "Gjenstandssett (ubekreftede verktøytipsdata)", repairQuote = "Reparasjonspris (ubekreftede klientdata)",
    money = "Gullbeholdning", currencies = "Valutaer", professions = "Yrker, oppskrifter og nedkjølingstider",
    stats = "Karakterstatistikk", talents = "Talentfaner, rangeringer og poeng",
    specSnapshot = "Aktiv spesialisering og talentpoeng (ubekreftet)", quests = "Oppdragslogg og IDer for fullførte oppdrag",
    questItemNeeds = "Oppdragsmål",
    gatheringNodes = "Egne sankesteder",
    questRewardOffers = "Tilbudte oppdragsbelønninger",
    reputation = "Omdømme", lockouts = "Instans-lockouts", rareSightings = "Observasjoner av sjeldne og elitefiender", hunterPets = "Jegerkjæledyr", disenchantYields = "Utbytte fra disenchant", instanceEntries = "Instansinnganger", instanceRecaps = "Instansrunder",
    activeBuffs = "Aktive forsterkninger og egne mottatte verdensforsterkninger",
    worldBuffs = "Verdensforsterkninger på karakteren ved inn- og utlogging", auctions = "Egne auksjonsoppføringer og bekreftede publiseringer",
    items = "Gjenstandsdetaljer for observerte gjenstands-ID-er", foreverProgression = "Forever-progresjon",
    eventCalendar = "Kalenderobservasjoner ved innlogging (ubekreftet)", apiCapabilities = "Sjekk av klient-API-er (ubekreftet)",
    pvpProgress = "PvP-rang og ære (ubekreftet)",
    lootLog = "Personlig byttelogg", playedTime = "Spilletid og nivåøyeblikksbilder", xpGains = "Erfaringsgevinst og tempo", deaths = "Dødslogg", playSessions = "Automatiske spilløktskvitteringer", hearth = "Bindested og hjemstein", flightMaps = "Flyrutekart",
    companions = "Kjæledyr", titles = "Titler", toys = "Leker", mounts = "Innsamlede ID-er fra riddyrjournalen", clientBuild = "Klientbygg og realm", addonCost = "Ressursbruk for Forever Atlas (ubekreftet)", sessions = "Manuelle farmøkter",
}
collectionTitles.realmClock = "Servertid (ubekreftet)"
for _, category in ipairs(ns.collectionOrder) do category[2] = collectionTitles[category[1]] or category[2] end
ns.L.tooltipItemNeedsExpand = "Hold Shift mens du peker for å se flere behov"
ns.L.tooltipItemNeedsMore = "Flere behov vises ikke"
ns.L.tooltipNeededFor = "Trengs til %s · %s"
ns.L.tooltipNeedGoal = "mål: %s"
ns.L.tooltipNeedProduction = "produksjonsplan: %s"
ns.L.tooltipNeedPlan = "en produksjonsplan"
ns.L.tooltipNeedKeep = "behold-regel i arbeidsområdet"
ns.L.tooltipNeedQuest = "oppdrag: %s"
ns.L.tooltipRestockTarget = "lagerpåfylling til %.0f"
ns.L.tooltipRestockBags = "lagerpåfylling til %.0f (%.0f i poser)"
local tooltipTitles = {
    tooltipPrices = ns.L.tooltipPrices.option, lastTrade = ns.L.tooltipLastTrade.option,
    itemNeeds = "Lagrede mål, produksjonsplaner, behold-regler og observerte oppdragsbehov",
    stock = "Observerte egne gjenstander etter karakter og plassering", vendor = "Lagret selgerverdi",
    market = "Lagret netto markedsestimat", de = "Lagret disenchant-estimat", crafters = "Observerte produsenter",
    transfer = "Lagret overføring og reservasjon", upgrade = "Lagret oppgraderingstips",
    raidPrepNeeds = "Lagrede behov til raid", shoppingNeeds = "Lagrede innkjøpsbehov",
    sellAdvice = "Lagret salgsråd", targets = "Lagrede påfyllingsmål og mål for bytte",
}
for _, module in ipairs(ns.tooltipOrder) do module[2] = tooltipTitles[module[1]] or module[2] end

ns.L.sellReasons["rule-ask"] = "Regel: salgspris"
ns.L.sellReasons["rule-normal"] = "Regel: normalpris"
ns.L.auctionPostRule = "%s · %.0f totalt / %d per stabel · %d t"

ns.L.options = {
    category = "Atlas", account = "Kontostandarder",
    scope = "Disse valgene deles på kontoen. Egne valg for karakteren i Atlas-vinduet går fortsatt foran.",
    launcher = "Knapp ved minikartet", launcherNote = "Viser Atlas-knappen ved minikartet, også når LibDBIcon står for knappen. Den separate Data Broker-strømmen styres av visningstillegget ditt.",
    agenda = "Vis agendapanelet ved innlogging", agendaNote = "Viser kommende datoer og påminnelser fra agendafilen du har installert. Registrerer ikke noe nytt.",
    raidNotice = "Varsel om raidforberedelser ved innlogging", raidNoticeNote = "Viser et chatvarsel om kommende raid fra filen du har installert. Registrerer ikke noe nytt.",
    playedRequest = "Be om spilt tid ved innlogging", playedRequestNote = "Ber spillet om hvor lenge du har spilt karakteren når registrering av spilt tid er på.",
    dingSplit = "Vis nivåtider", dingSplitNote = "Viser en lokal linje ved nivåøkning når spilt tid er kjent. Venter til kampen er over.",
    itemLevel = "Grunnleggende gjenstandsnivå", itemLevelNote = "Viser gjenstandsnivået spillet oppgir. Registrerer ikke noe nytt.",
    collectionNote = "Når du slår av en kategori, stopper ny registrering. Slår du av karakteridentitet, settes de andre kategoriene på pause, bortsett fra spillere du har møtt.",
    reset = "Gjenopprett standardvalg", confirmReset = "Bekreft tilbakestilling", cancelReset = "Avbryt",
    resetWarning = "Tilbakestilling slår av registrering av spillere du har møtt og sletter den lokale historikken. Andre observasjoner og karakterens egne valg beholdes.",
    records = {
        identity = "Registrerer karakterens navn, klasse, rase, nivå og fraksjon når spillet oppgir dem.",
        bags = "Registrerer antall gjenstander og hvor de ligger i posene dine.",
        bank = "Registrerer gjenstandene du ser når du åpner din egen bank.",
        guildBank = "Registrerer innholdet i laugsbankfaner du åpner, ikke som dine egne gjenstander.",
        mail = "Registrerer postvedlegg og auksjonskvitteringer du kan se.",
        outgoingMail = "Registrerer post du har sendt fra postvinduet, med mottaker og vedlegg når de er kjent.",
        equipment = "Registrerer gjenstandene du har på deg og plassene de sitter på.",
        itemSetProgress = "Registrerer settnavn, deler og bonuser i verktøytipsene.",
        repairQuote = "Registrerer reparasjonsprisen selgervinduet oppgir.",
        money = "Registrerer hvor mye penger du har på karakteren.",
        hearth = "Registrerer hvor karakteren er bundet og hvor lenge det er til hjertesteinen er klar.",
        flightMaps = "Registrerer rutepunktene som vises når du åpner flykartet.",
        currencies = "Registrerer navn og saldo for valutaene spillet oppgir.",
        professions = "Registrerer ferdighetsnivå, kjente oppskrifter og nedkjølingstid når de vises.",
        realmClock = "Registrerer klokken på spillserveren sammen med serverens tidsstempel.",
        stats = "Registrerer verdiene spillet oppgir for karakteren, som helse og egenskaper.",
        talents = "Registrerer hvilke talenter du har lært og nivåene deres.",
        specSnapshot = "Registrerer aktiv spesialisering og talentpoengene du har fordelt.",
        quests = "Registrerer oppdrag i loggen og ID-er for fullførte oppdrag når spillet oppgir dem.",
        questItemNeeds = "Registrerer aktive oppdragsmål som krever gjenstander.",
        gatheringNodes = "Registrerer hvor du sanket en ressurs og hvilken type det var.",
        questRewardOffers = "Registrerer belønningene du kan velge mellom i oppdragsvinduet.",
        activeBuffs = "Registrerer aktive effekter og når du får en verdenseffekt.",
        reputation = "Registrerer omdømme og fremgang hos fraksjoner.",
        lockouts = "Registrerer lagrede instanser og tidspunktene spillet oppgir for tilbakestilling.",
        rareSightings = "Registrerer sjeldne skapninger og eliteskapninger du velger som mål eller peker på, med tidspunkt og sone.",
        hunterPets = "Registrerer det aktive jegerdyret og dyrene som vises i stallen.",
        disenchantYields = "Registrerer materialene du får når du bryter ned en gjenstand med Disenchant.",
        instanceEntries = "Registrerer når du går inn i en instans.",
        instanceRecaps = "Registrerer tid og andre tilgjengelige observasjoner fra instansbesøkene dine.",
        worldBuffs = "Registrerer hvilke verdenseffekter som er aktive ved inn- og utlogging.",
        auctions = "Registrerer dine egne auksjoner og bekreftede manuelle utlegginger, ikke andres salg.",
        items = "Registrerer kjente navn, typer og andre detaljer om gjenstander som allerede er observert.",
        foreverProgression = "Registrerer tilgjengelige Legacy-avlesninger, utfordringer, bibliotekbøker og Well Rested-fremgang.",
        pvpProgress = "Registrerer rang, ære og PvP-fremgang som spillet oppgir.",
        lootLog = "Registrerer bytte som spillet oppgir at du mottok.",
        eventCalendar = "Registrerer hendelser som vises i spillkalenderen ved innlogging.",
        apiCapabilities = "Registrerer hvilke avlesninger klienten gjør tilgjengelige.",
        watchedQuests = "Registrerer oppdragene du følger og fremgangen som vises.",
        repeatableQuests = "Registrerer gjentakende oppdrag og det spillet kan vise om fullføring.",
        trainerVisits = "Registrerer det treneren tilbyr når du åpner trenervinduet.",
        ownLoot = "Registrerer gjenstandene og antallet du selv mottok når det er bekreftet.",
        recipeVendorSightings = "Registrerer oppskrifter og varer som er til salgs når du besøker en selger.",
        playedTime = "Registrerer samlet spilletid, tid på nivået og hvilestatus når spillet oppgir det.",
        xpGains = "Registrerer erfaringsgevinst og kilden når den er kjent, ikke chatteksten.",
        deaths = "Registrerer dødsvarsler for karakteren, med tid og sted når det er kjent.",
        playSessions = "Registrerer automatiske sammendrag av nylige spilløkter.",
        companions = "Registrerer hvilke følgedyr du har samlet.",
        titles = "Registrerer hvilke titler du har tjent.",
        toys = "Registrerer hvilke leker du har samlet.",
        mounts = "Registrerer hvilke ridedyr som står som samlet i ridedyrjournalen.",
        clientBuild = "Registrerer spillversjon, byggnummer og spillserver for observasjonen.",
        addonCost = "Registrerer Atlas’ minne- og prosessorbruk når spillet oppgir det. Setter ingen grense.",
        sessions = "Registrerer tid, endringer i poser, pengebevegelser og notater for økter du starter.",
    },
    lines = {
        stock = "Viser hvor gjenstanden sist ble observert hos karakterene dine.",
        vendor = "Viser den lagrede prisen en selger betaler for gjenstanden.",
        market = "Viser et lagret anslag på auksjonsinntekten etter gebyrer.",
        de = "Viser det lagrede verdianslaget for å bryte ned gjenstanden med Disenchant.",
        crafters = "Viser hvilke av karakterene dine som er observert å kunne lage gjenstanden.",
        transfer = "Viser lagrede overføringer og reserverte antall for gjenstanden.",
        upgrade = "Viser det lagrede oppgraderingstipset og hvor sikkert det er.",
        raidPrepNeeds = "Viser hvilke lagrede sjekklister for raid som trenger gjenstanden.",
        shoppingNeeds = "Viser hvor mange den lagrede innkjøpsplanen trenger.",
        sellAdvice = "Viser det lagrede rådet om å selge eller beholde gjenstanden.",
        targets = "Viser lagrede påfyllingsmål og mål for bytte.",
        itemNeeds = "Viser hvorfor du kan trenge gjenstanden til et mål, en plan, en behold-regel eller et oppdrag.",
        tooltipPrices = "Viser den lagrede markedsprisen og hvor gammel den er.",
        lastTrade = "Viser det siste registrerte auksjonssalget eller -kjøpet av gjenstanden.",
    },
}

ns.L.compactPanel = {
    title = "Forever Atlas · Kompaktpanel", shopping = "Innkjøp", scale = "Skala %d%%",
    restock = "Påfyll", plan = "Planlagte kjøp", route = "Rute",
    unavailable = "Ingen gyldig eksport. Oppdater de lagrede dataene og last inn grensesnittet på nytt manuelt.",
    expired = "Eksporten er utløpt · lagret %s. Oppdater den og last inn grensesnittet på nytt manuelt.",
    empty = "Ingen rader i denne eksporten.", current = "Nåværende karakter",
    due = "%s · %s", dueDetail = "Forfaller %s · Grunnlag: %s",
    encounterPrep = "Forberedelsesnotat · %s",
    restockDetail = "Mål: %.0f · I veskene nå: %s", planDetail = "Planlagt kjøpt: %.0f · I veskene nå: %s",
    craft = "%s · %.0f tilvirkninger", craftDetail = "Planlagt produsert: %.0f · I veskene nå: %s", unknownOutput = "Ukjent produkt",
    routeNote = "Kun lagrede rutestopp. Eksporten inneholder ingen innkjøpslinjer.",
    stopDetail = "Kart %d · %.1f%%, %.1f%%",
}
