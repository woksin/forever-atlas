// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, Chip, Link, Paper, Stack, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { formatRelative } from '../../../Design/format';
import { isItemIdLabel, ItemLabel, itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ConfidenceChip, FixtureChip } from '../../MarketChips';
import { formatDateTime, formatPrice } from '../../marketFormat';
import { AlertState } from '../AlertState';
import { DismissWatchlistAlert } from '../DismissingAlert/DismissingAlert';
import { WatchlistAlert } from './Listing';

const statusLabel: Record<AlertState, string> = {
    [AlertState.triggered]: 'Threshold met',
    [AlertState.snoozed]: 'Snoozed',
    [AlertState.dismissed]: 'Observation cleared',
    [AlertState.noObservation]: 'No observation in this market',
    [AlertState.futureObservation]: 'Observation time is in the future',
    [AlertState.oldObservation]: 'Observation too old to alert',
    [AlertState.noAsk]: 'No ask in the observation',
    [AlertState.withinThresholds]: 'Within thresholds',
};

const ageText = (row: WatchlistAlert) => {
    if (!row.observedAt) return 'Never observed';
    const observed = formatDateTime(row.observedAt);
    return row.state === AlertState.futureObservation ? `Dated ${observed}` : `Observed ${formatRelative(row.observedAt)} (${observed})`;
};

export const AlertRow = ({ row, names }: { row: WatchlistAlert; names?: ItemNames }) => {
    const [command] = DismissWatchlistAlert.use();
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const itemNames = !row.isFixture && isItemIdLabel(row.itemId, row.itemName) ? names : undefined;
    const name = itemName(row.itemId, itemNames, row.itemName);
    const active = row.state === AlertState.triggered;
    const itemParams = new URLSearchParams({ workspace: row.workspaceId.toString(), market: row.marketKey });
    const thresholds = [
        row.belowCopper == null ? undefined : `at or below ${formatPrice(row.belowCopper)}`,
        row.aboveCopper == null ? undefined : `at or above ${formatPrice(row.aboveCopper)}`,
    ].filter(Boolean).join(' or ');

    const dismiss = async (snooze: boolean) => {
        if (!active || busy || !row.observationKey) return;
        setBusy(true);
        setFailed(false);
        try {
            command.workspaceId = row.workspaceId;
            command.marketKey = row.marketKey;
            command.itemId = row.itemId;
            command.observationKey = row.observationKey;
            command.snooze = snooze;
            const result = await command.execute();
            setFailed(!result.isSuccess);
        } catch {
            setFailed(true);
        } finally {
            setBusy(false);
        }
    };

    return (
        <Paper component='li' variant='outlined' sx={{ px: 2, py: 1.5 }}>
            <Stack spacing={1}>
                <Stack direction='row' spacing={1} useFlexGap flexWrap='wrap' alignItems='center'>
                    <Link component={RouterLink} to={`/market/items/${row.itemId}?${itemParams}`}><ItemLabel itemId={row.itemId} names={itemNames} fallback={row.itemName} /></Link>
                    {row.isFixture && <FixtureChip />}
                    <Chip size='small' color={active ? 'info' : 'default'} label={statusLabel[row.state]} />
                </Stack>
                <Typography variant='body2'>Latest ask: {formatPrice(row.askCopper)} · Alert {thresholds}</Typography>
                <Typography variant='body2' color='text.secondary'>
                    {ageText(row)} · {row.providerId ? `Source: ${row.providerId} (${row.factType ?? 'evidence unknown'})` : 'Source unavailable'}
                </Typography>
                <Stack direction='row' spacing={1} useFlexGap flexWrap='wrap' alignItems='center'>
                    {row.confidence ? <ConfidenceChip confidence={row.confidence} /> : <Chip size='small' variant='outlined' label='Confidence unavailable' />}
                    {row.state === AlertState.snoozed && row.snoozedUntil && (
                        <Typography variant='body2' color='text.secondary'>Until {formatDateTime(row.snoozedUntil)}</Typography>
                    )}
                    {active && (
                        <>
                            <Button size='small' disabled={busy} aria-label={`Acknowledge ${name} alert`} onClick={() => dismiss(false)}>
                                Acknowledge
                            </Button>
                            <Button size='small' disabled={busy} aria-label={`Snooze ${row.itemName} for 24 hours`} onClick={() => dismiss(true)}>
                                Snooze 24 hours
                            </Button>
                        </>
                    )}
                </Stack>
                {failed && <Alert severity='error' role='status'>The alert could not be updated. It may have changed; check the latest status before trying again.</Alert>}
            </Stack>
        </Paper>
    );
};
