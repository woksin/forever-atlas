// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import type { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { CharacterRole } from '../../Characters/Roster/Roles/CharacterRole';
import { formatRelative } from '../../Design/format';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { PrintActions } from '../../Design/PrintActions';
import { QueryState } from '../../Design/QueryState';
import { ExportAudience } from '../../Exporting/ExportNotice';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { compareSettingDrift, settingDriftPairs, type SettingDriftPair } from './compareSettingDrift';
import { SettingDriftForWorkspace } from './SettingDrift';
import { settingDriftText } from './settingDriftText';
import '../../Agenda/agenda.css';

type Roster = readonly CharacterDirectoryEntry[];

export const SettingDriftSection = ({ workspaceId, roster }: { workspaceId?: Guid; roster: Roster }) =>
    workspaceId ? <SettingDriftPanel key={workspaceId.toString()} workspaceId={workspaceId} roster={roster} /> : null;

const SettingDriftPanel = ({ workspaceId, roster }: { workspaceId: Guid; roster: Roster }) => {
    const text = useTranslation(settingDriftText);
    const [query] = SettingDriftForWorkspace.use({ workspaceId });
    const report = query.data[0]?.report;
    const active = useMemo(() => roster.filter(character => character.workspaceId.toString() === workspaceId.toString() && !character.retiredAt)
        .map(character => ({ id: character.id.toString(), name: character.name, main: character.roles?.includes(CharacterRole.main) ?? false })),
    [roster, workspaceId]);
    const pairs = useMemo(() => report ? settingDriftPairs(report, active) : [], [report, active]);
    const empty = !active.some(character => character.main) ? text.noMain : !report ? text.unscanned : text.noPair;

    return <section>
        <h3 className='agenda-heading agenda-heading--sub'>{text.title}</h3>
        <p>{text.caveat}</p>
        <QueryState isPerforming={query.isPerforming} isReady={query.isReady} hasData={query.hasData}
            isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} isEmpty={!pairs.length} emptyMessage={empty}>
            {pairs.length > 0 && <PairComparison pairs={pairs} />}
        </QueryState>
    </section>;
};

const PairComparison = ({ pairs }: { pairs: SettingDriftPair[] }) => {
    const text = useTranslation(settingDriftText);
    const selectId = useId();
    const [pairId, setPairId] = useState(pairs[0].id);
    const pair = pairs.find(candidate => candidate.id === pairId) ?? pairs[0];
    return <>
        <label htmlFor={selectId}>{text.comparison} </label>
        <select id={selectId} value={pair.id} onChange={event => setPairId(event.target.value)}>
            {pairs.map(candidate => <option key={candidate.id} value={candidate.id}>{candidate.alt.name} → {candidate.main.name}</option>)}
        </select>
        <ComparisonRows key={pair.id} pair={pair} />
    </>;
};

const ComparisonRows = ({ pair }: { pair: SettingDriftPair }) => {
    const text = useTranslation(settingDriftText);
    const { locale } = useMessageFormat();
    const rows = useMemo(() => compareSettingDrift(pair), [pair]);
    const unavailable = [pair.alt, pair.main].some(character => !character.caches.bindings || !character.caches.settings);
    const age = (modifiedAt: Date) => formatRelative(modifiedAt, undefined, locale);
    const copy = rows.map(row => `${text[row.kind]} ${row.name}: ${pair.alt.name} = ${row.altValue} (${age(row.altModifiedAt)}) → ${pair.main.name} = ${row.mainValue} (${age(row.mainModifiedAt)})`).join('\n');
    return <>
        {unavailable && <p>{text.unavailable}</p>}
        {rows.length ? <>
            <PrintActions audience={ExportAudience.Private} text={copy} print={false} />
            <NativeCardTable aria-label={text.title} layout='scroll'>
                <thead><tr><th scope='col'>{text.entry}</th><th scope='col'>{text.alt}</th><th scope='col'>{text.main}</th></tr></thead>
                <tbody>{rows.map(row => <tr key={`${row.kind}:${row.name}`}>
                    <th scope='row'>{text[row.kind]}: {row.name}</th>
                    <td>{row.altValue}<div>{age(row.altModifiedAt)}</div></td>
                    <td>{row.mainValue}<div>{age(row.mainModifiedAt)}</div></td>
                </tr>)}</tbody>
            </NativeCardTable>
        </> : !unavailable && <p>{text.noDrift}</p>}
    </>;
};
