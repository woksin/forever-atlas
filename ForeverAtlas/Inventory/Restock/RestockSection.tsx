// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { useRevealLinkedRow } from '../../Design/useRevealLinkedRow';
import { useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Checkbox, Chip, Link, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { TargetsDownload } from '../../Addon/Targets/TargetsDownload';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { KnowledgeChip, Panel, observedLabel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import { ShoppingListExport } from '../../Workshop/Production/Plan/ShoppingListExport';
import type { ShoppingExportLine } from '../../Workshop/Production/Plan/ShoppingExportLine';
import { ItemLabel, type ItemNames, itemName } from '../ItemCatalog/Listing/ItemLabel';
import { type BulkSelection, useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { isAuthoredRestockTarget, RestockBulkEdit, restockRowKey } from './RestockBulkEdit';
import { RestockProfileEditor, type RestockItemOption } from './Profile/RestockProfileEditor';
import { ConsumableGroupsPanel } from './Substitutions/ConsumableGroupsPanel';
import { confirmedReplacement, SubstitutionNeeds, type ReplacementChoices } from './Substitutions/SubstitutionNeeds';
import { substitutionsText } from './Substitutions/substitutionsText';
import { RestockTemplatesPanel } from './Templates/RestockTemplatesPanel';
import { RestockInWorkspace, RestockOverview } from './Shortfall/Shortfall';
import { inventoryText } from '../inventoryText';
import { storageText } from '../Storage/Advising/storageText';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { CardTable } from '../../Design/CardTable';
import { panelPadding } from '../../Design/responsive';
import { formatRange } from '../../Design/evidence';
import { combatLogText } from '../../Progression/CombatLogs/combatLogText';
import { EntityCardTrigger } from '../../Layout/Cards/EntityCard';

type RestockCharacter = RestockOverview['characters'][number];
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
    <Box sx={{ display: 'flex', gap: 0.5, alignItems: 'center', flexWrap: 'wrap' }}>
        <Typography variant='body2'>{format.fill(text.sectionState, { label, observed: observedLabel(section.observedAt ?? undefined, format.locale) })}</Typography>
        <KnowledgeChip knowledge={section.knowledge} />
        <CompletenessChip completeness={section.completeness ?? undefined} />
    </Box>
    );
};

const StateChip = ({ line }: { line: RestockLine }) => {
    const { restock: text, common } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const quantity = useQuantity();
    return line.state === 'met' ? <Chip size='small' color='success' label={text.atTarget} />
        : line.state === 'short' ? <Chip size='small' color='warning' label={format.fill(text.shortBy, { count: quantity(line.shortfall) })} />
            : <Chip size='small' variant='outlined' label={common.unknown} />;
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
            <Typography variant='body2' color='text.secondary'>
                {format.fill(text.sampleCount, { count: estimate.sampleCount })}
                {estimate.excludedCount > 0 && ` · ${format.fill(text.excludedCount, { count: estimate.excludedCount })}`}
            </Typography>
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
            {sample && <Typography variant='body2' color='text.secondary'>
                {format.fill(text.measured, { count: sample.count, date: format.instant(sample.measuredAt), instance: sample.instance })}
            </Typography>}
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
    return <Typography variant='body2' color='text.secondary'>{label}</Typography>;
};

const ShortfallTable = ({ character, names, selection }: { character: RestockCharacter; names: ItemNames; selection: BulkSelection }) => {
    const [params] = useSearchParams();
    const itemId = params.get('character') === character.characterId.toString() ? params.get('itemId') : null;
    const reveal = useRevealLinkedRow();
    const { restock: text, restockBulk: bulk, common } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const quantity = useQuantity();
    const grouped = new Set(character.substitutions?.flatMap(need => need.group.itemIds));
    const lines = character.lines.filter(line => !grouped.has(line.itemId));
    if (lines.length === 0 && grouped.size > 0) return null;
    return (
    <TableContainer component={Paper} variant='outlined'>
        <CardTable size='small' aria-label={format.fill(text.aria, { name: character.characterName })}>
            <TableHead>
                <TableRow>
                    <TableCell padding='checkbox' aria-label={bulk.selectColumn} />
                    {text.headings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {lines.map(line => {
                    const linked = String(line.itemId) === itemId;
                    return <TableRow key={line.itemId} selected={linked} tabIndex={linked ? -1 : undefined} ref={linked ? reveal : undefined}>
                        {/* The tick selects the player's saved target; the observed quantities on the row are never edited. */}
                        <TableCell padding='checkbox'>
                            {isAuthoredRestockTarget(line) && <Checkbox size='small' checked={selection.has(restockRowKey(character.characterId, line.itemId))}
                                onChange={() => selection.toggle(restockRowKey(character.characterId, line.itemId))}
                                slotProps={{ input: { 'aria-label': format.fill(bulk.select, { item: itemName(line.itemId, names, line.itemName), name: character.characterName }) } }} />}
                        </TableCell>
                        <TableCell component='th' scope='row'><ItemLabel itemId={line.itemId} names={names} fallback={line.itemName} /><EntityCardTrigger entity={{ kind: 'item', id: String(line.itemId) }} name={itemName(line.itemId, names, line.itemName)} /></TableCell>
                        <TableCell>{line.itemId}</TableCell>
                        <TableCell>
                            {quantity(line.targetQuantity)}
                            <StockLifetime days={line.consumption?.targetDays} />
                        </TableCell>
                        <TableCell><Consumption line={line} /></TableCell>
                        <TableCell>{quantity(line.bagQuantity)}</TableCell>
                        <TableCell>{quantity(line.bankQuantity)}</TableCell>
                        <TableCell>{quantity(line.observedQuantity)}</TableCell>
                        <TableCell>
                            <StateChip line={line} />
                            <StockLifetime days={line.consumption?.observedDays} observed />
                        </TableCell>
                        <TableCell>{line.note || common.dash}</TableCell>
                    </TableRow>;
                })}
            </TableBody>
        </CardTable>
    </TableContainer>
    );
};

const CharacterShortfall = ({ workspaceId, character, names, selection, choices, onChoice }: {
    workspaceId: Guid; character: RestockCharacter; names: ItemNames; selection: BulkSelection;
    choices: ReplacementChoices; onChoice: (key: string, item?: number) => void;
}) => {
    const { restock: text, tabs } = useTranslation(inventoryText);
    const { space } = useTranslation(storageText);
    const format = useMessageFormat();
    const quantity = useQuantity();
    const room = character.bagRoom;
    return (
    <Panel title={character.characterName} aside={character.isDemo ? <Chip size='small' color='warning' label={text.demoData} /> : undefined}>
        <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
            <SectionState label={tabs.bags} section={character.bags} />
            <SectionState label={tabs.bank} section={character.bank} />
        </Box>
        {room && <Typography variant='caption' color='text.secondary'>
            {format.fill(space.generalFree, { free: quantity(room.generalFree) })} · {format.fill(space.specialtyFree, { free: quantity(room.specialtyFree) })} · {observedLabel(room.observedAt, format.locale)}
        </Typography>}
        {character.isStale && <Alert severity='warning' variant='outlined'>{text.stale}</Alert>}
        {character.unknownCount > 0 && (
            <Alert severity='info' variant='outlined'>
                {format.fill(character.unknownCount === 1 ? text.unknownOne : text.unknownOther, { count: character.unknownCount })}
            </Alert>
        )}
        {character.nextRaidAt && character.shortCount > 0 && (
            <Alert severity='warning' variant='outlined'>
                {format.fill(text.belowTarget, { raid: character.nextRaidName ?? text.nextRaid, time: format.dateTime(character.nextRaidAt) })}
            </Alert>
        )}
        <ShortfallTable character={character} names={names} selection={selection} />
        {!!character.substitutions?.length && <SubstitutionNeeds workspaceId={workspaceId} characterId={character.characterId}
            needs={character.substitutions} names={names} choices={choices} onChoice={onChoice} />}
    </Panel>
    );
};

/** One row per item across the shown characters. Only known shortfalls enter the list. */
const shoppingLines = (characters: readonly RestockCharacter[], names: ItemNames, choices: CharacterChoices): ShoppingExportLine[] => {
    const lines = new Map<number, ShoppingExportLine>();
    const add = (itemId: number, quantity: number, name?: string) => {
        const current = lines.get(itemId);
        lines.set(itemId, current ? { ...current, quantity: current.quantity + quantity }
            : { itemId, name: itemName(itemId, names, name), quantity, source: 'restock' });
    };
    for (const character of characters) {
        const grouped = new Set(character.substitutions?.flatMap(need => need.group.itemIds));
        for (const line of character.lines) {
            if (line.shortfall && line.shortfall > 0 && !grouped.has(line.itemId)) add(line.itemId, line.shortfall, line.itemName);
        }
        for (const need of character.substitutions ?? []) {
            const confirmed = confirmedReplacement(need, choices[character.characterId.toString()] ?? {});
            if (confirmed) add(confirmed.itemId, confirmed.quantity);
        }
    }
    return [...lines.values()].sort((a, b) => a.itemId - b.itemId);
};

type CharacterChoices = Readonly<Record<string, ReplacementChoices>>;

export interface RestockSectionProps {
    workspaceId: Guid;
    names: ItemNames;
    /** Items already observed in the workspace inventory, offered next to the observed item catalog. */
    observedItems: readonly RestockItemOption[];
    characters: CharacterNames;
    /** The page's character filter, when one is active. */
    characterId?: string;
}

/**
 * Restock targets per character against the last bag and bank observation (ADR 0125).
 * Atlas ships no item list: targets are picked from observed items or resolved from a catalog match.
 */
export const RestockSection = (props: RestockSectionProps) => <WorkspaceRestock key={props.workspaceId.toString()} {...props} />;

const WorkspaceRestock = ({ workspaceId, names, observedItems, characters, characterId }: RestockSectionProps) => {
    const { restock: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const substitutions = useTranslation(substitutionsText);
    const [result] = RestockInWorkspace.use({ workspaceId });
    const [showShopping, setShowShopping] = useState(false);
    const selection = useBulkSelection();
    const [choices, setChoices] = useState<CharacterChoices>({});
    const choose = (character: Guid, key: string, item?: number) => setChoices(previous => {
        const id = character.toString();
        const next = { ...previous[id] };
        if (item === undefined) delete next[key];
        else next[key] = item;
        return { ...previous, [id]: next };
    });
    const all = useMemo(() => result.data[0]?.characters ?? [], [result.data]);
    const shown = useMemo(() => all.filter(character => !characterId || character.characterId.toString() === characterId), [all, characterId]);
    const lines = useMemo(() => shoppingLines(shown, names, choices), [shown, names, choices]);
    const pending = shown.some(character => (character.substitutions ?? []).some(need => need.shortfall != null && need.shortfall > 0 &&
        !confirmedReplacement(need, choices[character.characterId.toString()] ?? {})));
    const unknown = shown.reduce((sum, character) => sum + character.unknownCount, 0);
    const options = useMemo(() => {
        const merged = new Map<number, RestockItemOption>();
        for (const item of observedItems) merged.set(item.itemId, item);
        for (const [itemId, entry] of names) merged.set(itemId, { itemId, name: entry.name });
        return [...merged.values()].sort((a, b) => a.itemId - b.itemId);
    }, [observedItems, names]);

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            <Typography variant='body2' color='text.secondary'>
                {text.intro}
            </Typography>
            <Typography variant='body2' color='text.secondary'>{text.consumptionHint}</Typography>
            <RestockProfileEditor workspaceId={workspaceId} characters={characters} options={options} names={names} initialCharacterId={characterId} />
            <RestockTemplatesPanel key={workspaceId.toString()} workspaceId={workspaceId} characters={characters} />
            <ConsumableGroupsPanel workspaceId={workspaceId} names={names} />
            <TargetsDownload workspaceId={workspaceId} initialCharacterId={characterId} />
            <RestockBulkEdit workspaceId={workspaceId} profiles={all} visibleProfiles={shown} names={names} characters={characters} selection={selection} />
            {shown.length === 0
                ? <Typography color='text.secondary'>{all.length === 0 ? text.noneYet : text.noneForCharacter}</Typography>
                : shown.map(character => <CharacterShortfall key={character.characterId.toString()} workspaceId={workspaceId} character={character}
                    names={names} selection={selection} choices={choices[character.characterId.toString()] ?? {}}
                    onChoice={(key, item) => choose(character.characterId, key, item)} />)}
            {shown.length > 0 && (
                <Panel title={text.shoppingTitle} aside={<Button size='small' variant='outlined' disabled={lines.length === 0} onClick={() => setShowShopping(value => !value)}>{showShopping ? text.hideShopping : text.addShopping}</Button>}>
                    <Typography variant='body2' color='text.secondary'>
                        {lines.length === 0 ? (pending ? null : text.noShortfall) : format.fill(lines.length === 1 ? text.shortfallItemsOne : text.shortfallItemsOther, { count: lines.length })}
                        {pending && ` ${substitutions.notIncluded}`}
                        {unknown > 0 ? format.fill(unknown === 1 ? text.leftOutOne : text.leftOutOther, { count: unknown }) : ''}
                        {' '}{format.parts(text.sendHint, { workshop: <Link component={RouterLink} to={`/workshop?workspace=${workspaceId}`}>{text.workshop}</Link> })}
                    </Typography>
                    {showShopping && lines.length > 0 && (
                        <ShoppingListExport lines={lines} workspaceId={workspaceId} fileTag='restock'
                            caption={text.caption} />
                    )}
                </Panel>
            )}
        </QueryState>
    );
};
