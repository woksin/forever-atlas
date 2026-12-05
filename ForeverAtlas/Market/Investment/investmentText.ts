// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

/** The investment what-if panel and its manual scenario calculator. */
export const investmentText = defineTranslations('en', {
    panel: {
        title: 'Investment what-if',
        note: 'Manual scenario, not a prediction. Inputs and results are not saved.',
        provenance: 'Market {market} · source {provider} ({factType}) · observed',
        entry: 'Entry reference: {price} per unit. Lowest listed ask, not a completed sale.',
        stale: 'This ask is stale. Use it only as a historical reference, not a current quote.',
        noAsk: 'No usable asking price from the latest retained observation in this market. No scenario can be calculated.',
        unavailableMarket: 'The market in this link is unavailable for investment scenarios.',
    },
    calculator: {
        inputsNote: 'Enter a budget and all three exit prices in copper or as gold, silver and copper (e.g. 1g 20s). A 0c exit models no recovery. This assumes every unit can be bought at the ask and exited at your price; it does not model market depth or sale likelihood.',
        costsNote: 'Fixed expenses are reserved from the budget before buying. The selling fee is a share of gross proceeds, rounded up to whole copper for each case. Enter 0 to omit a cost; no auction fees or deposits are assumed for you.',
        inputs: 'Scenario inputs',
        fields: {
            budget: 'Budget',
            downside: 'Downside exit per unit',
            base: 'Base exit per unit',
            upside: 'Upside exit per unit',
            expenses: 'Fixed expenses (total)',
            saleFee: 'Selling fee (%)',
        },
        budgetInvalid: 'Enter a positive budget, such as 1g 20s.',
        saleFeeInvalid: 'Use 0–100, with at most two decimals.',
        priceInvalid: 'Enter 0 or a price such as 1g 20s.',
        problems: {
            order: 'Enter exit prices in order: downside ≤ base ≤ upside.',
            budget: 'Budget must cover the fixed expenses and at least one unit at the entry ask.',
            tooLarge: 'The exit proceeds are too large. Use a smaller budget or exit price.',
        },
        summary: 'Quantity: {quantity} · Purchase cost: {purchase} · Fixed expenses: {expenses} · Unspent budget: {unspent}',
        tableLabel: 'Manual investment outcomes',
        headings: {
            case: 'Case',
            exit: 'Exit per unit',
            gross: 'Gross proceeds',
            fee: 'Selling fee',
            net: 'Net gain / loss',
        },
        cases: {
            downside: 'Downside',
            base: 'Base',
            upside: 'Upside',
        },
    },
}, {
    nb: {
        panel: {
            title: 'Investering: hva om',
            note: 'Manuelt scenario, ikke en prognose. Inndata og resultater lagres ikke.',
            provenance: 'Marked {market} · kilde {provider} ({factType}) · observert',
            entry: 'Referanse for innkjøp: {price} per enhet. Laveste oppførte salgspris, ikke et gjennomført salg.',
            stale: 'Denne salgsprisen er utdatert. Bruk den bare som historisk referanse, ikke som gjeldende pris.',
            noAsk: 'Ingen brukbar salgspris fra den siste lagrede observasjonen i dette markedet. Ingen scenarioer kan beregnes.',
            unavailableMarket: 'Markedet i denne lenken er ikke tilgjengelig for investeringsscenarioer.',
        },
        calculator: {
            inputsNote: 'Oppgi et budsjett og alle tre salgspriser i kobber eller som gull, sølv og kobber (f.eks. 1g 20s). En pris på 0c modellerer ingen gjenvinning. Dette forutsetter at alle enheter kan kjøpes til salgsprisen og selges til din pris; det modellerer ikke markedsdybde eller sannsynlighet for salg.',
            costsNote: 'Faste utgifter settes av fra budsjettet før kjøp. Salgsgebyret er en andel av bruttoinntekten, rundet opp til hele kobber for hvert tilfelle. Skriv 0 for å utelate en kostnad; ingen auksjonsgebyrer eller depositum antas for deg.',
            inputs: 'Inndata for scenariet',
            fields: {
                budget: 'Budsjett',
                downside: 'Salgspris i negativt tilfelle per enhet',
                base: 'Salgspris i basistilfelle per enhet',
                upside: 'Salgspris i positivt tilfelle per enhet',
                expenses: 'Faste utgifter (totalt)',
                saleFee: 'Salgsgebyr (%)',
            },
            budgetInvalid: 'Oppgi et positivt budsjett, for eksempel 1g 20s.',
            saleFeeInvalid: 'Bruk 0–100, med høyst to desimaler.',
            priceInvalid: 'Oppgi 0 eller en pris som 1g 20s.',
            problems: {
                order: 'Oppgi salgsprisene i rekkefølge: negativt ≤ basis ≤ positivt.',
                budget: 'Budsjettet må dekke de faste utgiftene og minst én enhet til innkjøpsprisen.',
                tooLarge: 'Salgsinntektene er for store. Bruk et mindre budsjett eller en lavere salgspris.',
            },
            summary: 'Antall: {quantity} · Kjøpskostnad: {purchase} · Faste utgifter: {expenses} · Ubrukt budsjett: {unspent}',
            tableLabel: 'Utfall av manuell investering',
            headings: {
                case: 'Tilfelle',
                exit: 'Salgspris per enhet',
                gross: 'Bruttoinntekt',
                fee: 'Salgsgebyr',
                net: 'Netto gevinst / tap',
            },
            cases: {
                downside: 'Negativt',
                base: 'Basis',
                upside: 'Positivt',
            },
        },
    },
});
