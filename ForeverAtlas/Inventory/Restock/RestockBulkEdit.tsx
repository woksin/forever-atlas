// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Typography } from '@mui/material';
import { BulkCharacterSelect } from '../../Design/BulkEdit/BulkCharacterSelect';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkPreviewRow, BulkSelection, BulkStep, runBulkSteps } from '../../Design/BulkEdit/bulkEdit';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useGroupUndoToast } from '../../Workspaces/Changes/GroupUndoToast';
import { type ItemNames, itemName } from '../ItemCatalog/Listing/ItemLabel';
import { inventoryText } from '../inventoryText';
import { SaveRestockProfile } from './Profile/Profile';
import type { RestockOverview } from './Shortfall/Shortfall';

type RestockCharacter = RestockOverview['characters'][number];
type RestockLine = RestockCharacter['lines'][number];
type Action = 'copy' | 'move' | 'remove';
type Target = { itemId: number; itemName: string; targetQuantity: number; note?: string };

// SaveRestockProfile takes at most this many targets per character.
const maxTargets = 100;

/** The key of one target row: the profile's character and the item. */
export const restockRowKey = (characterId: { toString(): string }, itemId: number) => `${characterId.toString()}:${itemId}`;

const targetOf = (line: RestockLine): Target => ({ itemId: line.itemId, itemName: line.itemName, targetQuantity: line.targetQuantity, note: line.note ?? undefined });

interface RestockBulkEditProps {
    workspaceId: Guid;
    /** Every saved profile of the workspace, not only the shown ones: a save replaces the whole profile. */
    profiles: readonly RestockCharacter[];
    names: ItemNames;
    characters: CharacterNames;
    selection: BulkSelection;
}

/**
 * Bulk changes to the ticked restock targets: copy them to other characters, move them to one character, or
 * remove them. A profile is saved whole, so each changed character gets one existing "save profile" command with
 * its other targets untouched, and the whole step gets one Undo (ADR 0189, ADR 0202).
 */
export const RestockBulkEdit = ({ workspaceId, profiles, names, characters, selection }: RestockBulkEditProps) => {
    const { restockBulk: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const [save, setValues] = SaveRestockProfile.use();
    const undoToast = useGroupUndoToast(workspaceId);
    const [action, setAction] = useState<Action>();
    const [targets, setTargets] = useState<string[]>([]);

    const selected = profiles.flatMap(profile => profile.lines
        .filter(line => selection.has(restockRowKey(profile.characterId, line.itemId)))
        .map(line => ({ profile, line })));
    const linesOf = (characterId: string) => profiles.find(profile => profile.characterId.toString() === characterId)?.lines ?? [];
    const quantity = (line: { targetQuantity: number }) => format.fill(text.quantity, { count: line.targetQuantity });

    /** The profiles as they will be saved, by character, with the preview row of each ticked target. */
    const plan = () => {
        const next = new Map<string, Target[]>();
        // Resolved before anything is planned: an item ticked more than once cannot be copied or moved without one
        // target overwriting another, so none of its ticked targets is written, at the source or at a destination.
        const timesTicked = new Map<number, number>();
        for (const { line } of selected) timesTicked.set(line.itemId, (timesTicked.get(line.itemId) ?? 0) + 1);
        const profileOf = (characterId: string) => {
            if (!next.has(characterId)) next.set(characterId, linesOf(characterId).map(targetOf));
            return next.get(characterId)!;
        };
        const put = (characterId: string, target: Target) => {
            const lines = profileOf(characterId);
            const at = lines.findIndex(line => line.itemId === target.itemId);
            if (at >= 0) lines[at] = target;
            else if (lines.length >= maxTargets) return false;
            else lines.push(target);
            return true;
        };
        const rows = selected.map(({ profile, line }): BulkPreviewRow => {
            const from = profile.characterId.toString();
            const row = {
                key: restockRowKey(from, line.itemId),
                label: `${profile.characterName} · ${itemName(line.itemId, names, line.itemName)}`,
                before: quantity(line),
            };
            if (action === 'remove') {
                next.set(from, profileOf(from).filter(target => target.itemId !== line.itemId));
                return { ...row, after: text.removed };
            }
            if ((timesTicked.get(line.itemId) ?? 0) > 1) return { ...row, after: '', skip: text.sameItemTwice };
            const to = targets.filter(id => id !== from);
            if (targets.length === 0) return { ...row, after: '' };
            if (to.length === 0) return { ...row, after: '', skip: text.sameCharacter };
            const full = to.filter(id => !profileOf(id).some(target => target.itemId === line.itemId) && profileOf(id).length >= maxTargets);
            if (full.length > 0) return { ...row, after: '', skip: format.fill(text.profileFull, { name: characters.nameOf(full[0]), max: maxTargets }) };
            const after = to.map(id => {
                const existing = linesOf(id).find(target => target.itemId === line.itemId);
                put(id, targetOf(line));
                return format.fill(existing ? text.replaces : text.added, { name: characters.nameOf(id), quantity: quantity(line), earlier: existing ? quantity(existing) : '' });
            });
            if (action === 'move') next.set(from, profileOf(from).filter(target => target.itemId !== line.itemId));
            return { ...row, after: [...after, ...(action === 'move' ? [format.fill(text.removedFrom, { name: profile.characterName })] : [])].join(' · ') };
        });
        return { rows, next };
    };
    const { rows, next } = action ? plan() : { rows: [], next: new Map<string, Target[]>() };

    // Destinations are saved before the profiles that lose targets, so a refusal part-way never loses a target.
    const steps = (): BulkStep[] => {
        const sources = new Set(selected.map(({ profile }) => profile.characterId.toString()));
        return [...next]
            .filter(([characterId, lines]) => JSON.stringify(lines) !== JSON.stringify(linesOf(characterId).map(targetOf)))
            .sort(([a], [b]) => Number(sources.has(a)) - Number(sources.has(b)))
            .map(([characterId, lines]) => ({
                label: characters.nameOf(characterId),
                run: () => {
                    setValues({ workspaceId, characterIds: [Guid.parse(characterId)], items: lines });
                    return save.execute();
                },
            }));
    };
    const apply = async () => {
        const outcome = await runBulkSteps(steps(), text.failed);
        undoToast.expect(outcome.correlationIds);
        return outcome;
    };
    const close = (applied: boolean) => {
        setAction(undefined);
        if (applied) selection.clear();
    };
    const title = action === 'copy' ? text.copyTitle : action === 'move' ? text.moveTitle : text.removeTitle;

    return <>
        <BulkEditBar count={selected.length} onClear={selection.clear}>
            <Button size='small' variant='outlined' onClick={() => { setTargets([]); setAction('copy'); }}>{text.copy}</Button>
            <Button size='small' variant='outlined' onClick={() => { setTargets([]); setAction('move'); }}>{text.move}</Button>
            <Button size='small' variant='outlined' onClick={() => setAction('remove')}>{text.remove}</Button>
        </BulkEditBar>
        {action && (
            <BulkEditDialog title={title} rows={rows} undoable ready={action === 'remove' || targets.length > 0}
                onApply={apply} onClose={close}>
                {action !== 'remove' && <>
                    <Typography variant='body2' color='text.secondary'>{text.replaceHelp}</Typography>
                    <BulkCharacterSelect multiple={action === 'copy'} characters={characters} value={targets} onChange={setTargets} />
                </>}
            </BulkEditDialog>
        )}
        {undoToast.element}
    </>;
};
