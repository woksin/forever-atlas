// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { characterRolesText } from '../../Characters/Roster/Roles/characterRolesText';
import { roleOptions } from '../../Characters/Roster/Roles/roleOptions';
import { AtlasLink } from '../../Design/AtlasLink';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { completenessLabel, formatCopper, formatRelative } from '../../Design/format';
import { QueryState } from '../../Design/QueryState';
import { parseGoldToCopper } from '../../Farming/money';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import '../Goals.css';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { committedGoldAnchor } from './Committed/committedGoldText';
import { GoldDistributionInWorkspace, type CharacterGoldDistribution, type GoldDistributionOverview } from './Distribution/Distribution';
import { goldDistributionText } from './Distribution/goldDistributionText';
import { ReserveFormViewModel } from './ReserveFormViewModel';
import { SetCharacterGoldReserve } from './Reserving/Reserving';

const ReserveForm = withViewModel<ReserveFormViewModel, { workspaceId: Guid; character: CharacterGoldDistribution }>(ReserveFormViewModel, ({ viewModel, props: { workspaceId, character } }) => {
    const text = useTranslation(goldDistributionText);
    const [command, setValues] = SetCharacterGoldReserve.use();
    const [draft, setDraft] = useState<string>();
    const stored = character.reserveCopper ?? undefined;
    const value = draft ?? (stored === undefined ? '' : String(stored / 10000));
    const next = parseGoldToCopper(value.replace(',', '.'));
    const invalid = value.trim() !== '' && next === undefined;

    const save = async () => {
        setValues({ workspaceId, characterId: character.id, reserveCopper: next });
        if (await viewModel.save(command)) setDraft(undefined);
    };

    return <div className='goals-column goals-column--gap-1'>
        <LabeledTextInput label={text.amount} value={value} invalid={invalid} disabled={viewModel.busy}
            onChange={setDraft} help={text.inputHint} inputMode='decimal' />
        <Button type='button' variant='solid' className='goals-start' onClick={() => void save()} disabled={viewModel.busy || invalid || next === stored}>{text.save}</Button>
        {viewModel.succeeded && draft === undefined && <div role='alert'><Message severity='success' text={text.saved} live={false} /></div>}
        {viewModel.failed && <Message severity='error' text={text.failed} />}
    </div>;
});

const ObservedGold = ({ row }: { row: CharacterGoldDistribution }) => {
    const text = useTranslation(goldDistributionText);
    const format = useMessageFormat();
    if (row.observedCopper == null) return <>{text.unknownGold}</>;
    const at = row.observedAt;
    return <div>
        <p className='goals-body2'>{formatCopper(row.observedCopper, format.locale)}</p>
        <span className='goals-caption goals-secondary' title={at ? format.instant(at) : undefined}>
            {format.fill(text.evidence, {
                age: at ? formatRelative(at, undefined, format.locale) : text.undated,
                completeness: completenessLabel(row.completeness, format.locale),
            })}
        </span>
    </div>;
};

const DistributionCharacter = ({ label, hasKnownRealm }: { label: string; hasKnownRealm: boolean }) => {
    const { unknownRealm } = useTranslation(goldDistributionText);
    return <th scope='row'>
        {label}
        {!hasKnownRealm && <span className='goals-caption goals-secondary goals-caption--block'>{unknownRealm}</span>}
    </th>;
};

const DistributionRow = ({ row, label }: { row: CharacterGoldDistribution; label: string }) => {
    const text = useTranslation(goldDistributionText);
    const rolesText = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const money = (copper: number) => formatCopper(copper, format.locale);
    const roles = roleOptions.filter(option => row.roles.includes(option.value)).map(option => rolesText[option.label]);
    const difference = row.differenceCopper;
    const comparison = difference == null ? text.noComparison : difference === 0 ? text.atReserve
        : format.fill(difference > 0 ? text.spare : text.short, { amount: money(Math.abs(difference)) });

    return <tr>
        <DistributionCharacter label={label} hasKnownRealm={row.hasKnownRealm} />
        <td>{roles.join(', ') || text.none}</td>
        <td className='goals-table__gold'><ObservedGold row={row} /></td>
        <td className='goals-table__gold'>{row.reserveCopper == null ? text.noReserve : money(row.reserveCopper)}</td>
        <td className='goals-table__gold'>{comparison}</td>
        <td>
            {row.goalNeeds.length === 0 ? text.none : row.goalNeeds.map(goal => (
                <p key={goal.id.toString()} className='goals-body2'>
                    {format.fill(goal.remainingCopper == null ? text.goalUnknown : text.goal, {
                        name: goal.name, target: money(goal.targetCopper), remaining: goal.remainingCopper == null ? '' : money(goal.remainingCopper),
                    })}
                </p>
            ))}
        </td>
    </tr>;
};

