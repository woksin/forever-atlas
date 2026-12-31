// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Chip, Message } from '@cratis/components/Display';
import { WithGlossary } from '../Glossary/GlossaryHint';
import { formatCopper, formatRelative } from './format';
import { designText } from './designText';
import './Primitives.css';

/** Formats a copper amount that may be negative, such as a margin. Presentation only. */
export const formatSignedCopper = (copper: number, locale?: string): string =>
    copper < 0 ? `−${formatCopper(-copper, locale)}` : formatCopper(copper, locale);

/** A copper amount, or the word Unknown. An unknown amount is never shown as zero. */
export const Money = ({ copper, unknown }: { copper: number | undefined | null; unknown?: string }) => {
    const { evidence } = useTranslation(designText);
    const locale = useLocale();
    return copper === undefined || copper === null
        ? <span className='atlas-text-body atlas-text-secondary'>{unknown ?? evidence.unknown}</span>
        : <span>{formatSignedCopper(copper, locale?.formatLocale)}</span>;
};

const knowledgeTone = (knowledge: string | undefined) => knowledge === 'known' ? 'success' : knowledge === 'stale' ? 'warning' : 'outline';

/** Known, stale or unknown, as the server judged the observation. */
export const KnowledgeChip = ({ knowledge }: { knowledge: string | undefined }) => {
    const { evidence } = useTranslation(designText);
    const label = knowledge === 'known' ? evidence.known : knowledge === 'stale' ? evidence.stale : evidence.unknown;
    return <span className='atlas-chip' data-tone={knowledgeTone(knowledge)}><Chip label={label} /></span>;
};

export const EstimateChip = ({ label }: { label?: string }) => {
    const { evidence } = useTranslation(designText);
    return <WithGlossary term='estimate'><span className='atlas-chip' data-tone='info'><Chip label={label ?? evidence.estimate} /></span></WithGlossary>;
};

export const DemoChip = () => {
    const { evidence } = useTranslation(designText);
    return <WithGlossary term='demo'><span className='atlas-chip' data-tone='warning'><Chip label={evidence.demo} /></span></WithGlossary>;
};

/** Evidence label for where a price comes from. */
export const basisLabel = (basis: string | undefined, locale = 'en'): string => {
    const { priceBasis, evidence } = designText.forLocale(locale);
    if (basis === undefined || basis === 'unknown') return evidence.unknown;
    return Object.prototype.hasOwnProperty.call(priceBasis, basis) ? priceBasis[basis as keyof typeof priceBasis] : basis;
};

export const observedLabel = (observedAt: Date | string | undefined, locale = 'en'): string => {
    const { evidence } = designText.forLocale(locale);
    return observedAt ? evidence.observed.replace('{time}', formatRelative(observedAt, undefined, locale)) : evidence.neverObserved;
};

export const percent = (chance: number, locale = 'en'): string => {
    const rounded = Math.round(chance * 100);
    if (new Intl.Locale(locale).language === 'en') return `${rounded}%`;
    return new Intl.NumberFormat(locale, { style: 'percent', useGrouping: false }).format(rounded === 0 ? 0 : rounded / 100);
};

/** States the catalog version and that its values are invented fixture values. */
export const FixtureNotice = ({ version, notice }: { version: string; notice?: string }) => {
    const { fixture } = useTranslation(designText);
    return (
        <div role='alert'>
            <Message severity='info' live={false}>
                {fixture.catalog} <strong>{version}</strong>. {notice ?? fixture.notice}
            </Message>
        </div>
    );
};

/** A titled list of assumptions, evidence or gaps. Renders nothing when the list is empty. */
export const NoteList = ({ title, notes, severity }: { title: string; notes: readonly string[] | undefined; severity?: 'info' | 'warning' | 'error' }) => {
    if (!notes || notes.length === 0) return null;
    const list = (
        <ul className='atlas-note-list__items'>
            {notes.map(note => <li key={note}>{note}</li>)}
        </ul>
    );
    return severity
        ? <div role='alert'><Message severity={severity === 'warning' ? 'warn' : severity} live={false}><div><p className='atlas-note-list__title'>{title}</p>{list}</div></Message></div>
        : <div><p className='atlas-note-list__title atlas-text-secondary'>{title}</p>{list}</div>;
};

export const Panel = ({ title, aside, children }: { title: ReactNode; aside?: ReactNode; children: ReactNode }) => (
    <section className='atlas-panel'>
        <div className='atlas-panel__header'>
            <h2 className='atlas-panel__title'>{title}</h2>
            {aside}
        </div>
        {children}
    </section>
);

/** A panel that starts closed: only its title shows until the player opens it. Controls belong in the body, never in the summary. */
export const FoldedPanel = ({ title, children }: { title: ReactNode; children: ReactNode }) => (
    <details className='atlas-panel atlas-panel--folded'>
        <summary className='atlas-panel__summary'><h2 className='atlas-panel__title'>{title}</h2></summary>
        <div className='atlas-panel__body'>{children}</div>
    </details>
);

export const Metric = ({ label, value, hint }: { label: string; value: ReactNode; hint?: string }) => (
    <div className='atlas-metric'>
        <span className='atlas-metric__label atlas-text-secondary'>{label}</span>
        <div className='atlas-metric__value'>{value}</div>
        {hint && <span className='atlas-metric__hint atlas-text-secondary'>{hint}</span>}
    </div>
);
