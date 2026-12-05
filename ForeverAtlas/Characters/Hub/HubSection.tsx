// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useId } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Chip, Paper, Typography } from '@mui/material';
import { Freshness } from './freshness';
import { assessEvidenceAge, evidenceAgeMarkers, type EvidenceSource } from '../../Design/evidence';
import { useEvidenceAgeLimits } from '../../Design/EvidenceAgeContext';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';

export interface HubSectionProps {
    title: string;
    freshness: Freshness;
    observedAt?: Date | string;
    evidenceSource?: EvidenceSource;
    /** What to do to get data when nothing was imported. */
    howToImport: string;
    link?: { to: string; label: string };
    /** Shown while the section's own data is still loading. */
    isLoading?: boolean;
    children?: ReactNode;
    footer?: ReactNode;
}

/** A compact hub section: title, freshness chip, the top rows, and a link to the page that owns the data. Never an empty box. */
export const HubSection = ({ title, freshness: coverage, observedAt, evidenceSource = 'characterSection', howToImport, link, isLoading, children, footer }: HubSectionProps) => {
    const { hub: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const headingId = useId();
    const assessment = assessEvidenceAge(observedAt, evidenceSource, useEvidenceAgeLimits());
    const freshness = coverage === 'none' ? coverage : assessment.stale ? 'stale' : 'fresh';
    const markers = evidenceAgeMarkers(assessment, format.locale);
    const relative = formatRelative(observedAt, undefined, format.locale);
    return (
        <Paper variant='outlined' component='section' aria-labelledby={headingId} sx={{ p: { xs: 1.5, sm: 2 }, display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0, overflowWrap: 'anywhere' }}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                <Typography id={headingId} variant='h6' component='h2'>{title}</Typography>
                {!isLoading && freshness === 'none' && <Chip size='small' variant='outlined' label={text.noData} />}
                {!isLoading && freshness === 'stale' && <Chip size='small' color='warning' label={format.fill(text.stale, { time: relative })} />}
                {!isLoading && freshness === 'fresh' && <Chip size='small' color='success' label={format.fill(text.observed, { time: relative })} />}
            </Box>
            {!isLoading && markers.length > 0 && <Typography variant='caption' color='text.secondary'>{markers.join(' · ')}</Typography>}
            {isLoading && <Typography variant='body2' color='text.secondary'>{text.loading}</Typography>}
            {!isLoading && freshness === 'none' && <Typography variant='body2' color='text.secondary'>{howToImport}</Typography>}
            {!isLoading && freshness !== 'none' && children}
            {footer}
            {link && <Button component={RouterLink} to={link.to} size='small' sx={{ alignSelf: 'flex-start' }}>{link.label}</Button>}
        </Paper>
    );
};

export const HubRows = ({ label, children }: { label: string; children: ReactNode }) => (
    <Box component='ul' aria-label={label} sx={{ m: 0, pl: 2, display: 'grid', gap: 0.25 }}>{children}</Box>
);

export interface HubProps { characterId: string; workspaceId: string }
