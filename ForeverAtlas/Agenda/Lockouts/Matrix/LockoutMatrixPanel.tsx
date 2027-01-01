// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { RuleHelp } from '../../../RuleHelp/RuleHelp';
import { assessEvidenceAge, evidenceAgeMarkers } from '../../../Design/evidence';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { characterRolesText } from '../../../Characters/Roster/Roles/characterRolesText';
import { roleOptions } from '../../../Characters/Roster/Roles/roleOptions';
import { formatRelative } from '../../../Design/format';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { InstanceCapSummary, useInstanceCapText } from '../../Instances';
import { TimerKind } from '../../Timers/TimerKind';
import type { WeeklyLockoutsInWorkspace, WeeklyLockoutMatrix } from './Matrix';
import { MatrixLockoutEvidence } from './MatrixLockoutEvidence';
import { MatrixLockoutState } from './MatrixLockoutState';
import { matrixText } from './matrixText';
import '../../agenda.css';

type MatrixLockoutCell = WeeklyLockoutMatrix['instances'][number]['cells'][number];

const LockoutStatus = ({ cell, now }: { cell?: MatrixLockoutCell; now: Date }) => {
    const text = useTranslation(matrixText);
    const format = useMessageFormat();
    const labels = {
        [MatrixLockoutState.unknown]: text.unknown,
        [MatrixLockoutState.saved]: text.saved,
        [MatrixLockoutState.unsaved]: text.unsaved,
        [MatrixLockoutState.resettingSoon]: text.soon,
    };
    const limits = useEvidenceAgeLimits();
    if (!cell) return <>{text.unknown}</>;
    const assessment = assessEvidenceAge(cell.evidenceAt, cell.unsavedEvidence ? 'unsavedLockout' : 'recordedTimer', limits, now);
    const age = formatRelative(cell.evidenceAt ?? undefined, now, format.locale);
    const evidence = {
        [MatrixLockoutEvidence.observed]: format.fill(text.observed, { age, source: cell.source?.toString() ?? text.unknown }),
        [MatrixLockoutEvidence.recorded]: format.fill(text.recorded, { age }),
        [MatrixLockoutEvidence.undatedImport]: text.undated,
    };
    return <>
        <p className='agenda-text agenda-text--small agenda-strong'>{labels[cell.state]}</p>
        <div className='agenda-caption agenda-secondary'>{[evidence[cell.evidence], ...evidenceAgeMarkers(assessment, format.locale)].join(' · ')}</div>
        {cell.resetsAt && <div className='agenda-caption agenda-secondary'>
            {format.fill(text.reset, { time: format.instant(cell.resetsAt) })}
        </div>}
    </>;
};

const ObservedEntryCounts = ({ counts, now }: { counts: WeeklyLockoutMatrix['accountEntries']; now: Date }) => {
    const text = useTranslation(matrixText);
    const format = useMessageFormat();
    const comparison = useInstanceCapText();
    return <div>
        <h3 className='agenda-heading agenda-heading--sub'>{text.cap}</h3>
        <p className='agenda-text agenda-text--small agenda-secondary'>{text.capNote}</p>
        {counts.length ? <ul>{counts.map(count => <li key={`${count.accountAlias}:${count.source}`}>
            {format.fill(text.entries, { alias: count.accountAlias.toString().slice(-8), source: comparison.source(count.source.toString()) })}
            {' · '}{count.observedAt ? format.fill(text.entryAge, { age: formatRelative(count.observedAt, now, format.locale) }) : text.unknownEntryAge}
            <InstanceCapSummary estimate={count.estimate} />
        </li>)}</ul> : <p className='agenda-text agenda-text--small agenda-secondary'>{text.noEntries}</p>}
    </div>;
};

const LockoutGrid = ({ matrix, now, heading }: { matrix: WeeklyLockoutMatrix; now: Date; heading: string }) => {
    const text = useTranslation(matrixText);
    const roles = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const characterName = (character: WeeklyLockoutMatrix['characters'][number]) => character.isDemo ? `${character.name} · ${text.demo}` : character.name.toString();
    const characterRoles = (character: WeeklyLockoutMatrix['characters'][number]) =>
        roleOptions.filter(({ value }) => character.roles.includes(value)).map(({ label }) => roles[label]).join(', ');
    const names = new Map(matrix.characters.map(character => [character.id.toString(), characterName(character)]));
    return <>
        <p className='agenda-text agenda-text--small agenda-secondary'>{text.eligibility}</p>
        <NativeCardTable aria-labelledby={heading} layout='brief'>
                <thead><tr>
                    <th scope='col'>{text.instance}</th>
                    {matrix.characters.map(character => <th key={character.id.toString()} scope='col'>
                        {characterName(character)}
                        <div className='agenda-caption agenda-secondary'>
                            {characterRoles(character) && ` ${characterRoles(character)}`}
                        </div>
                    </th>)}
                </tr></thead>
                <tbody>{matrix.instances.map(instance => {
                    const cells = new Map(instance.cells.map(cell => [cell.characterId.toString(), cell]));
                    const unsaved = instance.cells.filter(cell => cell.state === MatrixLockoutState.unsaved)
                        .flatMap(cell => names.get(cell.characterId.toString()) ?? []);
                    const kind = instance.kind === TimerKind.raidLockout ? text.raid
                        : instance.kind === TimerKind.dungeonLockout ? text.dungeon : text.unknownKind;
                    const difficulty = instance.difficulty || (instance.difficultyId != null
                        ? format.fill(text.difficultyId, { id: instance.difficultyId }) : text.unknownDifficulty);
                    return <tr key={JSON.stringify([instance.name, instance.kind, instance.difficultyId ?? instance.difficulty])}>
                        <th scope='row' className='agenda-wrap'>
                            {instance.name}
                            <div className='agenda-caption agenda-secondary'>{kind} · {difficulty}</div>
                            <div className='agenda-caption'>{unsaved.length ? format.fill(text.alts, { characters: unsaved.join(', ') }) : text.noAlts}</div>
                        </th>
                        {matrix.characters.map(character => <td key={character.id.toString()}>
                            <LockoutStatus cell={cells.get(character.id.toString())} now={now} />
                        </td>)}
                    </tr>;
                })}</tbody>
        </NativeCardTable>
    </>;
};

export const LockoutMatrixPanel = ({ query, now }: { query: ReturnType<typeof WeeklyLockoutsInWorkspace.use>[0]; now: Date }) => {
    const text = useTranslation(matrixText);
    const heading = useId();
    const matrix = query.isReady && query.hasData ? query.data : undefined;
    return <Surface as='section' aria-labelledby={heading} className='agenda-panel'>
        <h2 id={heading} className='agenda-heading'>{text.title}<RuleHelp rule='resets' /></h2>
        <p className='agenda-text agenda-secondary'>{text.note}</p>
        <QueryState {...query} hasData={query.hasData}>
            {matrix && <>
                {matrix.instances.length ? <LockoutGrid matrix={matrix} now={now} heading={heading} />
                    : <p role='status' className='agenda-text agenda-secondary'>{text.empty}</p>}
                <ObservedEntryCounts counts={matrix.accountEntries} now={now} />
            </>}
        </QueryState>
    </Surface>;
};
