// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatSignedCopper } from '../../Farming/money';
import { formatPlayed } from '../../Progression/Leveling/formatPlayed';
import type { LevelingText } from '../../Progression/Leveling/levelingText';
import type { featsText } from '../../Recap/Feats/featsText';
import type { ShareCardFields } from './cardFields';
import type { CardText } from './cardText';

export const cardWidth = 1200;
export const cardHeight = 630;

interface CardRow {
    label: string;
    lines: string[];
}

interface CardPresentation {
    brand: string;
    title: string;
    subtitle?: string;
    demo?: string;
    rows: CardRow[];
}

interface CardFormatting {
    text: CardText;
    locale: string;
    played: LevelingText['played'];
    feats: ReturnType<typeof featsText.forLocale>;
}

const rowFormatter = ({ text, locale, played, feats }: CardFormatting) => {
    const number = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 });
    const row = (label: string, value?: string | number | string[]): CardRow | undefined => {
        if (value === undefined) return undefined;
        const formatted = typeof value === 'number' ? number.format(value) : value;
        return { label, lines: typeof formatted === 'string' ? [formatted] : formatted };
    };
    const gold = (label: string, copper?: number) => row(label, copper === undefined ? undefined : formatSignedCopper(copper, false, locale));
    const duration = (seconds?: number) => row(text.played, seconds === undefined ? undefined : formatPlayed(seconds, played));
    return { text, feats, row, gold, duration, number };
};

type RowFormatter = ReturnType<typeof rowFormatter>;

const characterRows = (fields: Extract<ShareCardFields, { kind: 'character' }>, { text, feats, row, gold, duration, number }: RowFormatter) => {
    const skills = fields.professions?.map(skill => `${skill.profession} ${number.format(skill.skill)}${skill.maxSkill ? `/${number.format(skill.maxSkill)}` : ''}`);
    const skillLines = skills && [skills.slice(0, 3).join('  ·  '), skills.slice(3).join('  ·  ')].filter(Boolean);
    const medals = fields.topFeats?.entries.map(entry => `${feats.feats[entry.feat]}  ·  ${feats.medals[entry.medal]}`);
    return [row(text.character, fields.character), row(text.characterClass, fields.characterClass), row(text.level, fields.level),
        row(text.professions, skillLines), duration(fields.playedSeconds),
        row(fields.topFeats?.scope === 'character' ? text.characterFeats : text.workspaceFeats, medals), gold(text.goldBalance, fields.copper)];
};

const weekRows = (fields: Extract<ShareCardFields, { kind: 'week' }>, { text, row, gold }: RowFormatter) => [
    row(text.weekStart, fields.start), row(text.weekEnd, fields.end), row(text.activities, fields.recordedActivities),
    row(text.planned, fields.plannedBlocks), row(text.matched, fields.matchedBlocks), row(text.characters, fields.characters?.join('  ·  ')),
    gold(text.goldNet, fields.copper),
];

const bestRows = (fields: Extract<ShareCardFields, { kind: 'best' }>, { text, row, gold, duration }: RowFormatter) => {
    const goldLabel = fields.record === 'farm' ? text.goldRate : fields.record === 'sale' ? text.saleGold : text.goldNet;
    return [row(text.date, fields.date), row(text.character, fields.character), row(text.level, fields.level),
        duration(fields.playedSeconds), gold(goldLabel, fields.copper)];
};

const featRows = (fields: Extract<ShareCardFields, { kind: 'feat' }>, { text, feats, row }: RowFormatter) => [
    row(text.feat, fields.feat && feats.feats[fields.feat]), row(text.medal, fields.medal && feats.medals[fields.medal]),
    row(text.date, fields.earnedDate), row(text.character, fields.character), row(text.goldThreshold, fields.goldThreshold),
];

const wrappedRows = (fields: Extract<ShareCardFields, { kind: 'wrapped' }>, { text, row }: RowFormatter) => {
    const counts = text.wrappedCounts;
    return [row(text.character, fields.character), row(counts.levels, fields.levels), row(counts.highestLevel, fields.highestLevel),
        row(counts.zones, fields.zones), row(counts.bosses, fields.bosses), row(counts.deaths, fields.deaths), row(counts.farms, fields.farms),
        row(counts.ledgerEntries, fields.ledgerEntries), row(counts.goals, fields.goals), row(counts.feats, fields.feats)];
};

const rowsFor = (fields: ShareCardFields, format: RowFormatter) => {
    switch (fields.kind) {
        case 'character': return characterRows(fields, format);
        case 'week': return weekRows(fields, format);
        case 'best': return bestRows(fields, format);
        case 'feat': return featRows(fields, format);
        case 'wrapped': return wrappedRows(fields, format);
    }
};

export const presentCard = (fields: ShareCardFields, format: CardFormatting): CardPresentation => ({
    brand: format.text.brand,
    title: format.text.titles[fields.kind],
    subtitle: fields.kind === 'best' ? format.text.records[fields.record]
        : fields.kind === 'wrapped' && fields.slide ? format.text.wrappedSlides[fields.slide] : undefined,
    demo: fields.demo ? format.text.demo : undefined,
    rows: rowsFor(fields, rowFormatter(format)).filter(row => row !== undefined),
});

export const includedFields = ({ brand, title, subtitle, demo, rows }: CardPresentation) =>
    [brand, title, subtitle, demo, ...rows.map(row => `${row.label}: ${row.lines.join('  ·  ')}`)].filter(Boolean).join('\n');

// SVG images may not use the page's fonts. Use a local generic fallback and fit long labels without clipping values.
const fit = (text: string, size: number, width: number) => text.length * size * 0.64 > width ? width : undefined;

const CardRows = ({ rows }: { rows: CardRow[] }) => {
    let top = 188;
    return rows.map(({ label, lines }) => {
        const y = top;
        top += 44 + (lines.length - 1) * 27;
        return <g key={label}>
            <path d={`M48 ${y - 22}H1152`} stroke='#344557' />
            <text x='52' y={y} fill='#b0c3d4' fontSize='20' textLength={fit(label, 20, 328)} lengthAdjust='spacingAndGlyphs'>{label}</text>
            {lines.map((line, index) => <text key={index} x='410' y={y + index * 27} fontSize='23'
                textLength={fit(line, 23, 730)} lengthAdjust='spacingAndGlyphs'>{line}</text>)}
        </g>;
    });
};

export const CardTemplate = ({ card }: { card: CardPresentation }) => (
    <svg xmlns='http://www.w3.org/2000/svg' width={cardWidth} height={cardHeight} viewBox={`0 0 ${cardWidth} ${cardHeight}`}>
        <rect width={cardWidth} height={cardHeight} fill='#0f1824' />
        <rect x='18' y='18' width='1164' height='594' rx='22' fill='#172536' stroke='#55718a' />
        <path d='M48 49H147' stroke='#76e1c6' strokeWidth='4' />
        <g fill='#f1f7ff' fontFamily='sans-serif'>
            <text x='52' y='79' fill='#76e1c6' fontSize='23' fontWeight='bold'>{card.brand}</text>
            <text x='52' y='132' fontSize='47' fontWeight='bold'>{card.title}</text>
            {card.subtitle && <text x='54' y='161' fill='#b0c3d4' fontSize='23'>{card.subtitle}</text>}
            {card.demo && <text x='1148' y='79' textAnchor='end' fill='#ffe2a1' fontSize='22'>{card.demo}</text>}
            <CardRows rows={card.rows} />
        </g>
    </svg>
);
