// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const merchantSightingsText = defineTranslations('en', {
    seen: 'Seen sold by a vendor at {zone} ({vendor}): {price}. {stock} Seen by {character} {when}.',
    floor: 'Observed vendor buy floor (lowest cost per item): {price} at {vendor}, {zone}. {stock} Seen by {character} {when}.',
    floorUnknown: 'Vendor buy floor unknown from sightings.',
    unit: '{amount} per item',
    bundle: '{amount} per bundle of {count}',
    unknownBundle: '{amount} (bundle size unknown)',
    limitedStock: 'Limited stock then: {count}.',
    unknownStock: 'No limited-stock count recorded.',
    pastOnly: 'Historical purchase offers, not current prices or stock.',
}, {
    nb: {
        seen: 'Sett til salgs hos en forhandler i {zone} ({vendor}): {price}. {stock} Sett av {character} {when}.',
        floor: 'Laveste observerte kjøpspris hos forhandler (per gjenstand): {price} hos {vendor}, {zone}. {stock} Sett av {character} {when}.',
        floorUnknown: 'Laveste kjøpspris hos forhandler er ukjent ut fra observasjonene.',
        unit: '{amount} per gjenstand',
        bundle: '{amount} per pakke med {count}',
        unknownBundle: '{amount} (ukjent pakkestørrelse)',
        limitedStock: 'Begrenset lager da: {count}.',
        unknownStock: 'Antall på begrenset lager ble ikke registrert.',
        pastOnly: 'Historiske kjøpstilbud, ikke dagens priser eller lagerbeholdning.',
    },
});
