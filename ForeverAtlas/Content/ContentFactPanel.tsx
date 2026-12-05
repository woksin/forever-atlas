// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../Localization/fillTemplate';
import { Alert, Box, Chip, Divider, Paper, Typography } from '@mui/material';
import { ContentTimelineEntry } from './Timeline/Listing/Listing';
import { ContentFactKind } from './ContentFactKind';
import { ContentFactStatus } from './ContentFactStatus';
import { FactStatusChip, FixtureChip } from './FactStatusChip';
import { ContentImpactView } from './Impact/Graph/ContentImpactView';
import { VerifyFactForm } from './Facts/Verifying/VerifyFactForm';
import { RejectFactForm } from './Facts/Rejecting/RejectFactForm';
import { RescheduleReleaseForm } from './Timeline/Rescheduling/RescheduleReleaseForm';
import { CancelReleaseButton } from './Timeline/Cancellation/CancelReleaseButton';
import { contentText } from './contentText';
import { drivesPlans, factKindLabels, formatInstant } from './labels';
import { panelPadding } from '../Design/responsive';

const reviewer = 'Local reviewer';

export interface ContentFactPanelProps {
    fact?: ContentTimelineEntry;
}

/** One fact: status, audit trail, review actions and its impact. */
export const ContentFactPanel = ({ fact }: ContentFactPanelProps) => {
    const { common, labels, factPanel } = useTranslation(contentText);
    if (!fact) return <Typography color='text.secondary'>{factPanel.select}</Typography>;
    const factId = fact.id.toString();
    const proposed = fact.proposedEffectiveAt ? new Date(fact.proposedEffectiveAt).toISOString().slice(0, 16) : '';

    return (
        <Paper variant='outlined' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                <Typography variant='h6' sx={{ flex: 1 }}>{fact.assertion}</Typography>
                <Chip size='small' variant='outlined' label={factKindLabels(labels.factKind)[fact.kind]} />
                <FactStatusChip status={fact.status} />
                {fact.isFixture && <FixtureChip />}
            </Box>
            <Typography variant='body2' color='text.secondary'>{fillTemplate(factPanel.effective, { effective: formatInstant(fact.effectiveAt, common.unknown), verified: formatInstant(fact.verifiedAt, common.unknown) })}</Typography>
            <Box>
                <Typography variant='overline' color='text.secondary'>{factPanel.audit}</Typography>
                {[...fact.audit].map((entry, index) => (
                    <Typography key={index} variant='body2'>{fillTemplate(factPanel.auditEntry, { at: formatInstant(entry.at, common.unknown), by: entry.by, action: entry.action })}{entry.note ? ` · ${entry.note}` : ''}</Typography>
                ))}
            </Box>
            {fact.status === ContentFactStatus.tentative && (
                <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
                    <VerifyFactForm factId={factId} reviewer={reviewer} proposedEffectiveAt={proposed} />
                    <RejectFactForm factId={factId} reviewer={reviewer} />
                </Box>
            )}
            {fact.kind === ContentFactKind.release && drivesPlans(fact.status) && (
                <Box key={factId} sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
                    <RescheduleReleaseForm factId={factId} reviewer={reviewer} />
                    <CancelReleaseButton factId={factId} reviewer={reviewer} />
                </Box>
            )}
            <Divider />
            <Typography variant='subtitle1'>{factPanel.impact}</Typography>
            <ContentImpactView factId={factId} />
        </Paper>
    );
};

export const FixtureNotice = () => {
    const { factPanel } = useTranslation(contentText);
    return <Alert severity='info'>{factPanel.fixtureNotice}</Alert>;
};
