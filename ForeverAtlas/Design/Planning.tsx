// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Alert, Box, Chip, Paper, Typography } from '@mui/material';
import { WithGlossary } from '../Glossary/GlossaryHint';
import { formatCopper, formatRelative } from './format';
import { designText } from './designText';

/** Formats a copper amount that may be negative, such as a margin. Presentation only. */
export const formatSignedCopper = (copper: number, locale?: string): string =>
    copper < 0 ? `−${formatCopper(-copper, locale)}` : formatCopper(copper, locale);

/** A copper amount, or the word Unknown. An unknown amount is never shown as zero. */
export const Money = ({ copper, unknown }: { copper: number | undefined | null; unknown?: string }) => {
    const { evidence } = useTranslation(designText);
    const locale = useLocale();
    return copper === undefined || copper === null
        ? <Typography component='span' variant='body2' color='text.secondary'>{unknown ?? evidence.unknown}</Typography>
        : <span>{formatSignedCopper(copper, locale?.formatLocale)}</span>;
};

const knowledgeColor = (knowledge: string | undefined) => knowledge === 'known' ? 'success' : knowledge === 'stale' ? 'warning' : 'default';

/** Known, stale or unknown, as the server judged the observation. */
export const KnowledgeChip = ({ knowledge }: { knowledge: string | undefined }) => {
    const { evidence } = useTranslation(designText);
    const label = knowledge === 'known' ? evidence.known : knowledge === 'stale' ? evidence.stale : evidence.unknown;
    return <Chip size='small' label={label} color={knowledgeColor(knowledge)} variant={knowledge === 'known' || knowledge === 'stale' ? 'filled' : 'outlined'} />;
};

export const EstimateChip = ({ label }: { label?: string }) => {
    const { evidence } = useTranslation(designText);
    return <WithGlossary term='estimate'><Chip size='small' variant='outlined' color='info' label={label ?? evidence.estimate} /></WithGlossary>;
};

export const DemoChip = () => {
    const { evidence } = useTranslation(designText);
    return <WithGlossary term='demo'><Chip size='small' color='warning' label={evidence.demo} /></WithGlossary>;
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
        <Alert severity='info' variant='outlined'>
            {fixture.catalog} <strong>{version}</strong>. {notice ?? fixture.notice}
        </Alert>
    );
};

/** A titled list of assumptions, evidence or gaps. Renders nothing when the list is empty. */
export const NoteList = ({ title, notes, severity }: { title: string; notes: readonly string[] | undefined; severity?: 'info' | 'warning' | 'error' }) => {
    if (!notes || notes.length === 0) return null;
    const list = (
        <Box component='ul' sx={{ m: 0, pl: 2.5 }}>
            {notes.map(note => <Typography key={note} component='li' variant='body2'>{note}</Typography>)}
        </Box>
    );
    return severity
        ? <Alert severity={severity} variant='outlined'><Typography variant='subtitle2'>{title}</Typography>{list}</Alert>
        : <Box><Typography variant='subtitle2' color='text.secondary' sx={{ mb: 0.5 }}>{title}</Typography>{list}</Box>;
};

export const Panel = ({ title, aside, children }: { title: ReactNode; aside?: ReactNode; children: ReactNode }) => (
    <Paper variant='outlined' component='section' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
            <Typography variant='h2' component='h2' sx={{ fontSize: 18, flexGrow: 1 }}>{title}</Typography>
            {aside}
        </Box>
        {children}
    </Paper>
);

export const Metric = ({ label, value, hint }: { label: string; value: ReactNode; hint?: string }) => (
    <Paper variant='outlined' sx={{ p: 1.5, flex: '1 1 180px' }}>
        <Typography variant='overline' color='text.secondary'>{label}</Typography>
        <Typography variant='h6' component='div'>{value}</Typography>
        {hint && <Typography variant='caption' color='text.secondary'>{hint}</Typography>}
    </Paper>
);
