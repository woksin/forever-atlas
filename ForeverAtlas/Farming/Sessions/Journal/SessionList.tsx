// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fragment, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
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
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText, type FarmingText } from '../../farmingText';
import { CoinMovementPanel } from './CoinMovementPanel';
import { cashKindLabels, costCategoryLabels, saleChannelLabels, valueBasisLabels } from './labels';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';
import type { BuildMarker } from '../../../Accounts/Import/BuildMarkers/BuildMarkers';
import { BuildMarkerNotes } from '../../../Accounts/Import/BuildMarkers/BuildMarkerNotes';
import { SessionDeathSummary } from './SessionDeathSummary';
import { SourceYieldPanel } from './SourceYieldPanel';

const SellLoot = ({ session, line }: { session: FarmSessionView; line: FarmLootView }) => {
    const [sale] = RecordFarmLootSale.use();
    const runner = useCommandRunner();
    const { sessionList: text, labels } = useTranslation(farmingText);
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

    if (unsold <= 0) return <Typography variant='body2' color='text.secondary'>{text.allSold}</Typography>;
    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
            <TextField size='small' label={text.sold} value={quantity} onChange={e => setQuantity(e.target.value)} error={quantityValue < 1 || quantityValue > unsold} sx={{ width: 90 }} slotProps={{ htmlInput: { inputMode: 'numeric', 'aria-label': fillTemplate(text.soldAria, { item: line.itemName }) } }} />
            <TextField size='small' label={text.proceeds} value={proceeds} onChange={e => setProceeds(e.target.value)} error={!!proceeds && copper === undefined} sx={{ width: 150 }} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
            <TextField select size='small' label={text.soldVia} value={channel} onChange={e => setChannel(Number(e.target.value) as FarmSaleChannel)} sx={{ width: 120 }}>
                {Object.entries(saleChannelLabels(labels)).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
            </TextField>
            <Button size='small' variant='outlined' disabled={runner.busy || !valid} onClick={record}>{text.recordSale}</Button>
            {runner.error && <Typography variant='caption' color='error'>{runner.error}</Typography>}
        </Box>
    );
};

const importedValuationNotes = (text: FarmingText['sessionList']): Partial<Record<FarmSessionSource, string>> => ({
    [FarmSessionSource.addonTelemetry]: text.addonNote,
    [FarmSessionSource.lootAppraiserReloaded]: text.lootAppraiserNote,
});

