// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Alert, Box, Chip, Paper, Typography } from '@mui/material';
import { formatCopper, formatRelative } from './format';

/** Formats a copper amount that may be negative, such as a margin. Presentation only. */
export const formatSignedCopper = (copper: number): string =>
    copper < 0 ? `−${formatCopper(-copper)}` : formatCopper(copper);

/** A copper amount, or the word Unknown. An unknown amount is never shown as zero. */
export const Money = ({ copper, unknown = 'Unknown' }: { copper: number | undefined | null; unknown?: string }) =>
    copper === undefined || copper === null
        ? <Typography component='span' variant='body2' color='text.secondary'>{unknown}</Typography>
        : <span>{formatSignedCopper(copper)}</span>;

const knowledgeColor = (knowledge: string | undefined) => knowledge === 'known' ? 'success' : knowledge === 'stale' ? 'warning' : 'default';
const knowledgeLabel = (knowledge: string | undefined) => knowledge === 'known' ? 'Known' : knowledge === 'stale' ? 'Stale' : 'Unknown';

/** Known, stale or unknown, as the server judged the observation. */
export const KnowledgeChip = ({ knowledge }: { knowledge: string | undefined }) => (
    <Chip size='small' label={knowledgeLabel(knowledge)} color={knowledgeColor(knowledge)} variant={knowledge === 'known' || knowledge === 'stale' ? 'filled' : 'outlined'} />
);

export const EstimateChip = ({ label = 'Estimate' }: { label?: string }) => <Chip size='small' variant='outlined' color='info' label={label} />;

export const DemoChip = () => <Chip size='small' color='warning' label='Demo data' />;

const priceBasisLabels: Record<string, string> = {
    'vendor': 'Vendor (fixture catalog)',
    'auction': 'Auction',
    'owned-vendor-floor': 'Owned, valued at vendor sale price',
    'craft': 'Crafted from reagents',
    'disenchant': 'Disenchant',
    'unknown': 'Unknown',
};

/** Evidence label for where a price comes from. */
export const basisLabel = (basis: string | undefined): string => priceBasisLabels[basis ?? 'unknown'] ?? basis ?? 'Unknown';

export const observedLabel = (observedAt: Date | string | undefined): string => observedAt ? `Observed ${formatRelative(observedAt)}` : 'Never observed';

export const percent = (chance: number): string => `${Math.round(chance * 100)}%`;

/** States the catalog version and that its values are invented fixture values. */
export const FixtureNotice = ({ version, notice }: { version: string; notice?: string }) => (
    <Alert severity='info' variant='outlined'>
        Catalog <strong>{version}</strong>. {notice ?? 'Item names, vendor prices and recipes come from a synthetic fixture catalog, not verified game data.'}
    </Alert>
);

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
