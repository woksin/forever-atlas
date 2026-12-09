import { defineTranslations } from '@cratis/arc/localization';

export const tradeChatText = defineTranslations('en', {
    title: 'Trade chat', intro: 'Choose your last-seen bag or bank stacks as the basis for WTS or WTB. The copied lines use item IDs, not imported names. Atlas never posts to chat.',
    selectWorkspace: 'Select an imported workspace to write a trade line.', noStacks: 'No named bag or bank stacks have been observed yet.',
    direction: 'Trade direction', sell: 'WTS · Sell', buy: 'WTB · Buy', stack: 'Find and add a stack', remove: 'Remove stack',
    bags: 'Bags', bank: 'Bank', seen: 'Stack last seen {age}', undated: 'Stack age unknown', changed: 'A selected stack has changed or is no longer available. Remove it and choose again.',
    bound: 'This stack was observed as bound; choose another stack for WTS.',
    limit: 'Maximum chat line length (UTF-8 bytes)', limitHint: 'Default 255; the Forever chat limit is unverified. This browser setting accepts 16–1024 bytes.',
    price: 'Your price per item', priceHint: 'Enter e.g. 12g 34s 56c, or copper alone.', ownAsk: 'Own auction ask per item: {range} (oldest observation {age})',
    noAsk: 'No recent ask from your own auctions in this market. Enter a price.', override: 'Leave blank to use this own-auction ask.',
    needPrice: 'Enter a positive price for every stack without an own ask, or leave a valid own ask unchanged.',
    tooLong: 'This entry alone exceeds the limit: {item}. Raise the setting or remove the stack.',
    lines: 'Copy one line at a time',
}, {
    nb: {
        title: 'Handelschat', intro: 'Velg sist observerte stabler fra sekker eller bank som grunnlag for WTS eller WTB. Kopierte linjer bruker gjenstands-ID-er, ikke importerte navn. Atlas sender aldri til chatten.',
        selectWorkspace: 'Velg et importert arbeidsområde for å skrive en handelslinje.', noStacks: 'Ingen navngitte stabler i sekker eller bank er observert ennå.',
        direction: 'Handelsretning', sell: 'WTS · Selg', buy: 'WTB · Kjøp', stack: 'Finn og legg til en stabel', remove: 'Fjern stabel',
        bags: 'Sekker', bank: 'Bank', seen: 'Stabelen sist sett {age}', undated: 'Alderen på stabelen er ukjent', changed: 'En valgt stabel har endret seg eller er ikke lenger tilgjengelig. Fjern den og velg på nytt.',
        bound: 'Denne stabelen ble observert som bundet. Velg en annen stabel for WTS.',
        limit: 'Maksimal lengde per chatlinje (UTF-8-byte)', limitHint: 'Standard er 255. Grensen i Forever er ikke bekreftet. Nettleserinnstillingen godtar 16–1024 byte.',
        price: 'Din pris per gjenstand', priceHint: 'Skriv f.eks. 12g 34s 56c, eller bare kobber.', ownAsk: 'Egen auksjonspris per gjenstand: {range} (eldste observasjon {age})',
        noAsk: 'Ingen nylig pris fra egne auksjoner i dette markedet. Skriv inn en pris.', override: 'La stå tomt for å bruke denne auksjonsprisen.',
        needPrice: 'Skriv inn en positiv pris for hver stabel uten egen auksjonspris, eller behold en gyldig auksjonspris.',
        tooLong: 'Denne oppføringen overskrider grensen alene: {item}. Øk grensen eller fjern stabelen.',
        lines: 'Kopier én linje om gangen',
    },
});
