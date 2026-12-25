import { defineTranslations } from '@cratis/arc/localization';
import { fillTemplate } from '../../Localization/fillTemplate.ts';
import type { LootDecisionRow } from './Listing/Listing';
import { lootClauses } from './lootClauses.ts';
import { lootRulesText } from './lootRulesText.ts';

export const lootNightSummaryText = defineTranslations('en', {
    title: 'Loot awards, {date}', titleWithRaid: 'Loot awards, {raid}, {date}',
    award: '- {item}: {winner} ({rule})', awardWithoutWinner: '- {item} ({rule})',
    item: 'Item #{item}', noRule: 'no loot rule recorded',
}, {
    nb: {
        title: 'Tildelt bytte, {date}', titleWithRaid: 'Tildelt bytte, {raid}, {date}',
        award: '- {item}: {winner} ({rule})', awardWithoutWinner: '- {item} ({rule})',
        item: 'Gjenstand #{item}', noRule: 'ingen bytteregel registrert',
    },
});

/** An imported award has a UTC date but no time; an award recorded here has the player's own local time. */
export const awardDay = ({ decision: { award, source } }: LootDecisionRow, locale?: string) =>
    new Intl.DateTimeFormat(locale, { dateStyle: 'long', timeZone: source == null ? undefined : 'UTC' }).format(new Date(award.date));

/** The days of awards given oldest first: one day, or the first and the last. */
export const awardDays = (oldestFirst: LootDecisionRow[], locale?: string) =>
    [...new Set([oldestFirst[0], oldestFirst[oldestFirst.length - 1]].map(row => awardDay(row, locale)))].join(' – ');

export interface LootNight {
    /** The awards of one raid, newest first as the page lists them. Voided awards are not in the page. */
    awards: LootDecisionRow[];
    language: 'en' | 'nb';
    itemNames: ReadonlyMap<number, string>;
    /** Labels are private, so they are only in the text when the caller passes them. */
    winner?: (row: LootDecisionRow) => string;
    raidLabel?: string;
}

/** The message to copy after a raid. It never holds the private reason or the candidates. */
export const lootNightSummary = ({ awards, language, itemNames, winner, raidLabel }: LootNight): string => {
    if (awards.length === 0) return '';
    const text = lootNightSummaryText.forLocale(language);
    const rules = lootClauses(lootRulesText.forLocale(language));
    const oldestFirst = [...awards].reverse();
    const date = awardDays(oldestFirst, language);
    return [
        raidLabel ? fillTemplate(text.titleWithRaid, { raid: raidLabel, date }) : fillTemplate(text.title, { date }),
        ...oldestFirst.map(row => {
            const { itemId, clause } = row.decision.award;
            return fillTemplate(winner ? text.award : text.awardWithoutWinner, {
                item: itemNames.get(itemId) ?? fillTemplate(text.item, { item: itemId }),
                winner: winner?.(row) ?? '',
                rule: rules.find(rule => rule.value === clause)?.label ?? text.noRule,
            });
        }),
    ].join('\n');
};
