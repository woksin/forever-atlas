// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fragment, type ReactNode, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Chip, Message } from '@cratis/components/Display';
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
import { formatDuration, formatInstant, formatOptionalCopper, formatRate, formatSignedCopper, parseGoldToCopper } from '../../money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText, type FarmingText } from '../../farmingText';
import { CoinMovementPanel } from './CoinMovementPanel';
import { cashKindLabels, costCategoryLabels, saleChannelLabels, valueBasisLabels } from './labels';
import { FoldedSection } from '../../../Design/FoldedSection';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import { FarmingTable } from '../../FarmingTable';
import type { BuildMarker } from '../../../Accounts/Import/BuildMarkers/BuildMarkers';
import { BuildMarkerNotes } from '../../../Accounts/Import/BuildMarkers/BuildMarkerNotes';
import { SessionDeathSummary } from './SessionDeathSummary';
import { SourceYieldPanel } from './SourceYieldPanel';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { SellLootViewModel } from './SellLootViewModel';
import { SessionDetailViewModel } from './SessionDetailViewModel';
import './SessionList.css';

const SellLoot = withViewModel<SellLootViewModel, { session: FarmSessionView; line: FarmLootView }>(SellLootViewModel, ({ viewModel: runner, props: { session, line } }) => {
    const [sale] = RecordFarmLootSale.use();
    const { common, sessionList: text, labels } = useTranslation(farmingText);
    const unsold = line.quantity - line.soldQuantity;
    const [quantity, setQuantity] = useState(String(unsold));
    const [proceeds, setProceeds] = useState('');
    const [channel, setChannel] = useState<FarmSaleChannel>(FarmSaleChannel.auction);
    const quantityValue = /^\d{1,7}$/.test(quantity) ? Number(quantity) : 0;
    const copper = parseGoldToCopper(proceeds);
    const valid = quantityValue >= 1 && quantityValue <= unsold && copper !== undefined;

    const record = async () => {
        if (!valid) return;
        const done = await runner.recordSale(sale, session.id, line.itemId, quantityValue, copper!, channel, common.saveFailed);
        if (done) setProceeds('');
    };

    if (unsold <= 0) return <p className='session-list__secondary'>{text.allSold}</p>;
    return (
        <div className='session-list__row'>
            <LabeledTextInput label={text.sold} value={quantity} onChange={setQuantity} invalid={quantityValue < 1 || quantityValue > unsold} width='90px'
                inputMode='numeric' aria-label={fillTemplate(text.soldAria, { item: line.itemName })} />
            <LabeledTextInput label={text.proceeds} value={proceeds} onChange={setProceeds} invalid={!!proceeds && copper === undefined} width='150px' inputMode='decimal' />
            <LabeledDropdown label={text.soldVia} value={channel} onChange={setChannel} width='120px'
                options={Object.entries(saleChannelLabels(labels)).map(([value, label]) => ({ value: Number(value) as FarmSaleChannel, label }))} />
            <Button size='small' variant='outline' disabled={runner.busy || !valid} onClick={record}>{text.recordSale}</Button>
            {runner.error && <span className='session-list__error'>{runner.error}</span>}
        </div>
    );
});

const importedValuationNotes = (text: FarmingText['sessionList']): Partial<Record<FarmSessionSource, string>> => ({
    [FarmSessionSource.addonTelemetry]: text.addonNote,
    [FarmSessionSource.lootAppraiserReloaded]: text.lootAppraiserNote,
});

