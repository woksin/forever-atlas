// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Checkbox } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { KnowledgeChip, Panel, observedLabel } from '../../Design/Planning';
import type { BulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { formatRange } from '../../Design/evidence';
import { useRevealLinkedRow } from '../../Design/useRevealLinkedRow';
import { EntityCardTrigger } from '../../Layout/Cards/EntityCard';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { combatLogText } from '../../Progression/CombatLogs/combatLogText';
import { ItemLabel, type ItemNames, itemName } from '../ItemCatalog/Listing/ItemLabel';
import { inventoryText } from '../inventoryText';
import { storageText } from '../Storage/Advising/storageText';
import { isAuthoredRestockTarget, restockRowKey } from './RestockBulkEdit';
import { orderShortfallLines } from './orderShortfallLines';
import type { RestockOverview } from './Shortfall/Shortfall';
import { SubstitutionNeeds, type ReplacementChoices } from './Substitutions/SubstitutionNeeds';
import './CharacterShortfall.css';

export type RestockCharacter = RestockOverview['characters'][number];
type RestockLine = RestockCharacter['lines'][number];
type RestockSection = RestockCharacter['bags'];

/** Whole numbers in the active locale; a quantity that was not observed is unknown. */
const useQuantity = () => {
    const { common } = useTranslation(inventoryText);
    const { locale } = useMessageFormat();
    return (value: number | null | undefined) => value === null || value === undefined ? common.unknown : value.toLocaleString(locale ?? 'en-US');
};

const SectionState = ({ label, section }: { label: string; section: RestockSection }) => {
    const { restock: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    return (
    <div className='inventory-row inventory-row--tight'>
        <p className='inventory-body'>{format.fill(text.sectionState, { label, observed: observedLabel(section.observedAt ?? undefined, format.locale) })}</p>
        <KnowledgeChip knowledge={section.knowledge} />
        <CompletenessChip completeness={section.completeness ?? undefined} />
    </div>
    );
};

const StateChip = ({ line }: { line: RestockLine }) => {
    const { restock: text, common } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const quantity = useQuantity();
    return line.state === 'met' ? <Tag severity='success' value={text.atTarget} />
        : line.state === 'short' ? <Tag severity='warn' value={format.fill(text.shortBy, { count: quantity(line.shortfall) })} />
            : <Tag severity='secondary' value={common.unknown} />;
};

const ConsumptionEstimate = ({ estimate }: { estimate: RestockLine['consumption'] }) => {
    const { restock: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    if (!estimate) return text.notEnoughSamples;
    const label = estimate.minimumPerWeek == null || estimate.maximumPerWeek == null ? text.notEnoughSamples
        : format.fill(text.perWeek, { range: formatRange(format.number(estimate.minimumPerWeek, 1), format.number(estimate.maximumPerWeek, 1), format.locale) });
    return (
        <>
            {label}
            <p className='inventory-body inventory-secondary'>
                {format.fill(text.sampleCount, { count: estimate.sampleCount })}
                {estimate.excludedCount > 0 && ` · ${format.fill(text.excludedCount, { count: estimate.excludedCount })}`}
            </p>
        </>
    );
};

const Consumption = ({ line }: { line: RestockLine }) => {
    const text = useTranslation(combatLogText);
    const format = useMessageFormat();
    const sample = line.measuredUse;
    return (
        <>
            <ConsumptionEstimate estimate={line.consumption} />
            {sample && <p className='inventory-body inventory-secondary'>
                {format.fill(text.measured, { count: sample.count, date: format.instant(sample.measuredAt), instance: sample.instance })}
            </p>}
        </>
    );
};

const StockLifetime = ({ days, observed = false }: {
    days: NonNullable<RestockLine['consumption']>['targetDays'] | undefined;
    observed?: boolean;
}) => {
    const { restock: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    if (!days) return null;
    const label = days.maximum > 0 && days.maximum < 1 ? (observed ? text.observedUnderOneDay : text.targetUnderOneDay)
        : format.fill(observed ? text.observedLifetime : text.targetLifetime, { range: formatRange(String(Math.floor(days.minimum)), String(Math.ceil(days.maximum)), format.locale) });
    return <p className='inventory-body inventory-secondary'>{label}</p>;
};

interface ShortfallTableProps {
    character: RestockCharacter;
    names: ItemNames;
    selection: BulkSelection;
    linkedItemId: string | null;
    sectionChoices: Readonly<Record<string, boolean>>;
    onChooseSection: (section: string, open: boolean) => void;
}

const ShortfallTable = ({ character, names, selection, linkedItemId, sectionChoices, onChooseSection }: ShortfallTableProps) => {
    const reveal = useRevealLinkedRow();
    const { restock: text, restockBulk: bulk, common } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const quantity = useQuantity();
    const grouped = new Set(character.substitutions?.flatMap(need => need.group.itemIds));
    const lines = orderShortfallLines(character.lines.filter(line => !grouped.has(line.itemId)));
    if (lines.length === 0 && grouped.size > 0) return null;
    return (
        <NativeCardTable layout='brief' className='restock-shortfall-table' regionClassName='inventory-table-region' aria-label={format.fill(text.aria, { name: character.characterName })}>
            <thead>
                <tr>
                    <th scope='col' aria-label={bulk.selectColumn} />
                    {text.headings.map(heading => <th scope='col' key={heading}>{heading}</th>)}
                </tr>
            </thead>
            <tbody>
                {lines.map(line => {
                    const key = restockRowKey(character.characterId, line.itemId);
                    const open = sectionChoices[key] ?? false;
                    const linked = String(line.itemId) === linkedItemId;
                    return <tr key={line.itemId} className='inventory-table__selectable' data-selected={linked ? 'true' : undefined} tabIndex={linked ? -1 : undefined} ref={linked ? reveal : undefined}>
                        {/* The tick selects the player's saved target; the observed quantities on the row are never edited. */}
                        <td>
                            {isAuthoredRestockTarget(line) && <Checkbox checked={selection.has(restockRowKey(character.characterId, line.itemId))}
                                onChange={() => selection.toggle(restockRowKey(character.characterId, line.itemId))}
                                aria-label={format.fill(bulk.select, { item: itemName(line.itemId, names, line.itemName), name: character.characterName })} />}
                        </td>
                        <th scope='row'><ItemLabel itemId={line.itemId} names={names} fallback={line.itemName} /><EntityCardTrigger entity={{ kind: 'item', id: String(line.itemId) }} name={itemName(line.itemId, names, line.itemName)} /></th>
                        <td className='restock-shortfall-table__details'>
                            <span className='restock-shortfall-table__desktop'>{line.itemId}</span>
                            <details className='restock-shortfall-table__mobile' open={open} onToggle={event => {
                                if (event.target === event.currentTarget && event.currentTarget.open !== open) onChooseSection(key, event.currentTarget.open);
                            }}>
                                <summary>{text.rowDetails}</summary>
                                <dl>
                                    <dt>{text.headings[2]}</dt><dd>{quantity(line.targetQuantity)}<StockLifetime days={line.consumption?.targetDays} /></dd>
                                    <dt>{text.headings[3]}</dt><dd><Consumption line={line} /></dd>
                                    <dt>{text.headings[4]}</dt><dd>{quantity(line.bagQuantity)}</dd>
                                    <dt>{text.headings[5]}</dt><dd>{quantity(line.bankQuantity)}</dd>
                                    <dt>{text.headings[6]}</dt><dd>{quantity(line.observedQuantity)}<StockLifetime days={line.consumption?.observedDays} observed /></dd>
                                    <dt>{text.headings[1]}</dt><dd>{line.itemId}</dd>
                                    <dt>{text.headings[8]}</dt><dd>{line.note || common.dash}</dd>
                                </dl>
                            </details>
                        </td>
                        <td className='restock-shortfall-table__desktop'>
                            {quantity(line.targetQuantity)}
                            <StockLifetime days={line.consumption?.targetDays} />
                        </td>
                        <td className='restock-shortfall-table__desktop'><Consumption line={line} /></td>
                        <td className='restock-shortfall-table__desktop'>{quantity(line.bagQuantity)}</td>
                        <td className='restock-shortfall-table__desktop'>{quantity(line.bankQuantity)}</td>
                        <td className='restock-shortfall-table__stock'>
                            <span className='restock-shortfall-table__desktop'>{quantity(line.observedQuantity)}</span>
                            <span className='restock-shortfall-table__mobile'>{format.fill(text.haveOverTarget, { have: quantity(line.observedQuantity), target: quantity(line.targetQuantity) })}</span>
                        </td>
                        <td className='restock-shortfall-table__state'>
                            <StateChip line={line} />
                            <div className='restock-shortfall-table__desktop'><StockLifetime days={line.consumption?.observedDays} observed /></div>
                        </td>
                        <td className='restock-shortfall-table__desktop'>{line.note || common.dash}</td>
                    </tr>;
                })}
            </tbody>
        </NativeCardTable>
    );
};

export const CharacterShortfall = ({ workspaceId, character, names, selection, choices, onChoice, linkedItemId, sectionChoices, onChooseSection }: ShortfallTableProps & {
    workspaceId: Guid; choices: ReplacementChoices; onChoice: (key: string, item?: number) => void;
}) => {
    const { restock: text, tabs } = useTranslation(inventoryText);
    const { space } = useTranslation(storageText);
    const format = useMessageFormat();
    const quantity = useQuantity();
    const room = character.bagRoom;
    return (
    <Panel title={character.characterName} aside={character.isDemo ? <Tag severity='warn' value={text.demoData} /> : undefined}>
        <div className='inventory-row inventory-row--wide'>
            <SectionState label={tabs.bags} section={character.bags} />
            <SectionState label={tabs.bank} section={character.bank} />
        </div>
        {room && <span className='inventory-caption inventory-caption--plain inventory-caption--block'>
            {format.fill(space.generalFree, { free: quantity(room.generalFree) })} · {format.fill(space.specialtyFree, { free: quantity(room.specialtyFree) })} · {observedLabel(room.observedAt, format.locale)}
        </span>}
        {character.isStale && <div role='alert'><Message severity='warn' text={text.stale} live={false} /></div>}
        {character.unknownCount > 0 && (
            <div role='alert'><Message severity='info' live={false}
                text={format.fill(character.unknownCount === 1 ? text.unknownOne : text.unknownOther, { count: character.unknownCount })} /></div>
        )}
        {character.nextRaidAt && character.shortCount > 0 && (
            <div role='alert'><Message severity='warn' live={false}
                text={format.fill(text.belowTarget, { raid: character.nextRaidName ?? text.nextRaid, time: format.dateTime(character.nextRaidAt) })} /></div>
        )}
        <ShortfallTable character={character} names={names} selection={selection} linkedItemId={linkedItemId}
            sectionChoices={sectionChoices} onChooseSection={onChooseSection} />
        {!!character.substitutions?.length && <SubstitutionNeeds workspaceId={workspaceId} characterId={character.characterId}
            needs={character.substitutions} linkedItemId={linkedItemId == null ? undefined : Number(linkedItemId)} names={names} choices={choices} onChoice={onChoice} />}
    </Panel>
    );
};

