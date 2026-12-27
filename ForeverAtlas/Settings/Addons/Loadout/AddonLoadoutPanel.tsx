// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { CharacterRole } from '../../../Characters/Roster/Roles/CharacterRole';
import { formatRelative } from '../../../Design/format';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { AddonLoadoutForWorkspace } from './Loadout';
import { SetAddonNotWanted } from './Marking/Marking';
import { loadoutMatrix } from './loadoutMatrix';
import { loadoutText } from './loadoutText';
import '../../../Agenda/agenda.css';

type Roster = readonly CharacterDirectoryEntry[];
type Matrix = ReturnType<typeof loadoutMatrix>;
type MarkAddon = (addon: string, notWanted: boolean) => Promise<void>;
const useLoadoutText = () => useTranslation(loadoutText);
type LoadoutText = ReturnType<typeof useLoadoutText>;

export const AddonLoadoutSection = ({ workspaceId, roster }: { workspaceId?: Guid; roster: Roster }) =>
    workspaceId ? <AddonLoadoutPanel key={workspaceId.toString()} workspaceId={workspaceId} roster={roster} /> : null;

const rosterFor = (workspaceId: Guid, roster: Roster) => roster
    .filter(character => character.workspaceId.toString() === workspaceId.toString() && !character.retiredAt)
    .map(character => ({ id: character.id.toString(), name: character.name, main: character.roles?.includes(CharacterRole.main) ?? false }));

const useMarkAddon = (workspaceId: Guid) => {
    const [command] = SetAddonNotWanted.use();
    const [saving, setSaving] = useState(false);
    const [failed, setFailed] = useState(false);
    const inFlight = useRef(false);
    const mark: MarkAddon = async (addon, notWanted) => {
        if (inFlight.current) return;
        inFlight.current = true;
        setSaving(true);
        setFailed(false);
        try {
            command.workspaceId = workspaceId;
            command.addon = addon;
            command.notWanted = notWanted;
            setFailed(!(await command.execute()).isSuccess);
        } catch {
            setFailed(true);
        } finally {
            inFlight.current = false;
            setSaving(false);
        }
    };
    return { failed, saving, mark };
};

const AddonLoadoutPanel = ({ workspaceId, roster }: { workspaceId: Guid; roster: Roster }) => {
    const text = useLoadoutText();
    const { locale } = useMessageFormat();
    const [query] = AddonLoadoutForWorkspace.use({ workspaceId });
    const { failed, saving, mark } = useMarkAddon(workspaceId);
    const stored = query.data[0];
    const matrix = useMemo(() => stored?.report && loadoutMatrix(stored.report, rosterFor(workspaceId, roster), stored.notWanted),
        [stored, workspaceId, roster]);

    return <section>
        <h3 className='agenda-heading agenda-heading--sub'>{text.title}</h3>
        <p>{text.caveat}</p>
        <QueryState isPerforming={query.isPerforming} isReady={query.isReady} hasData={query.hasData}
            isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} isEmpty={!matrix} emptyMessage={text.unscanned}>
            {failed && <p role='alert'>{text.updateFailed}</p>}
            {matrix && <LoadoutTable matrix={matrix} text={text} locale={locale} saving={saving} mark={mark} />}
        </QueryState>
    </section>;
};

interface LoadoutTableDisplay { text: LoadoutText; locale: string | undefined; saving: boolean; mark: MarkAddon }

const LoadoutTable = ({ matrix, text, locale, saving, mark }: LoadoutTableDisplay & { matrix: Matrix }) =>
    <NativeCardTable aria-label={text.title} layout='scroll'>
        <thead><tr>
            <th scope='col'>{text.addon}</th><th scope='col'>{text.version}</th>
            {matrix.characters.map(character => <th scope='col' key={character.id}>
                {character.name}{character.main && ` (${text.main})`}
                <div>{character.modifiedAt ? formatRelative(character.modifiedAt, undefined, locale) : text.listUnavailable}</div>
                {character.malformedLines > 0 && <div>{text.malformed} {character.malformedLines}</div>}
            </th>)}
            <th scope='col'>{text.preference}</th>
        </tr></thead>
        <tbody>
            {matrix.rows.length === 0 && <tr><td colSpan={matrix.characters.length + 3}>{text.noAddons}</td></tr>}
            {matrix.rows.map(row => <LoadoutRow key={row.name} row={row} text={text} locale={locale} saving={saving} mark={mark} />)}
        </tbody>
    </NativeCardTable>;

const LoadoutRow = ({ row, text, locale, saving, mark }: LoadoutTableDisplay & { row: Matrix['rows'][number] }) => {
    const label = row.notWanted ? text.clear : text.mark;
    return <tr>
        <th scope='row'>{row.name}</th>
        <td>{row.addon?.version ?? text.unknown}
            {row.addon?.tocModifiedAt && <div>{formatRelative(row.addon.tocModifiedAt, undefined, locale)}</div>}
        </td>
        {row.cells.map(cell => <td key={cell.characterId}>
            {text[cell.state]}
            {cell.missingFromAlt && <div>{text.missingFromAlt}</div>}
            {cell.unwantedOnAlt && <div>{text.unwantedOnAlt}</div>}
            {cell.adapterDisabled && <div>{text.adapterDisabled}</div>}
        </td>)}
        <td><Button type='button' disabled={saving} aria-pressed={row.notWanted} aria-label={`${label}: ${row.name}`}
            label={label} onClick={() => void mark(row.name, !row.notWanted)} /></td>
    </tr>;
};
