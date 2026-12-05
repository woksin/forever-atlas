// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { Alert, Box, Button, Chip, Link, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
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
import { RestockProfileEditor, type RestockItemOption } from './Profile/RestockProfileEditor';
import { RestockInWorkspace, RestockOverview } from './Shortfall/Shortfall';

type RestockCharacter = RestockOverview['characters'][number];
type RestockLine = RestockCharacter['lines'][number];
type RestockSection = RestockCharacter['bags'];

const quantity = (value: number | null | undefined) => value === null || value === undefined ? 'Unknown' : value.toLocaleString('en-US');

const SectionState = ({ label, section }: { label: string; section: RestockSection }) => (
    <Box sx={{ display: 'flex', gap: 0.5, alignItems: 'center', flexWrap: 'wrap' }}>
        <Typography variant='body2'>{label}: {observedLabel(section.observedAt ?? undefined)}</Typography>
        <KnowledgeChip knowledge={section.knowledge} />
        <CompletenessChip completeness={section.completeness ?? undefined} />
    </Box>
);

const StateChip = ({ line }: { line: RestockLine }) =>
    line.state === 'met' ? <Chip size='small' color='success' label='At target' />
        : line.state === 'short' ? <Chip size='small' color='warning' label={`Short by ${quantity(line.shortfall)}`} />
            : <Chip size='small' variant='outlined' label='Unknown' />;

const ShortfallTable = ({ character, names }: { character: RestockCharacter; names: ItemNames }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label={`Restock targets of ${character.characterName}`}>
            <TableHead>
                <TableRow>
                    {['Item', 'Item ID', 'Target', 'In bags', 'In bank', 'Observed (bags + bank)', 'Shortfall', 'Note'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {character.lines.map(line => (
                    <TableRow key={line.itemId}>
                        <TableCell><ItemLabel itemId={line.itemId} names={names} fallback={line.itemName} /></TableCell>
                        <TableCell>{line.itemId}</TableCell>
                        <TableCell>{line.targetQuantity.toLocaleString('en-US')}</TableCell>
                        <TableCell>{quantity(line.bagQuantity)}</TableCell>
                        <TableCell>{quantity(line.bankQuantity)}</TableCell>
                        <TableCell>{quantity(line.observedQuantity)}</TableCell>
                        <TableCell><StateChip line={line} /></TableCell>
                        <TableCell>{line.note || '—'}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);

const CharacterShortfall = ({ character, names }: { character: RestockCharacter; names: ItemNames }) => (
    <Panel title={character.characterName} aside={character.isDemo ? <Chip size='small' color='warning' label='Demo data' /> : undefined}>
        <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
            <SectionState label='Bags' section={character.bags} />
            <SectionState label='Bank' section={character.bank} />
        </Box>
        {character.isStale && <Alert severity='warning' variant='outlined'>An observation is more than 7 days old. The quantities and shortfalls are as of that observation, not now.</Alert>}
        {character.unknownCount > 0 && (
            <Alert severity='info' variant='outlined'>
                {character.unknownCount} {character.unknownCount === 1 ? 'shortfall is' : 'shortfalls are'} unknown: bags and bank must both have a complete observation. An unobserved location is unknown, not empty.
            </Alert>
        )}
        {character.nextRaidAt && character.shortCount > 0 && (
            <Alert severity='warning' variant='outlined'>
                Below target before {character.nextRaidName ?? 'the next raid'} ({new Date(character.nextRaidAt).toLocaleString()}).
            </Alert>
        )}
        <ShortfallTable character={character} names={names} />
    </Panel>
);

/** One row per item across the shown characters. Only known shortfalls enter the list. */
const shoppingLines = (characters: readonly RestockCharacter[], names: ItemNames): ShoppingExportLine[] => {
    const lines = new Map<number, ShoppingExportLine>();
    for (const line of characters.flatMap(character => character.lines)) {
        if (!line.shortfall || line.shortfall <= 0) continue;
        const current = lines.get(line.itemId);
        lines.set(line.itemId, current
            ? { ...current, quantity: current.quantity + line.shortfall }
            : { itemId: line.itemId, name: itemName(line.itemId, names, line.itemName), quantity: line.shortfall, source: 'restock' });
    }
    return [...lines.values()].sort((a, b) => a.itemId - b.itemId);
};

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
 * Atlas ships no item list: targets are picked from the observed catalog, the observed inventory or entered by item ID.
 */
export const RestockSection = ({ workspaceId, names, observedItems, characters, characterId }: RestockSectionProps) => {
    const [result] = RestockInWorkspace.use({ workspaceId });
    const [showShopping, setShowShopping] = useState(false);
    const all = useMemo(() => result.data[0]?.characters ?? [], [result.data]);
    const shown = useMemo(() => all.filter(character => !characterId || character.characterId.toString() === characterId), [all, characterId]);
    const lines = useMemo(() => shoppingLines(shown, names), [shown, names]);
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
                Set how many of an item a character should hold: reagents, ammunition, food, potions or anything else. Atlas compares the target with the last observed bags and bank. It ships no list of items; you choose them.
            </Typography>
            <RestockProfileEditor workspaceId={workspaceId} characters={characters} profiles={all} options={options} names={names} initialCharacterId={characterId} />
            <TargetsDownload workspaceId={workspaceId} initialCharacterId={characterId} />
            {shown.length === 0
                ? <Typography color='text.secondary'>{all.length === 0 ? 'No restock targets yet.' : 'This character has no restock targets.'}</Typography>
                : shown.map(character => <CharacterShortfall key={character.characterId.toString()} character={character} names={names} />)}
            {shown.length > 0 && (
                <Panel title='Shopping list' aside={<Button size='small' variant='outlined' disabled={lines.length === 0} onClick={() => setShowShopping(value => !value)}>{showShopping ? 'Hide shopping list' : 'Add shortfall to shopping list'}</Button>}>
                    <Typography variant='body2' color='text.secondary'>
                        {lines.length === 0 ? 'No known shortfall to buy.' : `${lines.length} ${lines.length === 1 ? 'item' : 'items'} with a known shortfall.`}
                        {unknown > 0 ? ` ${unknown} unknown ${unknown === 1 ? 'shortfall is' : 'shortfalls are'} left out; nothing is guessed.` : ''}
                        {' '}To send the shortfall to the addon, tick “Add the selected character’s restock shortfall” in the <Link component={RouterLink} to={`/workshop?workspace=${workspaceId}`}>Workshop</Link> addon shopping-list export.
                    </Typography>
                    {showShopping && lines.length > 0 && (
                        <ShoppingListExport lines={lines} workspaceId={workspaceId} fileTag='restock'
                            caption='Item names are the observed catalog names where the item was observed, otherwise the names you entered. The list is the known restock shortfall of the characters shown, summed per item; it carries no prices and no character names. Nothing is bought for you.' />
                    )}
                </Panel>
            )}
        </QueryState>
    );
};
