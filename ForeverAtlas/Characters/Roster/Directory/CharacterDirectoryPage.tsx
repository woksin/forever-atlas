// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Checkbox } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { type CharacterDirectoryEntry, CharactersInWorkspace } from './Directory';
import type { CharacterRole } from '../Roles/CharacterRole';
import { Guid } from '@cratis/fundamentals';
import { useBreakpointDown } from '../../../Design/useMediaQuery';
import { BulkSelection, useBulkSelection } from '../../../Design/BulkEdit/bulkEdit';
import { CharacterRolesBulkEdit } from '../Roles/CharacterRolesBulkEdit';
import { CharacterRolesEditor } from '../Roles/CharacterRolesEditor';
import { characterRolesText } from '../Roles/characterRolesText';
import { roleOptions } from '../Roles/roleOptions';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { CharacterCaveats } from '../../../Design/CaveatChip';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative, isStale } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText } from '../../charactersText';
import './directory.css';

export interface CharacterDirectoryPageProps {
    workspaceId?: string;
}

const anyRole = -1;

const DirectoryRows = ({ rows, selection }: { rows: readonly CharacterDirectoryEntry[]; selection: BulkSelection }) => {
    const { directory: text } = useTranslation(charactersText);
    const roleText = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const navigate = useNavigate();
    const stacked = useBreakpointDown('sm');
    const labels = (roles: readonly CharacterRole[] | null | undefined) => roleOptions.flatMap(({ value, label }) =>
        roles?.includes(value) ? [roleText[label]] : []).join(' · ');

    const checkbox = (row: CharacterDirectoryEntry) => !row.retiredAt && <Checkbox checked={selection.has(row.id.toString())}
        aria-label={format.fill(roleText.bulkSelect, { name: row.name.toString() })}
        pt={{ root: { onClick: event => event.stopPropagation() } }} onChange={() => selection.toggle(row.id.toString())} />;

    return stacked ? (
        <ul aria-label={text.ariaLabel} className='directory-cards'>
            {rows.map(c => (
                <li key={c.id.toString()} className='directory-card' tabIndex={0} onClick={() => navigate(`/characters/${c.id}`)} onKeyDown={e => { if ((e.key === 'Enter' || e.key === ' ') && e.target === e.currentTarget) { e.preventDefault(); navigate(`/characters/${c.id}`); } }}>
                    <div className='directory-card__header'>
                        <span className='directory-card__name'>{c.name}</span>
                        {isStale(c.lastObservedAt) && <Tag severity='warn' value={text.stale} />}
                        <CharacterCaveats characterId={c.id.toString()} />
                    </div>
                    <span className='directory-card__text directory-card__text--secondary'>{c.level ?? text.unknown} · {c.class ?? text.unknown} · {c.faction ?? text.unknown}</span>
                    <span className='directory-card__caption'>{c.region} · {c.ruleset} · {formatRelative(c.lastObservedAt, undefined, format.locale)}</span>
                    {!!c.roles?.length && <span className='directory-card__caption'>{labels(c.roles)}</span>}
                    <div>{c.bankCompleteness === SectionCompleteness.unknown ? <Tag severity='secondary' value={`${text.bank}: ${text.unknown}`} /> : <Tag severity='success' value={`${text.bank}: ${text.known}`} />}</div>
                </li>
            ))}
        </ul>
    ) : (
        <NativeCardTable aria-label={text.ariaLabel} layout='scroll' density='compact' regionClassName='directory-table-region'>
            <thead>
                <tr>
                    <th scope='col' className='directory-table__select' />
                    {[text.name, roleText.title, text.class, text.level, text.faction, text.regionRuleset, text.lastObserved, text.bank, text.stale].map(h => <th scope='col' key={h}>{h}</th>)}
                </tr>
            </thead>
            <tbody>
                {rows.map(c => (
                    <tr key={c.id.toString()} className='directory-row' tabIndex={0} onClick={() => navigate(`/characters/${c.id}`)} onKeyDown={e => { if ((e.key === 'Enter' || e.key === ' ') && e.target === e.currentTarget) { e.preventDefault(); navigate(`/characters/${c.id}`); } }}>
                        <td className='directory-table__select'>{checkbox(c)}</td>
                        <th scope='row'>{c.name} <CharacterCaveats characterId={c.id.toString()} /></th>
                        <td>{labels(c.roles) || '—'}</td>
                        <td>{c.class ?? text.unknown}</td>
                        <td>{c.level ?? text.unknown}</td>
                        <td>{c.faction ?? text.unknown}</td>
                        <td>{c.region} · {c.ruleset}</td>
                        <td>{formatRelative(c.lastObservedAt, undefined, format.locale)}</td>
                        <td>{c.bankCompleteness === SectionCompleteness.unknown ? <Tag severity='secondary' value={text.unknown} /> : <Tag severity='success' value={text.known} />}</td>
                        <td>{isStale(c.lastObservedAt) ? <Tag severity='warn' value={text.stale} /> : '—'}</td>
                    </tr>
                ))}
            </tbody>
        </NativeCardTable>
    );
};

const FilteredDirectory = ({ workspaceId, roster }: { workspaceId?: string; roster: readonly CharacterDirectoryEntry[] }) => {
    const text = useTranslation(characterRolesText);
    const selection = useBulkSelection();
    const filterId = useId();
    const [role, setRole] = useState<number>(anyRole);
    const visible = role === anyRole ? roster : roster.filter(character => character.roles?.includes(role as CharacterRole));

    return <>
        <CharacterRolesEditor roster={roster} />
        <div className='directory-filter'>
            <label id={`${filterId}-label`} htmlFor={filterId}>{text.filter}</label>
            <Dropdown<number | null> id={filterId} aria-labelledby={`${filterId}-label`} placeholder='' value={role}
                onChange={value => setRole(value ?? role)}
                options={[{ value: anyRole, label: text.all }, ...roleOptions.map(({ value, label }) => ({ value: value as number, label: text[label] }))]} />
        </div>
        {workspaceId && <CharacterRolesBulkEdit workspaceId={Guid.parse(workspaceId)} rows={visible} selection={selection} />}
        {visible.length > 0
            ? <DirectoryRows rows={visible} selection={selection} />
            : <p role='status' className='directory-empty'>{text.noMatches}</p>}
    </>;
};

/** Live character list: the observable query pushes updates without a refresh. */
export const CharacterDirectory = ({ workspaceId }: CharacterDirectoryPageProps) => {
    const { directory: text } = useTranslation(charactersText);
    const [result] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: workspaceId as never } : undefined);

    return <QueryState {...result} hasData={result.hasData} isEmpty={result.data.length === 0} emptyReason='noImport' emptySection='characters' emptyMessage={text.empty}>
        <FilteredDirectory key={workspaceId} workspaceId={workspaceId} roster={result.data} />
    </QueryState>;
};
