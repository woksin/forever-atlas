// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fragment, useState } from 'react';
import { Alert, Box, Button, Chip, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { FarmLootView, FarmSessionView } from './Journal';
import type { LootVendorMinimum, SessionVendorFloor } from '../../Pricing/VendorFloors/VendorFloors';
import { LootVendorMinimumNote } from '../../Pricing/VendorFloors/LootVendorMinimumNote';
import { ItemLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { FarmSessionState } from '../FarmSessionState';
import { WhereToGetIt } from '../../LootLog/Listing/WhereToGetIt';
import { FarmSessionSource } from '../../FarmSessionSource';
import { FarmSaleChannel } from '../FarmSaleChannel';
import { FarmCashKind } from '../FarmCashKind';
import { LootValueBasis } from '../LootValueBasis';
import { RecordFarmLootSale } from '../RecordingSale/RecordingSale';
import { RepriceFarmSessionLoot } from '../Repricing/Repricing';
import { CharacterNames } from '../../useCharacterNames';
import { useCommandRunner } from '../../useCommandRunner';
import { formatDuration, formatInstant, formatOptionalCopper, formatRate, formatSignedCopper, parseGoldToCopper } from '../../money';
import { cashKindLabels, costCategoryLabels, saleChannelLabels, valueBasisLabels } from './labels';

const SellLoot = ({ session, line }: { session: FarmSessionView; line: FarmLootView }) => {
    const [sale] = RecordFarmLootSale.use();
    const runner = useCommandRunner();
    const unsold = line.quantity - line.soldQuantity;
    const [quantity, setQuantity] = useState(String(unsold));
    const [proceeds, setProceeds] = useState('');
    const [channel, setChannel] = useState<FarmSaleChannel>(FarmSaleChannel.auction);
    const quantityValue = /^\d{1,7}$/.test(quantity) ? Number(quantity) : 0;
    const copper = parseGoldToCopper(proceeds);
    const valid = quantityValue >= 1 && quantityValue <= unsold && copper !== undefined;

    const record = async () => {
        if (!valid) return;
        const done = await runner.run(() => {
            sale.sessionId = session.id as never;
            sale.itemId = line.itemId;
            sale.quantity = quantityValue;
            sale.netProceeds = copper as never;
            sale.channel = channel;
            return sale.execute();
        });
        if (done) setProceeds('');
    };

    if (unsold <= 0) return <Typography variant='body2' color='text.secondary'>All sold</Typography>;
    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
            <TextField size='small' label='Sold' value={quantity} onChange={e => setQuantity(e.target.value)} error={quantityValue < 1 || quantityValue > unsold} sx={{ width: 90 }} slotProps={{ htmlInput: { inputMode: 'numeric', 'aria-label': `Quantity of ${line.itemName} sold` } }} />
            <TextField size='small' label='Net proceeds (g)' value={proceeds} onChange={e => setProceeds(e.target.value)} error={!!proceeds && copper === undefined} sx={{ width: 150 }} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
            <TextField select size='small' label='Sold via' value={channel} onChange={e => setChannel(Number(e.target.value) as FarmSaleChannel)} sx={{ width: 120 }}>
                {Object.entries(saleChannelLabels).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
            </TextField>
            <Button size='small' variant='outlined' disabled={runner.busy || !valid} onClick={record}>Record sale</Button>
            {runner.error && <Typography variant='caption' color='error'>{runner.error}</Typography>}
        </Box>
    );
};

const importedValuationNotes: Partial<Record<FarmSessionSource, string>> = {
    [FarmSessionSource.addonTelemetry]: 'Addon bag gains have no reference-price estimate. Net purse movement is shown in the notes, not included in recorded cash or treated as profit.',
    [FarmSessionSource.lootAppraiserReloaded]: 'Imported LootAppraiser Reloaded observation. Any addon estimate in the notes is separate from recorded cash and Atlas loot valuations.',
};

const SessionDetail = ({ session, names, minimum }: { session: FarmSessionView; names?: ItemNames; minimum?: LootVendorMinimum }) => {
    const [reprice] = RepriceFarmSessionLoot.use();
    const runner = useCommandRunner();

    const repriceNow = () => runner.run(() => {
        reprice.sessionId = session.id as never;
        return reprice.execute();
    }, 'The loot could not be repriced.');

    const valuationNote = importedValuationNotes[session.source];
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, py: 1 }}>
            {valuationNote ? (
                <Typography variant='body2' color='text.secondary'>{valuationNote}</Typography>
            ) : (
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                    <Typography variant='body2' color='text.secondary'>
                        Loot valued {formatInstant(session.latestValuedAt)} against price table "{session.priceTableVersion ?? 'unknown'}".
                        {' '}Value when the session ended: {formatOptionalCopper(session.valuedAtEndCopper)} (estimate, all loot).
                    </Typography>
                    <Button size='small' variant='outlined' disabled={runner.busy} onClick={repriceNow}>Reprice loot</Button>
                </Box>
            )}
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
            {minimum && session.loot.some(line => line.quantity > line.soldQuantity) && (
                <Typography variant='body2'>
                    Vendor floor for unsold loot (minimum): {formatOptionalCopper(minimum.totalCopper)}. <LootVendorMinimumNote minimum={minimum} />
                </Typography>
            )}
            {session.loot.length === 0 ? <Typography variant='body2' color='text.secondary'>No loot recorded.</Typography> : (
                <Table size='small' aria-label='Session loot'>
                    <TableHead>
                        <TableRow>{['Item', 'Looted', 'Sold', 'Unit estimate', 'Unsold estimate', 'Basis', 'Sale'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                    </TableHead>
                    <TableBody>
                        {session.loot.map(line => (
                            <TableRow key={line.itemId}>
                                <TableCell>
                                    {session.source === FarmSessionSource.addonTelemetry ? <>
                                        <ItemLabel itemId={line.itemId} names={names} />
                                        <WhereToGetIt workspaceId={session.workspaceId} itemId={line.itemId} />
                                    </> : line.itemName}
                                </TableCell>
                                <TableCell>{line.quantity}</TableCell>
                                <TableCell>{line.soldQuantity}</TableCell>
                                <TableCell>{formatOptionalCopper(line.unitEstimateCopper)}</TableCell>
                                <TableCell>{formatOptionalCopper(line.unsoldEstimateCopper)}</TableCell>
                                <TableCell><Chip size='small' variant='outlined' color={line.basis === LootValueBasis.unknown ? 'warning' : 'default'} label={valueBasisLabels[line.basis]} /></TableCell>
                                <TableCell><SellLoot session={session} line={line} /></TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            )}
            {session.cash.length > 0 && (
                <Table size='small' aria-label='Session cash'>
                    <TableHead>
                        <TableRow>{['When', 'Realized', 'Detail', 'Amount'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                    </TableHead>
                    <TableBody>
                        {session.cash.map((cash, index) => (
                            <TableRow key={index}>
                                <TableCell>{formatInstant(cash.at)}</TableCell>
                                <TableCell>{cashKindLabels[cash.kind]}</TableCell>
                                <TableCell>
                                    {cash.kind === FarmCashKind.cost && cash.costCategory !== undefined && cash.costCategory !== null ? costCategoryLabels[cash.costCategory] : ''}
                                    {cash.kind === FarmCashKind.sale && cash.channel !== undefined && cash.channel !== null ? `${cash.quantity ?? ''} × ${session.loot.find(line => line.itemId === cash.itemId)?.itemName ?? 'item'} via ${saleChannelLabels[cash.channel]}` : ''}
                                    {cash.description ? ` ${cash.description}` : ''}
                                </TableCell>
                                <TableCell>{formatSignedCopper(cash.kind === FarmCashKind.cost ? -cash.amount : cash.amount, true)}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            )}
            {session.notes.length > 0 && (
                <Box component='ul' sx={{ m: 0, pl: 3 }}>
                    {session.notes.map((note, index) => <Typography key={index} component='li' variant='body2'>{formatInstant(note.at)}: {note.text}</Typography>)}
                </Box>
            )}
        </Box>
    );
};

const headers = ['Started', 'Character', 'Route', 'Active time', 'Realized net', 'Unsold loot (estimate)', 'Realized / h', 'Expected / h', ''];

type SessionListProps = { sessions: FarmSessionView[]; characters: CharacterNames; names?: ItemNames; floors?: readonly SessionVendorFloor[] };

/** Ended sessions, newest first. Realized and estimated figures sit in separate columns. */
export const SessionList = ({ sessions, characters, names, floors }: SessionListProps) => {
    const ended = sessions.filter(session => session.state === FarmSessionState.ended);
    const samples = ended.some(session => session.source !== FarmSessionSource.manual)
        ? ended.filter(session => session.isSample)
        : [];

    return (
        <>
            <SessionTable sessions={samples.length > 0 ? ended.filter(session => !session.isSample) : ended} characters={characters} names={names} floors={floors} />
            {samples.length > 0 && <SessionTable sessions={samples} characters={characters} samples />}
        </>
    );
};

const importedSourceLabels: Partial<Record<FarmSessionSource, string>> = {
    [FarmSessionSource.addonTelemetry]: 'Addon',
    [FarmSessionSource.lootAppraiserReloaded]: 'LootAppraiser Reloaded',
};

const SessionIdentityCells = ({ session, characters }: { session: FarmSessionView; characters: CharacterNames }) => {
    const sourceLabel = importedSourceLabels[session.source];
    const character = session.source === FarmSessionSource.lootAppraiserReloaded ? 'Not linked' : characters.nameOf(session.characterId);
    return <>
        <TableCell>
            {formatInstant(session.startedAt)}
            {session.isSample && <Chip size='small' variant='outlined' label='Sample data' sx={{ ml: 1 }} />}
            {sourceLabel && <Chip size='small' variant='outlined' label={sourceLabel} sx={{ ml: 1 }} />}
        </TableCell>
        <TableCell>{character}</TableCell>
    </>;
};

const realizedNetLabel = (session: FarmSessionView) =>
    session.source === FarmSessionSource.lootAppraiserReloaded && session.cash.length === 0
        ? 'Unknown' : formatSignedCopper(session.realizedNetCopper);

const SessionTable = ({ sessions, characters, names, floors, samples = false }: SessionListProps & { samples?: boolean }) => {
    const [expanded, setExpanded] = useState<string>();
    const titleId = samples ? 'sample-sessions-title' : 'sessions-title';

    return (
        <Paper variant='outlined' component='section' aria-labelledby={titleId} sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id={titleId} variant='h2' component='h2'>{samples ? 'Sample sessions' : 'Sessions'}</Typography>
            {sessions.length === 0 ? <Typography color='text.secondary'>No ended sessions yet. Start one above or log a finished session.</Typography> : (
                <TableContainer>
                    <Table size='small' aria-label={samples ? 'Sample farm sessions' : 'Farm sessions'}>
                        <TableHead>
                            <TableRow>{headers.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {sessions.map(session => {
                                const id = session.id.toString();
                                const isOpen = expanded === id;
                                return (
                                    <Fragment key={id}>
                                        <TableRow>
                                            <SessionIdentityCells session={session} characters={characters} />
                                            <TableCell>{session.routeName ?? 'No route'}</TableCell>
                                            <TableCell>{formatDuration(session.activeSeconds)}</TableCell>
                                            <TableCell>{realizedNetLabel(session)}</TableCell>
                                            <TableCell>
                                                {formatOptionalCopper(session.provisionalLootCopper)}
                                                {session.unpricedLootLines > 0 && <Chip size='small' color='warning' variant='outlined' label={`${session.unpricedLootLines} unpriced`} sx={{ ml: 1 }} />}
                                            </TableCell>
                                            <TableCell>{formatRate(session.realizedCopperPerHour)}</TableCell>
                                            <TableCell>{formatRate(session.expectedCopperPerHour)}</TableCell>
                                            <TableCell><Button size='small' aria-expanded={isOpen} onClick={() => setExpanded(isOpen ? undefined : id)}>{isOpen ? 'Hide' : 'Details'}</Button></TableCell>
                                        </TableRow>
                                        {isOpen && (
                                            <TableRow>
                                                <TableCell colSpan={headers.length}><SessionDetail session={session} names={names} minimum={floors?.find(floor => floor.sessionId.toString() === id)?.minimum} /></TableCell>
                                            </TableRow>
                                        )}
                                    </Fragment>
                                );
                            })}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
            <Typography variant='caption' color='text.secondary'>
                Expected / h adds the unsold loot estimate to realized net. A rate is unknown for sessions under one active minute.
            </Typography>
        </Paper>
    );
};
