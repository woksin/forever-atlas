// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import type { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { panelPadding } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { characterRolesText } from '../../Roster/Roles/characterRolesText';
import { roleOptions } from '../../Roster/Roles/roleOptions';
import type { CharacterComparison } from './Observing';
import { ObservationAge } from './ObservationAge';
import { EvidenceList } from './ComparisonFacts';
import { buildRolePreview } from './buildRolePreview';
import { RoleEvidenceState } from './RoleEvidenceState';
import { characterComparisonText } from './characterComparisonText';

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
    return <Stack>
        <Typography component='h3' variant='subtitle1'>{title}</Typography>
        <ObservationAge observedAt={candidate?.observedAt} completeness={candidate?.completeness} label={text.candidateAge} />
        <ObservationAge observedAt={reference?.observedAt} completeness={reference?.completeness} label={text.referenceAge} />
        {states.length === 0 ? <Typography>{noTarget ?? text.noTarget}</Typography>
            : states.every(state => state === RoleEvidenceState.Matches) ? <Typography>{text.allMatched}</Typography>
                : <EvidenceList>{children}</EvidenceList>}
    </Stack>;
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
    return <Stack spacing={1.5} aria-live='polite'>
        <Typography>{format.fill(text.scenario, { candidate: candidate.name, reference: reference.name, role })}</Typography>
        <Typography color='text.secondary'>{format.fill(text.assigned, { roles: assigned.join(', ') || text.unknown })}</Typography>
        {preview.contextMismatch ? <Alert severity='warning'>{text.contextMismatch}</Alert> : <>
            {preview.contextUnknown && <Alert severity='info'>{text.contextUnknown}</Alert>}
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
    </Stack>;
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
    const option = (character: CharacterComparison) => <MenuItem key={character.id.toString()} value={character.id.toString()}>{labelOf(character)}</MenuItem>;

    return <Paper component='section' variant='outlined' aria-labelledby={heading} sx={{ p: panelPadding }}>
        <Stack spacing={1.5}>
            <Typography id={heading} component='h2' variant='h2'>{text.whatIf}</Typography>
            <Typography color='text.secondary'>{text.whatIfIntro}</Typography>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={1.5}>
                <TextField select size='small' label={text.candidate} value={candidate ? choice : ''} onChange={event => setChoice(event.target.value)}>{characters.map(option)}</TextField>
                <TextField select size='small' label={text.role} value={role} onChange={event => { setRole(event.target.value); setTarget(''); }} sx={{ minWidth: 140 }}>
                    {roleOptions.map(option => <MenuItem key={option.value} value={String(option.value)}>{roles[option.label]}</MenuItem>)}
                </TextField>
                <TextField select size='small' label={text.reference} value={reference?.id.toString() ?? ''} onChange={event => setTarget(event.target.value)}>{references.map(option)}</TextField>
            </Stack>
            {candidate && reference && selectedRole
                ? <RolePreviewEvidence candidate={candidate} reference={reference} role={roles[selectedRole.label]} />
                : <Typography role='status' color='text.secondary'>{text.chooseScenario}</Typography>}
        </Stack>
    </Paper>;
};