const SessionDetail = withViewModel<SessionDetailViewModel, { session: FarmSessionView; names?: ItemNames; minimum?: LootVendorMinimum }>(SessionDetailViewModel, ({ viewModel: runner, props: { session, names, minimum } }) => {
    const [reprice] = RepriceFarmSessionLoot.use();
    const { common, sessionList: text, labels } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;

    const repriceNow = () => runner.reprice(reprice, session.id, text.repriceFailed);

    const valuationNote = importedValuationNotes(text)[session.source];
    return (
        <div className='session-list__detail'>
            {!session.isSample && session.source !== FarmSessionSource.lootAppraiserReloaded && session.characterId && session.endedAt && (
                <SessionDeathSummary workspaceId={session.workspaceId.toString()} characterId={session.characterId.toString()}
                    startedAt={session.startedAt} endedAt={session.endedAt} />
            )}
            {valuationNote ? (
                <p className='session-list__secondary'>{valuationNote}</p>
            ) : (
                <div className='session-list__row'>
                    <p className='session-list__secondary'>
                        {fillTemplate(text.valued, { when: formatInstant(session.latestValuedAt, common.unknown, locale), table: session.priceTableVersion ?? text.unknownTable })}
                        {' '}{fillTemplate(text.valueAtEnd, { value: formatOptionalCopper(session.valuedAtEndCopper, common.unknown, locale) })}
                    </p>
                    <Button size='small' variant='outline' disabled={runner.busy} onClick={repriceNow}>{text.reprice}</Button>
                </div>
            )}
            {runner.error && <Message severity='error' text={runner.error} />}
            {minimum && session.loot.some(line => line.quantity > line.soldQuantity) && (
                <p className='session-list__text'>
                    {fillTemplate(text.vendorFloor, { value: formatOptionalCopper(minimum.totalCopper, common.unknown, locale) })} <LootVendorMinimumNote minimum={minimum} />
                </p>
            )}
            {session.loot.length === 0 ? <p className='session-list__secondary'>{text.noLoot}</p> : (
                <FarmingTable label={text.lootLabel} layout='cards'>
                    <thead>
                        <tr>{text.lootColumns.map(h => <th key={h} scope='col'>{h}</th>)}</tr>
                    </thead>
                    <tbody>
                        {session.loot.map(line => (
                            <tr key={line.itemId}>
                                <td>
                                    {session.source === FarmSessionSource.addonTelemetry ? <>
                                        <ItemLabel itemId={line.itemId} names={names} />
                                        <WhereToGetIt workspaceId={session.workspaceId} itemId={line.itemId} />
                                    </> : line.itemName}
                                </td>
                                <td>{line.quantity}</td>
                                <td>{line.soldQuantity}</td>
                                <td>{formatOptionalCopper(line.unitEstimateCopper, common.unknown, locale)}</td>
                                <td>{formatOptionalCopper(line.unsoldEstimateCopper, common.unknown, locale)}</td>
                                <td><Chip className={line.basis === LootValueBasis.unknown ? 'session-list__chip session-list__chip--warning' : 'session-list__chip'} label={valueBasisLabels(labels)[line.basis]} /></td>
                                <td><SellLoot session={session} line={line} /></td>
                            </tr>
                        ))}
                    </tbody>
                </FarmingTable>
            )}
            {session.source === FarmSessionSource.addonTelemetry && <SourceYieldPanel session={session} />}
            {session.coinMovement && <CoinMovementPanel movement={session.coinMovement} />}
            {session.cash.length > 0 && (
                <FarmingTable label={text.cashLabel} layout='cards'>
                    <thead>
                        <tr>{text.cashColumns.map(h => <th key={h} scope='col'>{h}</th>)}</tr>
                    </thead>
                    <tbody>
                        {session.cash.map((cash, index) => (
                            <tr key={index}>
                                <td>{formatInstant(cash.at, common.unknown, locale)}</td>
                                <td>{cashKindLabels(labels)[cash.kind]}</td>
                                <td>
                                    {cash.kind === FarmCashKind.cost && cash.costCategory !== undefined && cash.costCategory !== null ? costCategoryLabels(labels)[cash.costCategory] : ''}
                                    {cash.kind === FarmCashKind.sale && cash.channel !== undefined && cash.channel !== null ? fillTemplate(text.saleDetail, { quantity: cash.quantity ?? '', item: session.loot.find(line => line.itemId === cash.itemId)?.itemName ?? text.itemFallback, channel: saleChannelLabels(labels)[cash.channel] }) : ''}
                                    {cash.description ? ` ${cash.description}` : ''}
                                </td>
                                <td>{formatSignedCopper(cash.kind === FarmCashKind.cost ? -cash.amount : cash.amount, true, locale)}</td>
                            </tr>
                        ))}
                    </tbody>
                </FarmingTable>
            )}
            {session.notes.length > 0 && (
                <ul className='session-list__notes'>
                    {session.notes.map((note, index) => <li key={index}>{formatInstant(note.at, common.unknown, locale)}: {note.text}</li>)}
                </ul>
            )}
        </div>
    );
});