const SessionDetail = ({ session, names, minimum }: { session: FarmSessionView; names?: ItemNames; minimum?: LootVendorMinimum }) => {
    const [reprice] = RepriceFarmSessionLoot.use();
    const runner = useCommandRunner();
    const { common, sessionList: text, labels } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;

    const repriceNow = () => runner.run(() => {
        reprice.sessionId = session.id as never;
        return reprice.execute();
    }, text.repriceFailed);

    const valuationNote = importedValuationNotes(text)[session.source];
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, py: 1 }}>
            {!session.isSample && session.source !== FarmSessionSource.lootAppraiserReloaded && session.characterId && session.endedAt && (
                <SessionDeathSummary workspaceId={session.workspaceId.toString()} characterId={session.characterId.toString()}
                    startedAt={session.startedAt} endedAt={session.endedAt} />
            )}
            {valuationNote ? (
                <Typography variant='body2' color='text.secondary'>{valuationNote}</Typography>
            ) : (
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                    <Typography variant='body2' color='text.secondary'>
                        {fillTemplate(text.valued, { when: formatInstant(session.latestValuedAt, common.unknown, locale), table: session.priceTableVersion ?? text.unknownTable })}
                        {' '}{fillTemplate(text.valueAtEnd, { value: formatOptionalCopper(session.valuedAtEndCopper, common.unknown, locale) })}
                    </Typography>
                    <Button size='small' variant='outlined' disabled={runner.busy} onClick={repriceNow}>{text.reprice}</Button>
                </Box>
            )}
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
            {minimum && session.loot.some(line => line.quantity > line.soldQuantity) && (
                <Typography variant='body2'>
                    {fillTemplate(text.vendorFloor, { value: formatOptionalCopper(minimum.totalCopper, common.unknown, locale) })} <LootVendorMinimumNote minimum={minimum} />
                </Typography>
            )}
            {session.loot.length === 0 ? <Typography variant='body2' color='text.secondary'>{text.noLoot}</Typography> : (
                <TableContainer><Table size='small' aria-label={text.lootLabel} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>{text.lootColumns.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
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
                                <TableCell>{formatOptionalCopper(line.unitEstimateCopper, common.unknown, locale)}</TableCell>
                                <TableCell>{formatOptionalCopper(line.unsoldEstimateCopper, common.unknown, locale)}</TableCell>
                                <TableCell><Chip size='small' variant='outlined' color={line.basis === LootValueBasis.unknown ? 'warning' : 'default'} label={valueBasisLabels(labels)[line.basis]} /></TableCell>
                                <TableCell><SellLoot session={session} line={line} /></TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table></TableContainer>
            )}
            {session.source === FarmSessionSource.addonTelemetry && <SourceYieldPanel session={session} />}
            {session.coinMovement && <CoinMovementPanel movement={session.coinMovement} />}
            {session.cash.length > 0 && (
                <TableContainer><Table size='small' aria-label={text.cashLabel} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>{text.cashColumns.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                    </TableHead>
                    <TableBody>
                        {session.cash.map((cash, index) => (
                            <TableRow key={index}>
                                <TableCell>{formatInstant(cash.at, common.unknown, locale)}</TableCell>
                                <TableCell>{cashKindLabels(labels)[cash.kind]}</TableCell>
                                <TableCell>
                                    {cash.kind === FarmCashKind.cost && cash.costCategory !== undefined && cash.costCategory !== null ? costCategoryLabels(labels)[cash.costCategory] : ''}
                                    {cash.kind === FarmCashKind.sale && cash.channel !== undefined && cash.channel !== null ? fillTemplate(text.saleDetail, { quantity: cash.quantity ?? '', item: session.loot.find(line => line.itemId === cash.itemId)?.itemName ?? text.itemFallback, channel: saleChannelLabels(labels)[cash.channel] }) : ''}
                                    {cash.description ? ` ${cash.description}` : ''}
                                </TableCell>
                                <TableCell>{formatSignedCopper(cash.kind === FarmCashKind.cost ? -cash.amount : cash.amount, true, locale)}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table></TableContainer>
            )}
            {session.notes.length > 0 && (
                <Box component='ul' sx={{ m: 0, pl: 3 }}>
                    {session.notes.map((note, index) => <Typography key={index} component='li' variant='body2'>{formatInstant(note.at, common.unknown, locale)}: {note.text}</Typography>)}
                </Box>
            )}
        </Box>
    );
};

type SessionListProps = { sessions: FarmSessionView[]; characters: CharacterNames; names?: ItemNames; floors?: readonly SessionVendorFloor[]; markers?: readonly BuildMarker[] };

/** Ended sessions, newest first. Realized and estimated figures sit in separate columns. */
export const SessionList = ({ sessions, characters, names, floors, markers }: SessionListProps) => {
    const ended = sessions.filter(session => session.state === FarmSessionState.ended);
    const samples = ended.some(session => session.source !== FarmSessionSource.manual)
        ? ended.filter(session => session.isSample)
        : [];

    return (
        <>
            <SessionTable sessions={samples.length > 0 ? ended.filter(session => !session.isSample) : ended} characters={characters} names={names} floors={floors} markers={markers} />
            {samples.length > 0 && <SessionTable sessions={samples} characters={characters} samples />}
        </>
    );
};

const importedSourceLabels = (text: FarmingText['sessionList']): Partial<Record<FarmSessionSource, string>> => ({
    [FarmSessionSource.addonTelemetry]: text.addon,
    [FarmSessionSource.lootAppraiserReloaded]: text.lootAppraiser,
});

const SessionIdentityCells = ({ session, characters }: { session: FarmSessionView; characters: CharacterNames }) => {
    const { common, sessionList: text } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const sourceLabel = importedSourceLabels(text)[session.source];
    const character = session.source === FarmSessionSource.lootAppraiserReloaded ? text.notLinked : characters.nameOf(session.characterId);
    return <>
        <TableCell component='th' scope='row'>
            {formatInstant(session.startedAt, common.unknown, locale)}
            {session.isSample && <Chip size='small' variant='outlined' label={text.sampleChip} sx={{ ml: 1 }} />}
            {sourceLabel && <Chip size='small' variant='outlined' label={sourceLabel} sx={{ ml: 1 }} />}
        </TableCell>
        <TableCell>{character}</TableCell>
    </>;
};

const realizedNetLabel = (session: FarmSessionView, unknown: string, locale?: string) =>
    session.source === FarmSessionSource.lootAppraiserReloaded && session.cash.length === 0
        ? unknown : formatSignedCopper(session.realizedNetCopper, false, locale);

const SessionRateMarkers = ({ session, markers }: { session: FarmSessionView; markers?: readonly BuildMarker[] }) => {
    if (session.isSample || !markers?.length || !session.endedAt) return null;
    if (session.realizedCopperPerHour == null && session.expectedCopperPerHour == null) return null;
    return <BuildMarkerNotes markers={markers} from={new Date(session.startedAt).getTime()} through={new Date(session.endedAt).getTime()} />;
};

const SessionTable = ({ sessions, characters, names, floors, markers, samples = false }: SessionListProps & { samples?: boolean }) => {
    const [expanded, setExpanded] = useState<string>();
    const { common, sessionList: text } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const titleId = samples ? 'sample-sessions-title' : 'sessions-title';

    return (
        <Paper variant='outlined' component='section' aria-labelledby={titleId} sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id={titleId} variant='h2' component='h2'>{samples ? text.sampleTitle : text.title}</Typography>
            {sessions.length === 0 ? <Typography color='text.secondary'>{text.noEnded}</Typography> : (
                <TableContainer>
                    <Table size='small' aria-label={samples ? text.sampleTable : text.table} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>{text.columns.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {sessions.map(session => {
                                const id = session.id.toString();
                                const isOpen = expanded === id;
                                return (
                                    <Fragment key={id}>
                                        <TableRow>
                                            <SessionIdentityCells session={session} characters={characters} />
                                            <TableCell>{session.routeName ?? text.noRoute}</TableCell>
                                            <TableCell>{formatDuration(session.activeSeconds, common.unknown)}</TableCell>
                                            <TableCell>{realizedNetLabel(session, common.unknown, locale)}</TableCell>
                                            <TableCell>
                                                {formatOptionalCopper(session.provisionalLootCopper, common.unknown, locale)}
                                                {session.unpricedLootLines > 0 && <Chip size='small' color='warning' variant='outlined' label={fillTemplate(text.unpriced, { count: session.unpricedLootLines })} sx={{ ml: 1 }} />}
                                            </TableCell>
                                            <TableCell>{formatRate(session.realizedCopperPerHour, common.unknown, locale)}</TableCell>
                                            <TableCell>
                                                {formatRate(session.expectedCopperPerHour, common.unknown, locale)}
                                                <SessionRateMarkers session={session} markers={markers} />
                                            </TableCell>
                                            <TableCell><Button size='small' aria-expanded={isOpen} onClick={() => setExpanded(isOpen ? undefined : id)}>{isOpen ? text.hide : text.details}</Button></TableCell>
                                        </TableRow>
                                        {isOpen && (
                                            <TableRow>
                                                <TableCell colSpan={text.columns.length}><SessionDetail session={session} names={names} minimum={floors?.find(floor => floor.sessionId.toString() === id)?.minimum} /></TableCell>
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
                {text.expectedNote}
            </Typography>
        </Paper>
    );
};
