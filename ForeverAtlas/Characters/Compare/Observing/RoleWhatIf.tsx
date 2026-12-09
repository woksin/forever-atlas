// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import type { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { characterRolesText } from '../../Roster/Roles/characterRolesText';
import { roleOptions } from '../../Roster/Roles/roleOptions';
import type { CharacterComparison } from './Observing';
import { ObservationAge } from './ObservationAge';
import { EvidenceList } from './ComparisonFacts';
import { buildRolePreview } from './buildRolePreview';
import { RoleEvidenceState } from './RoleEvidenceState';
import { characterComparisonText } from './characterComparisonText';
import './CharacterComparison.css';

interface PreviewSectionProps {
    title: string;
    candidate?: { observedAt?: Date | null; completeness: SectionCompleteness } | null;
    reference?: { observedAt?: Date | null; completeness: SectionCompleteness } | null;
    states: RoleEvidenceState[];
    noTarget?: string;
    children: ReactNode;
}

const PreviewSection = ({ title, candidate, reference, states, noTarget, children }: PreviewSectionProps) => {
    const text = useTranslation(characterComparisonText);
    return <div className='character-comparison__section'>
        <h3 className='character-comparison__subheading'>{title}</h3>
        <ObservationAge observedAt={candidate?.observedAt} completeness={candidate?.completeness} label={text.candidateAge} />
        <ObservationAge observedAt={reference?.observedAt} completeness={reference?.completeness} label={text.referenceAge} />
        {states.length === 0 ? <p className='character-comparison__text'>{noTarget ?? text.noTarget}</p>
            : states.every(state => state === RoleEvidenceState.Matches) ? <p className='character-comparison__text'>{text.allMatched}</p>
                : <EvidenceList>{children}</EvidenceList>}
    </div>;
};

const RolePreviewEvidence = ({ candidate, reference, role }: { candidate: CharacterComparison; reference: CharacterComparison; role: string }) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    const roles = useTranslation(characterRolesText);
    const preview = buildRolePreview(candidate, reference);
    const label = (state: RoleEvidenceState) => state === RoleEvidenceState.Different ? text.wouldLack
        : state === RoleEvidenceState.NotListed ? text.notListed : text.unknown;
    const gap = (target: string, actual: string | number, state: RoleEvidenceState) => format.fill(text.gap, { target, actual, state: label(state) });
    const rank = (name: string, value: number, cap?: number | null) => format.fill(text.rank, { name, rank: value, cap: cap ?? text.unknown });
    const item = (id: number) => format.fill(text.item, { id });
    const assigned = roleOptions.filter(option => candidate.roles.includes(option.value)).map(option => roles[option.label]);
    return <div className='character-comparison__preview' aria-live='polite'>
        <p className='character-comparison__text'>{format.fill(text.scenario, { candidate: candidate.name, reference: reference.name, role })}</p>
        <p className='character-comparison__note'>{format.fill(text.assigned, { roles: assigned.join(', ') || text.unknown })}</p>
        {preview.contextMismatch ? <div role='alert'><Message severity='warn' text={text.contextMismatch} live={false} /></div> : <>
            {preview.contextUnknown && <div role='alert'><Message severity='info' text={text.contextUnknown} live={false} /></div>}
            <PreviewSection title={text.gearTarget} candidate={candidate.equipment} reference={reference.equipment} states={preview.gear.map(line => line.state)}>
                {preview.gear.filter(line => line.state !== RoleEvidenceState.Matches).map(({ target, actual, empty, state }) => <li key={target.slot}>{gap(
                    format.fill(text.targetItem, { slot: format.fill(text.slot, { slot: target.slot }), item: item(target.itemId) }),
                    actual ? item(actual.itemId) : empty ? text.empty : text.unknown, state,
                )}</li>)}
            </PreviewSection>
            <PreviewSection title={text.talentsTarget} candidate={candidate.talents} reference={reference.talents} states={preview.talents.map(line => line.state)}
                noTarget={preview.sameClass ? undefined : text.talentClass}>
                {preview.talents.filter(line => line.state !== RoleEvidenceState.Matches).map(({ target, actual, state }) => <li key={`${target.tab}:${target.index}`}>
                    {gap(rank(target.name, target.rank, target.maxRank), actual?.rank ?? text.unknown, state)}
                </li>)}
            </PreviewSection>
            <PreviewSection title={text.professionsTarget} candidate={candidate.professions} reference={reference.professions} states={preview.professions.map(line => line.state)}>
                {preview.professions.filter(line => line.state !== RoleEvidenceState.Matches).map(({ target, actual, state }) => <li key={JSON.stringify([target.key, target.header, target.name])}>
                    {gap(rank(target.header ? `${target.name} (${target.header})` : target.name, target.rank, target.cap), actual?.rank ?? text.unknown, state)}
                </li>)}
            </PreviewSection>
        </>}
    </div>;
};

export const RoleWhatIf = ({ characters, labelOf }: { characters: CharacterComparison[]; labelOf: (character: CharacterComparison) => string }) => {
    const text = useTranslation(characterComparisonText);
    const roles = useTranslation(characterRolesText);
    const heading = useId();
    const [choice, setChoice] = useState(characters[0].id.toString());
    const [target, setTarget] = useState('');
    const [role, setRole] = useState('');
    const candidate = characters.find(character => character.id.toString() === choice);
    const selectedRole = roleOptions.find(option => String(option.value) === role);
    const references = characters.filter(character => character !== candidate);
    const preferred = selectedRole && references.find(character => character.roles.includes(selectedRole.value));
    const reference = references.find(character => character.id.toString() === target) || preferred || references[0];
    const ids = useId();
    const option = (character: CharacterComparison) => ({ value: character.id.toString(), label: labelOf(character) });

    return <Surface as='section' className='character-comparison__what-if' aria-labelledby={heading}>
        <h2 id={heading} className='character-comparison__heading'>{text.whatIf}</h2>
        <p className='character-comparison__note'>{text.whatIfIntro}</p>
        <div className='character-comparison__pickers'>
            <div className='character-comparison__picker'>
                <label id={`${ids}-candidate-label`} htmlFor={`${ids}-candidate`}>{text.candidate}</label>
                <Dropdown<string | null> id={`${ids}-candidate`} aria-labelledby={`${ids}-candidate-label`} placeholder='' value={candidate ? choice : ''}
                    onChange={value => { if (value != null) setChoice(value); }} options={characters.map(option)} />
            </div>
            <div className='character-comparison__picker'>
                <label id={`${ids}-role-label`} htmlFor={`${ids}-role`}>{text.role}</label>
                <Dropdown<string | null> id={`${ids}-role`} aria-labelledby={`${ids}-role-label`} placeholder='' value={role}
                    onChange={value => { if (value != null) { setRole(value); setTarget(''); } }}
                    options={roleOptions.map(item => ({ value: String(item.value), label: roles[item.label] }))} />
            </div>
            <div className='character-comparison__picker'>
                <label id={`${ids}-reference-label`} htmlFor={`${ids}-reference`}>{text.reference}</label>
                <Dropdown<string | null> id={`${ids}-reference`} aria-labelledby={`${ids}-reference-label`} placeholder='' value={reference?.id.toString() ?? ''}
                    onChange={value => { if (value != null) setTarget(value); }} options={references.map(option)} />
            </div>
        </div>
        {candidate && reference && selectedRole
            ? <RolePreviewEvidence candidate={candidate} reference={reference} role={roles[selectedRole.label]} />
            : <p role='status' className='character-comparison__status'>{text.chooseScenario}</p>}
    </Surface>;
};
