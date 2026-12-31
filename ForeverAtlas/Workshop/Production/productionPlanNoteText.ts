// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../Localization/fillTemplate.ts';
import type { ServerNote } from '../../Localization/translateNote.ts';

// Stored and fingerprinted text is a contract. Only recognise complete sentences emitted by the planner.
const fixed: Readonly<Record<string, string>> = {
    'Selected crafter.': 'Du valgte denne karakteren.',
    'The only character known to have the recipe.': 'Den eneste kjente karakteren med oppskriften.',
    'The recipe is not in the catalog.': 'Oppskriften finnes ikke i katalogen.',
    'The observed recipe is missing its output or reagent details.': 'Den observerte oppskriften mangler opplysninger om resultatet eller materialene.',
    'No eligible crafter in this workspace has been observed knowing the recipe.': 'Ingen av karakterene som kan lage dette i arbeidsområdet, er observert med oppskriften.',
    'The recipe tree exceeds the production planning limit.': 'Oppskriften har for mange deloppskrifter til at produksjonsplanen kan beregnes.',
    'Observed recipe from the addon. If the output varies, the plan uses the observed minimum. An unreported cooldown is unverified; duration and sharing are not inferred.':
        'Oppskrift observert av tillegget. Hvis resultatet varierer, bruker planen det minste observerte antallet. Hvis nedkjølingen ikke er rapportert, vet vi ikke hvor lenge den varer eller om den deles.',
    'Synthetic fixture catalog: vendor prices, skill thresholds, cooldowns and disenchant rates are invented demo values, not verified game data.':
        'Syntetisk testkatalog: forhandlerpriser, ferdighetskrav, nedkjølinger og disenchant-rater er oppdiktede demoverdier, ikke bekreftede spilldata.',
    'Estimate. Owned stock is used first, after keeping back reserves; then the cheapest known route: vendor, auction ask or crafting the intermediate.':
        'Anslag. Planen bruker først det du har på lager, bortsett fra det du har satt av. Deretter velger den det billigste kjente alternativet: kjøpe fra en forhandler, betale salgsprisen på auksjonshuset eller lage delproduktet selv.',
    'New spend is cash still to pay. Economic cost also values owned stock at what it could be bought or sold for; owned materials are not free.':
        'Nye utgifter er det du fortsatt må betale. Den økonomiske kostnaden regner også med hva du kunne kjøpt eller solgt lagerbeholdningen for. Materialer du allerede har, er ikke gratis.',
    'Auction lines use the lowest ask and the listed quantity. Beyond the listed quantity the price is unknown.':
        'For kjøp på auksjonshuset bruker planen laveste salgspris og antallet som er lagt ut. Utover dette antallet er prisen ukjent.',
    'No market source is registered, so anything without a vendor price has an unknown cost.':
        'Ingen markedskilde er registrert, så kostnaden er ukjent for alt som mangler forhandlerpris.',
    'Mail attachments count as available to the character that holds them when the mail snapshot is fresh and not cash on delivery (in mailbox (snapshot)). Collect them first; they are not offered to other characters.':
        'Postvedlegg regnes som tilgjengelige for mottakeren når postkassedataene er oppdaterte og posten ikke er sendt i oppkrav (i postkassen, øyeblikksbilde). Hent dem først. De regnes ikke som tilgjengelige for andre karakterer.',
    'Unsold own auction listings may be recoverable but are never used by this plan; they may sell.':
        'Du kan kanskje hente tilbake egne usolgte auksjonsvarer. Planen bruker dem ikke, siden de fortsatt kan bli solgt.',
    'Transfers are suggestions to mail or trade by hand. Mail time, postage and faction rules are not verified for this game build.':
        'Overføringene er forslag om å sende post eller bytte manuelt. Posttid, porto og fraksjonsregler er ikke bekreftet for denne spillversjonen.',
    'Some holdings are stale; check them in game before relying on a transfer.':
        'Noen lageropplysninger er utdaterte. Sjekk dem i spillet før du regner med en overføring.',
    'No vendor or auction price is known. The cost of this line is unknown.': 'Ingen forhandler- eller auksjonspris er kjent. Kostnaden for denne raden er ukjent.',
    'Lowest ask; an ask is not a guaranteed price.': 'Laveste salgspris på auksjonshuset. Prisen er ikke garantert.',
    'Vendor price from the fixture catalog.': 'Forhandlerpris fra testkatalogen.',
    'The faction of one character is unknown; check that a transfer is possible.': 'Fraksjonen til én av karakterene er ukjent. Sjekk om det er mulig å overføre.',
    'The characters are in different factions; a direct transfer may not be possible.': 'Karakterene tilhører ulike fraksjoner. Det er ikke sikkert du kan overføre direkte.',
    'The quantity is stale; verify it in game.': 'Antallet er utdatert. Sjekk det i spillet.',
    'The faction of one character is unknown; check that a transfer is possible. The quantity is stale; verify it in game.':
        'Fraksjonen til én av karakterene er ukjent. Sjekk om det er mulig å overføre. Antallet er utdatert. Sjekk det i spillet.',
    'The characters are in different factions; a direct transfer may not be possible. The quantity is stale; verify it in game.':
        'Karakterene tilhører ulike fraksjoner. Det er ikke sikkert du kan overføre direkte. Antallet er utdatert. Sjekk det i spillet.',
};

