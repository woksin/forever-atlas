// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, Chip, Link, Paper, Stack, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { isItemIdLabel, ItemLabel, itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ConfidenceChip, FixtureChip } from '../../MarketChips';
import { useMarketFormat } from '../../useMarketFormat';
import { watchlistText } from '../watchlistText';
import { AlertState } from '../AlertState';
import { DismissWatchlistAlert } from '../DismissingAlert/DismissingAlert';
import { WatchlistAlert } from './Listing';
import { useStateIcon } from '../../../Design/StateIcon';

export const AlertRow = ({ row, names }: { row: WatchlistAlert; names?: ItemNames }) => {
    const text = useTranslation(watchlistText).row;
    const { format, price, dateTime, relative } = useMarketFormat();
    const statusIcon = useStateIcon(row.state === AlertState.triggered ? 'attention' : 'neutral');
    const statusLabel: Record<AlertState, string> = {
        [AlertState.triggered]: text.status.triggered,
        [AlertState.snoozed]: text.status.snoozed,
        [AlertState.dismissed]: text.status.dismissed,
        [AlertState.noObservation]: text.status.noObservation,
        [AlertState.futureObservation]: text.status.futureObservation,
        [AlertState.oldObservation]: text.status.oldObservation,
        [AlertState.noAsk]: text.status.noAsk,
        [AlertState.withinThresholds]: text.status.withinThresholds,
    };
    const ageText = () => {
        if (!row.observedAt) return text.neverObserved;
        const observed = dateTime(row.observedAt);
        return row.state === AlertState.futureObservation
            ? format.fill(text.dated, { time: observed })
            : format.fill(text.observed, { age: relative(row.observedAt), time: observed });
    };
    const [command] = DismissWatchlistAlert.use();
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const itemNames = !row.isFixture && isItemIdLabel(row.itemId, row.itemName) ? names : undefined;
    const name = itemName(row.itemId, itemNames, row.itemName);
    const active = row.state === AlertState.triggered;
    const itemParams = new URLSearchParams({ workspace: row.workspaceId.toString(), market: row.marketKey });
    const below = row.belowCopper == null ? undefined : format.fill(text.atOrBelow, { price: price(row.belowCopper) });
    const above = row.aboveCopper == null ? undefined : format.fill(text.atOrAbove, { price: price(row.aboveCopper) });
    const thresholds = below && above ? format.fill(text.thresholdsJoin, { below, above }) : below ?? above ?? '';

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
                    <Chip size='small' icon={statusIcon} color={active ? 'info' : 'default'} label={statusLabel[row.state]} />
                </Stack>
                <Typography variant='body2'>{format.fill(text.latestAsk, { ask: price(row.askCopper), thresholds })}</Typography>
                <Typography variant='body2' color='text.secondary'>
                    {format.fill(text.sourceLine, {
                        age: ageText(),
                        source: row.providerId ? format.fill(text.source, { provider: row.providerId, evidence: row.factType ?? text.evidenceUnknown }) : text.sourceUnavailable,
                    })}
                </Typography>
                <Stack direction='row' spacing={1} useFlexGap flexWrap='wrap' alignItems='center'>
                    {row.confidence ? <ConfidenceChip confidence={row.confidence} /> : <Chip size='small' variant='outlined' label={text.confidenceUnavailable} />}
                    {row.state === AlertState.snoozed && row.snoozedUntil && (
                        <Typography variant='body2' color='text.secondary'>{format.fill(text.until, { time: dateTime(row.snoozedUntil) })}</Typography>
                    )}
                    {active && (
                        <>
                            <Button size='small' disabled={busy} aria-label={format.fill(text.acknowledgeLabel, { item: name })} onClick={() => dismiss(false)}>
                                {text.acknowledge}
                            </Button>
                            <Button size='small' disabled={busy} aria-label={format.fill(text.snoozeLabel, { item: row.itemName })} onClick={() => dismiss(true)}>
                                {text.snooze}
                            </Button>
                        </>
                    )}
                </Stack>
                {failed && <Alert severity='error' role='status'>{text.failed}</Alert>}
            </Stack>
        </Paper>
    );
};