type SessionListProps = { sessions: FarmSessionView[]; characters: CharacterNames; names?: ItemNames; floors?: readonly SessionVendorFloor[]; markers?: readonly BuildMarker[] };

/** Ended sessions, newest first. Realized and estimated figures sit in separate columns. */
export const SessionList = ({ sessions, characters, names, floors, markers, actions }: SessionListProps & { actions?: ReactNode }) => {
    const ended = sessions.filter(session => session.state === FarmSessionState.ended);
    const samples = ended.some(session => session.source !== FarmSessionSource.manual)
        ? ended.filter(session => session.isSample)
        : [];

    return (
        <>
            <SessionTable sessions={samples.length > 0 ? ended.filter(session => !session.isSample) : ended} characters={characters} names={names} floors={floors} markers={markers} actions={actions} />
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
        <th scope='row'>
            {formatInstant(session.startedAt, common.unknown, locale)}
            {session.isSample && <Chip className='session-list__chip session-list__chip--inline' label={text.sampleChip} />}
            {sourceLabel && <Chip className='session-list__chip session-list__chip--inline' label={sourceLabel} />}
        </th>
        <td>{character}</td>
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

const SessionTable = ({ sessions, characters, names, floors, markers, samples = false, actions }: SessionListProps & { samples?: boolean; actions?: ReactNode }) => {
    const [choice, setChoice] = useState<boolean>();
    const rows = useRowWindow(sessions, 5);
    const [expanded, setExpanded] = useState<string>();
    const { common, sessionList: text } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const titleId = samples ? 'sample-sessions-title' : 'sessions-title';

    return (
        <FoldedSection titleId={titleId} title={samples ? text.sampleTitle : text.title} level='h2' hasData={!samples}
            choice={choice} onChoose={setChoice}>
            {sessions.length === 0 ? <p className='session-list__secondary'>{text.noEnded}</p> : (
                <>
                    <FarmingTable label={samples ? text.sampleTable : text.table} layout='brief' className='session-list__table'>
                        <thead>
                            <tr>{text.columns.map(h => <th key={h} scope='col'>{h}</th>)}</tr>
                        </thead>
                        <tbody>
                            {rows.shown.map(session => {
                                const id = session.id.toString();
                                const isOpen = expanded === id;
                                return (
                                    <Fragment key={id}>
                                        <tr>
                                            <SessionIdentityCells session={session} characters={characters} />
                                            <td className='session-list__desktop'>{session.routeName ?? text.noRoute}</td>
                                            <td>{formatDuration(session.activeSeconds, common.unknown)}</td>
                                            <td>{realizedNetLabel(session, common.unknown, locale)}</td>
                                            <td>
                                                {formatOptionalCopper(session.provisionalLootCopper, common.unknown, locale)}
                                                {session.unpricedLootLines > 0 && <Chip className='session-list__chip session-list__chip--warning session-list__chip--inline' label={fillTemplate(text.unpriced, { count: session.unpricedLootLines })} />}
                                            </td>
                                            <td>{formatRate(session.realizedCopperPerHour, common.unknown, locale)}</td>
                                            <td>
                                                {formatRate(session.expectedCopperPerHour, common.unknown, locale)}
                                                <div className='session-list__desktop'><SessionRateMarkers session={session} markers={markers} /></div>
                                            </td>
                                            <td className='native-card-table__action'><Button size='small' variant='ghost' aria-expanded={isOpen} onClick={() => setExpanded(isOpen ? undefined : id)}>{isOpen ? text.hide : text.details}</Button></td>
                                        </tr>
                                        {isOpen && <tr className='session-list__expanded'>
                                            <td colSpan={text.columns.length}>
                                                <div className='session-list__mobile'>
                                                    <p className='session-list__caption'>{text.columns[2]}: {session.routeName ?? text.noRoute}</p>
                                                    <SessionRateMarkers session={session} markers={markers} />
                                                </div>
                                                <SessionDetail session={session} names={names} minimum={floors?.find(floor => floor.sessionId.toString() === id)?.minimum} />
                                            </td>
                                        </tr>}
                                    </Fragment>
                                );
                            })}
                        </tbody>
                    </FarmingTable>
                    <RowWindowFooter rows={rows} />
                </>
            )}
            <span className='session-list__caption'>
                {text.expectedNote}
            </span>
            {actions}
        </FoldedSection>
    );
};
