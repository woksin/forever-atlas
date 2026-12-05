import { defineTranslations } from '@cratis/arc/localization';

export const vendorSightingsText = defineTranslations('en', {
    title: 'Recipe vendor sightings',
    note: 'Looking for a missing recipe? These listings are historical. Check in game whether the item teaches a recipe you need and whether it is still for sale.',
    item: 'Recipe item #{id}',
    listing: 'Seen for sale at {vendor}, {zone}, {price}; last seen {age}',
    extraCost: '{price} in coin, plus other costs',
    stock: 'Stock then: {count}',
    more: 'Show more sightings',
}, {
    nb: {
        title: 'Oppskrifter sett hos selgere',
        note: 'Leter du etter en oppskrift du mangler? Disse observasjonene er historiske. Sjekk i spillet om gjenstanden lærer deg en oppskrift du trenger, og om den fortsatt er til salgs.',
        item: 'Oppskriftsgjenstand nr. {id}',
        listing: 'Sett til salgs hos {vendor}, {zone}, {price}; sist sett {age}',
        extraCost: '{price} i mynt, i tillegg til andre kostnader',
        stock: 'Antall på lager da: {count}',
        more: 'Vis flere observasjoner',
    },
});