const DistributionView = ({ overview }: { overview: GoldDistributionOverview }) => {
    const text = useTranslation(goldDistributionText);
    const format = useMessageFormat();
    const [selection, setSelection] = useState('');
    const selected = overview.characters.find(row => row.id.toString() === selection);
    const nameCounts = new Map<string, number>();
    for (const row of overview.characters) nameCounts.set(row.name, (nameCounts.get(row.name) ?? 0) + 1);
    const labels = new Map(overview.characters.map(row => {
        const id = row.id.toString();
        const name = (nameCounts.get(row.name) ?? 0) > 1 ? `${row.name} · ${id.slice(0, 8)}` : row.name;
        return [id, row.isDemo ? format.fill(text.demo, { name }) : name] as const;
    }));

    return <>
        <NativeCardTable aria-label={text.title}>
            <thead>
                <tr>{[text.character, text.roles, text.observed, text.reserve, text.difference, text.needs].map(heading => (
                    <th scope='col' key={heading}>{heading}</th>
                ))}</tr>
            </thead>
            <tbody>{overview.characters.map(row => (
                <DistributionRow key={row.id.toString()} row={row} label={labels.get(row.id.toString()) ?? row.name} />
            ))}</tbody>
        </NativeCardTable>
        <div className='goals-column goals-column--gap-1 goals-column--gap-1-narrow'>
            <h3 className='goals-subtitle1'>{text.reserveTitle}</h3>
            <LabeledDropdown width='220px' label={text.character} value={selected ? selection : ''} onChange={setSelection}
                options={overview.characters.map(row => ({ value: row.id.toString(), label: labels.get(row.id.toString()) ?? row.name }))} />
            {selected && <ReserveForm key={selection} workspaceId={overview.workspaceId} character={selected} />}
        </div>
        <h3 className='goals-subtitle1'>{text.transfers}</h3>
        <p className='goals-body2 goals-secondary'>{text.transferNote}</p>
        {overview.suggestions.length === 0 ? <p className='goals-body2'>{text.noTransfers}</p> : (
            <ul className='goals-indented-list'>
                {overview.suggestions.map(transfer => (
                    <li className='goals-body2' key={`${transfer.from}:${transfer.to}`}>
                        {format.fill(text.transfer, {
                            from: labels.get(transfer.from.toString()) ?? transfer.from.toString(),
                            to: labels.get(transfer.to.toString()) ?? transfer.to.toString(),
                            gold: formatCopper(transfer.copper, format.locale),
                        })}
                    </li>
                ))}
            </ul>
        )}
    </>;
};

export const GoldDistributionPanel = ({ workspaceId }: { workspaceId: string }) => {
    const text = useTranslation(goldDistributionText);
    const [result] = GoldDistributionInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const overview = result.data[0];
    return <Surface as='section' aria-labelledby='gold-distribution-title' className='goals-panel'>
        <h2 id='gold-distribution-title' className='goals-h2'>{text.title}</h2>
        <p className='goals-body goals-secondary'>{text.intro}</p>
        <AtlasLink style={{ alignSelf: 'flex-start' }} to={`/goals?${new URLSearchParams({ workspace: workspaceId })}#${committedGoldAnchor}`}>
            {text.committedGold}
        </AtlasLink>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={!overview?.characters.length} emptyMessage={text.empty}>
            {overview && <DistributionView overview={overview} />}
        </QueryState>
    </Surface>;
};
