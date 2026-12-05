// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Alert, Box, Button, Checkbox, FormControlLabel, Paper, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { isItemIdLabel, ItemLabel, itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { completenessLabel, formatRelative } from '../../../Design/format';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { WhereToGetIt } from '../../../Farming/LootLog/Listing/WhereToGetIt';
import { toPlainText } from '../../../Workshop/Production/Plan/shoppingListFormats';
import { SetRaidPrepManualItem } from '../Checking/Checking';
import { RaidPrepChecklist, RaidPrepHolding, RaidPrepItemReadiness } from './Readiness';

const locationLabels: Record<string, string> = { bags: 'Bags', bank: 'Bank', mail: 'Mail' };

const holdingDetails = (holding: RaidPrepHolding, now: Date): string => {
    if (holding.knowledge === 'unknown') return holding.observedAt ? `Unknown · ${formatRelative(holding.observedAt, now)}` : 'Unknown · Never observed';
    const count = holding.quantity == null ? 'Quantity unknown' : `${holding.quantity} observed`;
    return `${count} · ${completenessLabel(holding.completeness)} · ${formatRelative(holding.observedAt, now)}${holding.knowledge === 'stale' ? ' · Stale' : ''}`;
};

const itemStatus = (item: RaidPrepItemReadiness): string => {
    if (item.isReady) return 'Ready';
    if (item.canCollectMail) return 'Collect from mail';
    if (item.missingQuantity != null) return `${item.missingQuantity} missing`;
    return 'Not confirmed — refresh incomplete or stale observations';
};

const ChecklistItem = ({ workspaceId, item, now, names }: { workspaceId: Guid; item: RaidPrepItemReadiness; now: Date; names?: ItemNames }) => (
    <Box component='li' sx={{ mb: 1 }}>
        <Typography fontWeight={600}><ItemLabel itemId={item.itemId} fallback={item.itemName} names={isItemIdLabel(item.itemId, item.itemName) ? names : undefined} /> (#{item.itemId}) · {itemStatus(item)}</Typography>
        <Typography variant='body2'>Required: {item.requiredQuantity} · Observed in last snapshots: {item.observedQuantity ?? 'Unknown'} · Confirmed in fresh bags or bank: {item.freshUsableQuantity > 0 ? item.freshUsableQuantity : 'None confirmed'}</Typography>
        <Box component='ul' sx={{ pl: 2.5, m: 0 }}>
            {item.holdings.map(holding => (
                <Typography component='li' key={holding.location} variant='body2' color='text.secondary'>
                    {locationLabels[holding.location]}: {holdingDetails(holding, now)}
                </Typography>
            ))}
        </Box>
        {item.missingQuantity != null && item.missingQuantity > 0 && <WhereToGetIt workspaceId={workspaceId} itemId={item.itemId} />}
    </Box>
);

const MissingItemsExport = ({ items, names }: { items: readonly RaidPrepItemReadiness[]; names?: ItemNames }) => {
    const [status, setStatus] = useState('');
    const text = toPlainText(items.flatMap(item => item.missingQuantity != null && item.missingQuantity > 0
        ? [{ itemId: item.itemId, name: `${itemName(item.itemId, isItemIdLabel(item.itemId, item.itemName) ? names : undefined, item.itemName)} (#${item.itemId})`, quantity: item.missingQuantity }]
        : []));
    if (!text) return null;
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(text);
            setStatus('Missing items copied.');
        } catch {
            setStatus('Could not copy automatically. Select and copy the text below.');
        }
    };
    return (
        <Stack spacing={1} alignItems='flex-start'>
            <TextField multiline fullWidth size='small' label='Missing items shopping list' value={text}
                helperText='Only confirmed shortages are listed. Copy to a shopping list; this does not change Workshop’s production plan.'
                slotProps={{ input: { readOnly: true } }} />
            <Button size='small' variant='outlined' onClick={copy}>Copy missing items</Button>
            {status && <Typography role='status'>{status}</Typography>}
        </Stack>
    );
};

export const RaidPrepChecklistView = ({ workspaceId, checklist, character, raid, now, names }: {
    workspaceId: Guid; checklist: RaidPrepChecklist; character: string; raid?: string; now: Date; names?: ItemNames;
}) => {
    const titleId = useId();
    const runner = useCommandRunner();
    const [command, setValues] = SetRaidPrepManualItem.use();
    const { assignment, items, manualChecks, readyCount, totalCount } = checklist;
    const setChecked = (itemIndex: number, isChecked: boolean) => runner.run(() => {
        setValues({ workspaceId, assignmentId: assignment.id, itemIndex, isChecked });
        return command.execute();
    }, 'The manual check could not be saved.');

    return (
        <Paper component='article' aria-labelledby={titleId} variant='outlined' sx={{ p: 2 }}>
            <Stack spacing={1.5}>
                <Typography component='h3' variant='h3' id={titleId}>{character} · {assignment.templateName}</Typography>
                <Typography variant='body2'>{readyCount}/{totalCount} ready{assignment.role ? ` · Role: ${assignment.role}` : ''}{raid ? ` · ${raid}` : ' · No linked raid plan'}</Typography>
                {items.length > 0 && <Box component='ul' sx={{ pl: 2.5, m: 0 }}>
                    {items.map(item => <ChecklistItem workspaceId={workspaceId} item={item} key={item.itemId} now={now} names={names} />)}
                </Box>}
                {manualChecks.length > 0 && (
                    <Box component='fieldset' sx={{ m: 0, p: 1.5, border: 1, borderColor: 'divider', borderRadius: 1, minWidth: 0 }}>
                        <Typography component='legend' variant='subtitle2'>Manual checks</Typography>
                        <Stack>
                            {manualChecks.map(check => <FormControlLabel key={check.index} label={check.text} control={
                                <Checkbox checked={check.isChecked} disabled={runner.busy} onChange={(_, checked) => setChecked(check.index, checked)} />
                            } />)}
                        </Stack>
                    </Box>
                )}
                {runner.error && <Alert severity='error'>{runner.error}</Alert>}
                <MissingItemsExport items={items} names={names} />
            </Stack>
        </Paper>
    );
};
