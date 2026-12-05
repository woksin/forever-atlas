// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Chip, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../../../Accounts/Import/SectionCompleteness';
import { formatRelative } from '../../../../Design/format';
import { QueryState } from '../../../../Design/QueryState';
import { useCommandRunner } from '../../../../Design/useCommandRunner';
import { AssignUpgradeScale } from '../../UpgradeScales/Assigning/Assigning';
import { UpgradeScalesInWorkspace } from '../../UpgradeScales/UpgradeScaleBook';
import { UpgradeScaleEditor } from '../../UpgradeScales/UpgradeScaleEditor';
import { GearUpgradesForCharacter } from './Comparing';
import { GearSetsForCharacter } from '../../GearSets/Listing/Listing';

type Comparison = ReturnType<typeof GearUpgradesForCharacter.use>[0]['data'][number];
type Slot = Comparison['slots'][number];
type Candidate = Slot['candidates'][number];
type Evidence = Slot['equipmentEvidence'];

export const itemLabel = (item: Candidate['item']): string => item.name ?? `Item ${item.itemId}`;
export const scoreLabel = (score: number | null | undefined): string => score == null ? 'Unknown' : String(score);

const evidenceLabel = (evidence: Evidence): string => {
    if (!evidence.observedAt) return `${evidence.source}: unknown`;
    const partial = evidence.completeness === SectionCompleteness.partial ? ' · partial' : '';
    return `${evidence.source}${partial} · ${evidence.freshness === 'stale' ? 'stale · ' : ''}${formatRelative(evidence.observedAt)}`;
};

/** Names of this character's gear sets by item id. */
type SetNames = Map<number, string[]>;
const inSets = (sets: SetNames, itemId: number): string => sets.has(itemId) ? ` · In gear set ${sets.get(itemId)!.join(', ')}` : '';

const CandidateRow = ({ candidate, sets }: { candidate: Candidate; sets: SetNames }) => (
    <Box component='li' sx={{ mb: 0.75 }}>
        <Typography variant='body2' component='span'>
            {itemLabel(candidate.item)}{inSets(sets, candidate.item.itemId)} · Score {scoreLabel(candidate.item.score)} · Δ {candidate.delta == null ? 'Unknown' : `+${scoreLabel(candidate.delta)}`}
            {' · '}{String(candidate.owner)} / {candidate.location} ×{candidate.quantity}
            {candidate.mayBeSoulbound && ' · May be soulbound'}
        </Typography>
        <Typography variant='caption' component='div' color='text.secondary'>
            {evidenceLabel(candidate.holdingEvidence)} · {evidenceLabel(candidate.item.statsEvidence)}
        </Typography>
    </Box>
);

const SlotComparison = ({ slot, sets }: { slot: Slot; sets: SetNames }) => (
    <Paper variant='outlined' sx={{ p: 1.5 }}>
        <Typography component='h3' variant='subtitle2'>{slot.name}</Typography>
        <Typography variant='body2'>
            {slot.equipped ? `${itemLabel(slot.equipped)}${inSets(sets, slot.equipped.itemId)}` : slot.observedEmpty ? 'Observed empty' : 'Equipped item unknown'} · Score {scoreLabel(slot.equippedScore)}
        </Typography>
        <Typography variant='caption' color='text.secondary'>
            {evidenceLabel(slot.equipmentEvidence)}{slot.equipped && ` · ${evidenceLabel(slot.equipped.statsEvidence)}`}
        </Typography>
        {slot.candidates.length > 0 ? (
            <Box component='ul' sx={{ my: 0.5, pl: 2.5 }}>
                {slot.candidates.map((candidate, index) => <CandidateRow key={`${candidate.ownerId}-${candidate.location}-${candidate.item.itemId}-${index}`} candidate={candidate} sets={sets} />)}
            </Box>
        ) : <Typography variant='body2' color='text.secondary'>No observed upgrade candidates for this slot.</Typography>}
    </Paper>
);

const ScaleAssignment = ({ workspaceId, characterId, active }: { workspaceId: Guid; characterId: Guid; active?: string }) => {
    const [query] = UpgradeScalesInWorkspace.use({ workspaceId });
    const [assign, setValues] = AssignUpgradeScale.use();
    const runner = useCommandRunner('The upgrade scale could not be assigned.');
    const scales = query.data[0]?.scales ?? [];
    const select = (id: string) => {
        setValues({ workspaceId, characterId, scaleId: id ? Guid.parse(id) : undefined });
        void runner.run(() => assign.execute());
    };
    return (
        <QueryState {...query}>
            <TextField select label='Scale for this character' size='small' value={scales.some(row => String(row.id) === active) ? active : ''}
                disabled={runner.busy || scales.length === 0} onChange={event => select(event.target.value)} sx={{ maxWidth: 360 }}>
                <MenuItem value=''>No scale assigned</MenuItem>
                {scales.map(row => <MenuItem key={String(row.id)} value={String(row.id)}>{row.name}</MenuItem>)}
            </TextField>
            {runner.errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </QueryState>
    );
};

export const UpgradeAdvisorTab = ({ workspaceId, characterId }: { workspaceId: Guid; characterId?: Guid }) => (
    <Box sx={{ display: 'grid', gap: 2 }}>
        <UpgradeScaleEditor key={String(workspaceId)} workspaceId={workspaceId} />
        {characterId && <CharacterUpgrades key={String(characterId)} workspaceId={workspaceId} characterId={characterId} />}
    </Box>
);

const CharacterUpgrades = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const [query] = GearUpgradesForCharacter.use({ workspaceId, characterId });
    const comparison = query.data[0];
    const [gearSets] = GearSetsForCharacter.use({ workspaceId, characterId });
    const sets: SetNames = new Map();
    for (const set of gearSets.data[0]?.sets ?? []) {
        for (const slot of set.slots) {
            if (slot.itemId != null) sets.set(slot.itemId, [...(sets.get(slot.itemId) ?? []).filter(name => name !== set.name), set.name]);
        }
    }
    return (
        <QueryState {...query} isEmpty={!comparison} emptyMessage='No observed character data.'>
            {comparison && <Box component='section' sx={{ display: 'grid', gap: 1 }}>
                <Typography component='h2' variant='h6'>Observed gear upgrades</Typography>
                {comparison.isDemo && <Chip label='Demo · synthetic observations' size='small' sx={{ justifySelf: 'start' }} />}
                <ScaleAssignment workspaceId={workspaceId} characterId={characterId} active={comparison.scaleId == null ? undefined : String(comparison.scaleId)} />
                {comparison.hasWeights ? <>
                    <Typography variant='body2' color='text.secondary'>
                        Base stats only. This comparison checks slot and level, not class, proficiency, unique-equip rules or trade eligibility.
                        Each slot is scored on its own; for example a two-handed weapon may also displace your off-hand item.
                        Random suffixes and missing stat observations are not scored.
                    </Typography>
                    {comparison.unverifiedHoldings > 0 && <Typography variant='body2' color='text.secondary'>
                        Holding groups not compared because slot or level could not be verified: {comparison.unverifiedHoldings}.
                    </Typography>}
                    {comparison.slots.map(slot => <SlotComparison key={slot.slot} slot={slot} sets={sets} />)}
                </> : <Typography color='text.secondary'>{comparison.scaleId == null ? 'Create and assign a scale to compare gear.' : 'Add stat weights to the assigned scale to compare gear.'}</Typography>}
            </Box>}
        </QueryState>
    );
};
