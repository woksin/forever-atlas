import { defineTranslations } from '@cratis/arc/localization';

export const gatheringNodeText = defineTranslations('en', {
    title: 'Own gathering log', empty: 'No confirmed gathering receipts observed yet.',
    caveat: 'Density and yield describe only your retained receipts, not the location or availability of live nodes.',
    herb: 'Herbalism', ore: 'Mining', skinning: 'Skinning', unknownNode: 'Node name unknown',
    noSpot: 'Position unknown', noSession: 'No unique overlapping farm session',
    density: '{receipts} receipts · {spots} observed spots',
    spot: 'Map {map}, {x}% / {y}%: {receipts} receipts',
    item: 'Item #{id} × {count}', session: 'Farm session started {at}',
}, {
    nb: {
        title: 'Egen sankelogg', empty: 'Ingen bekreftede sankefunn er observert ennå.',
        caveat: 'Tetthet og utbytte beskriver bare dine lagrede funn, ikke hvor det finnes ressurser nå.',
        herb: 'Urtesanking', ore: 'Gruvedrift', skinning: 'Flåing', unknownNode: 'Ukjent navn på sankested',
        noSpot: 'Ukjent posisjon', noSession: 'Ingen entydig overlappende gårdsøkt',
        density: '{receipts} funn · {spots} observerte steder',
        spot: 'Kart {map}, {x} % / {y} %: {receipts} funn',
        item: 'Gjenstand #{id} × {count}', session: 'Gårdsøkt startet {at}',
    },
});