const templates: readonly (readonly [RegExp, string])[] = [
    [/^Chosen from (\d+) characters with the recipe: cooldown readiness first, then reagents already held\.$/,
        'Valgt blant {0} karakterer med oppskriften: først etter om nedkjølingen er klar, deretter etter materialer de allerede har.'],
    [/^The quantity must be between 1 and (\d+)\.$/, 'Antallet må være mellom 1 og {0}.'],
    [/^((?:(?! uses ).)+) uses a per-recipe cooldown: only one can be made per cooldown, so the plan covers one\.$/,
        '{0} har en egen nedkjøling. Du kan bare lage én per nedkjøling, så planen gjelder én.'],
    [/^((?:(?! uses ).)+) uses the ([^:]+) cooldown: only one can be made per cooldown, so the plan covers one\.$/,
        '{0} bruker nedkjølingen for {1}. Du kan bare lage én per nedkjøling, så planen gjelder én.'],
    [/^The selected crafter is not known to have the recipe at skill (\d+) in this workspace\.$/,
        'Vi vet ikke om den valgte håndverkeren i arbeidsområdet har oppskriften ved ferdighetsnivå {0}.'],
    [/^No character is known to have ([\w-]+)\.$/, 'Vi kjenner ikke til noen karakter med yrket {0}.'],
    [/^No character is known to have the recipe at skill (\d+)\. Known ([\w-]+): (.+)\.$/,
        'Vi kjenner ikke til noen karakter som har oppskriften ved ferdighetsnivå {0}. Kjente karakterer med {1}: {2}.'],
    [/^The ((?:(?! cooldown of ).)+) cooldown of ((?:(?! cooldown of )[\p{L}\p{N}'’ -])+) is not ready until (\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}Z)\.$/u,
        'Nedkjølingen for {0} hos {1} er ikke klar før {2}.'],
    [/^The ((?:(?! cooldown of ).)+) cooldown of ((?:(?! cooldown of )[\p{L}\p{N}'’ -])+) was never recorded, so readiness is unknown\. Record it under Professions\.$/u,
        'Nedkjølingen for {0} hos {1} er ikke registrert, så vi vet ikke om den er klar. Registrer den under Yrker.'],
    [/^(.+) is needed as an intermediate, but no character is known to have that recipe\.$/,
        '{0} trengs som delprodukt, men vi kjenner ikke til noen karakter som har oppskriften.'],
    [/^(\d+) (.+) stay in reserve and are not used; the plan buys or crafts the rest instead\.$/,
        '{0} × {1} holdes i reserve. Planen kjøper eller lager resten i stedet.'],
    [/^Crafted by ([^;]+); send the result to ([^;]+)\.$/, 'Lages av {0}. Send resultatet til {1}.'],
    [/^Only (\d+) are listed at this price; the price of the remaining (\d+) is unknown\.$/,
        'Bare {0} er lagt ut til denne prisen. Prisen for de resterende {1} er ukjent.'],
];

const quoteNote = (text: string): ServerNote | undefined => {
    const match = /^Selected quote considered for ([^·]+) \(#(\d+)\): ([^·]+) · ([^·]+) · (\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{7}[+-]\d{2}:\d{2}) · (.*)\.$/.exec(text);
    if (!match || match[0] !== text) return;
    const [, item, id, basis, sourceLabel, time, evidence] = match;
    const synthetic = ' (synthetic fixture)';
    const isFixture = sourceLabel.endsWith(synthetic);
    const source = isFixture ? sourceLabel.slice(0, -synthetic.length) : sourceLabel;
    const values = [item, id, source, isFixture ? 'fixture' : '', time, evidence];
    const key = basis === 'minimum ask' ? 'advice.workshop-quote-ask' : basis.startsWith('minimum ask and ')
        ? 'advice.workshop-quote-ask-reference' : 'advice.workshop-quote-reference';
    if (key !== 'advice.workshop-quote-ask') values.push(basis.replace(/^minimum ask and /, ''));
    return { key, text, values };
};

const staleProfession = ' The profession data is stale.';

const templateMatches = (sentence: string) => templates.flatMap(([pattern, template]) => {
    const match = pattern.exec(sentence);
    if (!match || match[0] !== sentence) return [];
    const values = Object.fromEntries(match.slice(1).map((value, position) => [String(position), value]));
    return [fillTemplate(template, values)];
});

export const productionPlanNoteText = (sentence: string, locale?: string, quote?: (note: ServerNote) => string): string => {
    if (locale?.split('-')[0] !== 'nb') return sentence;
    if (sentence.endsWith(staleProfession)) {
        const reason = sentence.slice(0, -staleProfession.length);
        const translated = productionPlanNoteText(reason, locale, quote);
        return translated === reason ? sentence : `${translated} Yrkesdataene er utdaterte.`;
    }
    if (Object.prototype.hasOwnProperty.call(fixed, sentence)) return fixed[sentence];
    const matches = templateMatches(sentence);
    if (matches.length > 0) return matches.length === 1 ? matches[0] : sentence;
    const price = quoteNote(sentence);
    return price && quote ? quote(price) : sentence;
};
