// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatRelative } from '../../../Design/format';
import { snapshotText } from './snapshotText';

type Text = ReturnType<typeof snapshotText.forLocale>;
export type SnapshotSectionKey = Exclude<keyof Text['sections'], 'finances'>;

interface SnapshotEvidence {
    oldest?: string | null;
    newest?: string | null;
    someUndated: boolean;
    fixture: boolean;
}

interface SnapshotFact {
    key: keyof Text['facts'];
    evidence: SnapshotEvidence;
    text?: string | null;
    itemId?: number | null;
    value?: number | string | null;
    upper?: number | string | null;
    unit?: 'copper' | 'minutes' | 'skill' | null;
    when?: string | null;
    status?: keyof Text['status'] | null;
}

interface SnapshotGroup {
    title?: string | null;
    facts: SnapshotFact[];
}

interface SnapshotSection {
    key: keyof Text['sections'];
    incomplete: boolean;
    groups: SnapshotGroup[];
}

export interface SnapshotDocument {
    exportedAt: string;
    isDemo: boolean;
    sections: SnapshotSection[];
}

const entities = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' } as const;
const escapeHtml = (value: string): string => value.replace(/[&<>"']/g, match => entities[match as keyof typeof entities]);
const has = (object: object, key: PropertyKey): boolean => Object.prototype.hasOwnProperty.call(object, key);
const fill = (template: string, values: Record<string, string>): string =>
    template.replace(/\{(\w+)\}/g, (match, key: string) => values[key] ?? match);

const viewFor = (exportedAt: string, locale: string, includeGoldAndLedger: boolean) => ({
    includeGoldAndLedger,
    text: snapshotText.forLocale(locale),
    now: new Date(exportedAt),
    locale,
    number: new Intl.NumberFormat(locale),
    instant: new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'long', timeZone: 'UTC' }),
});

type View = ReturnType<typeof viewFor>;

const formatEvidence = (evidence: SnapshotEvidence, view: View): string => {
    const { text, now, locale } = view;
    const { oldest, newest } = evidence;
    const age = (at: string) => `${formatRelative(at, now, locale)} (${view.instant.format(new Date(at))})`;
    const range = oldest && newest && oldest !== newest
        ? fill(text.ageRange, { oldest: age(oldest), newest: age(newest) })
        : oldest ? fill(text.age, { age: age(oldest) }) : text.unknownAge;
    return [range, evidence.someUndated && text.someUndated, evidence.fixture && text.fixture].filter(Boolean).join(' · ');
};

const formatAmount = (raw: number | string, money: boolean, { text, number }: View): string => {
    const value = BigInt(raw);
    if (!money) return number.format(value);

    const amount = value < 0n ? -value : value;
    const coins = fill(text.copper, {
        gold: number.format(amount / 10000n),
        silver: number.format(amount % 10000n / 100n),
        copper: number.format(amount % 100n),
    });
    return value < 0n ? `−${coins}` : coins;
};

const formatValue = ({ value, upper, unit }: SnapshotFact, view: View): string | undefined => {
    const { text } = view;
    const format = (raw: number | string) => formatAmount(raw, unit === 'copper', view);
    if (value == null) return upper == null ? undefined : fill(text.skill, { low: text.status.Unknown, high: format(upper) });

    const low = format(value);
    const result = upper != null && (upper !== value || unit === 'skill')
        ? fill(unit === 'skill' ? text.skill : text.range, { low, high: format(upper) }) : low;
    return unit === 'minutes' ? fill(text.minutes, { value: result }) : result;
};

const renderFact = (fact: SnapshotFact, view: View): string => {
    const { text, instant } = view;
    const status = fact.status && has(text.status, fact.status) ? text.status[fact.status] : undefined;
    const label = has(text.facts, fact.key) ? text.facts[fact.key] : text.status.Unknown;
    const item = fact.itemId != null ? fill(text.itemId, { id: String(fact.itemId) }) : undefined;
    const details = [fact.text, item, formatValue(fact, view), status, fact.when && fill(text.when, { time: instant.format(new Date(fact.when)) })]
        .filter(Boolean).join(' · ');
    return `<li><strong>${escapeHtml(label)}</strong>${details ? `: ${escapeHtml(details)}` : ''}<small>${escapeHtml(formatEvidence(fact.evidence, view))}</small></li>`;
};

const renderGroup = ({ title, facts }: SnapshotGroup, view: View): string => {
    const rows = facts.filter(fact => view.includeGoldAndLedger || fact.unit !== 'copper');
    if (!rows.length) return '';
    return `${title ? `<h3>${escapeHtml(title)}</h3>` : ''}<ul>${rows.map(fact => renderFact(fact, view)).join('')}</ul>`;
};

const renderSection = (section: SnapshotSection, view: View): string => `<section>
<h2>${escapeHtml(view.text.sections[section.key])}</h2>
${section.incomplete ? `<p>${escapeHtml(view.text.incomplete)}</p>` : ''}
${section.groups.length ? section.groups.map(group => renderGroup(group, view)).join('') : `<p>${escapeHtml(view.text.empty)}</p>`}
</section>`;

/** Structure and CSS are literals. Every dynamic value is encoded as text, never inserted as markup or a URL. */
export const renderSnapshot = (document: SnapshotDocument, locale: string, includeGoldAndLedger = false): string => {
    const view = viewFor(document.exportedAt, locale, includeGoldAndLedger);
    const { text, instant, now } = view;
    const sections = document.sections.filter(section => has(text.sections, section.key) && (includeGoldAndLedger || section.key !== 'finances'));
    const money = sections.some(section => section.key === 'finances') ? text.goldIncluded : text.goldOmitted;
    return `<!doctype html>
<html lang="${escapeHtml(locale)}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'">
<title>${escapeHtml(text.title)}</title>
<style>
:root { color-scheme: light dark; }
body { max-width: 48rem; margin: auto; padding: 1rem; font: 1rem/1.55 system-ui, sans-serif; overflow-wrap: anywhere; }
section { border-top: 1px solid currentColor; }
li { margin-bottom: .5rem; }
small { display: block; }
</style>
</head>
<body>
<header><h1>${escapeHtml(text.title)}</h1>
<p>${escapeHtml(fill(text.exported, { time: instant.format(now) }))}</p>
<p>${escapeHtml(text.offline)} ${escapeHtml(money)}</p>
${document.isDemo ? `<p>${escapeHtml(text.demo)}</p>` : ''}</header>
<main>${sections.map(section => renderSection(section, view)).join('')}</main>
</body>
</html>`;
};
