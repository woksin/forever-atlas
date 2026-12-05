// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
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
import { fillTemplate } from '../../../../Localization/fillTemplate';
import { gearText, GearText } from '../../gearText';

type Comparison = ReturnType<typeof GearUpgradesForCharacter.use>[0]['data'][number];
type Slot = Comparison['slots'][number];
type Candidate = Slot['candidates'][number];
type Evidence = Slot['equipmentEvidence'];

/** The item name, or a localized "Item <id>" when the name is unknown. */
export const itemLabel = (item: Candidate['item'], fallback = 'Item {id}'): string => item.name ?? fillTemplate(fallback, { id: item.itemId });
export const scoreLabel = (score: number | null | undefined, unknown = 'Unknown'): string => score == null ? unknown : String(score);

const evidenceLabel = (evidence: Evidence, text: GearText['advisor']): string => {
    if (!evidence.observedAt) return fillTemplate(text.evidenceUnknown, { source: evidence.source });
    const partial = evidence.completeness === SectionCompleteness.partial ? text.partial : '';
    return `${evidence.source}${partial} · ${evidence.freshness === 'stale' ? text.stale : ''}${formatRelative(evidence.observedAt)}`;
};

/** Names of this character's gear sets by item id. */
type SetNames = Map<number, string[]>;
const inSets = (sets: SetNames, itemId: number, text: GearText['advisor']): string => sets.has(itemId) ? fillTemplate(text.inSet, { names: sets.get(itemId)!.join(', ') }) : '';

const CandidateRow = ({ candidate, sets }: { candidate: Candidate; sets: SetNames }) => {
    const { advisor } = useTranslation(gearText);
    return (
    <Box component='li' sx={{ mb: 0.75 }}>
        <Typography variant='body2' component='span'>
            {fillTemplate(advisor.candidate, { item: itemLabel(candidate.item, advisor.itemFallback), sets: inSets(sets, candidate.item.itemId, advisor), score: scoreLabel(candidate.item.score, advisor.unknown), delta: candidate.delta == null ? advisor.unknown : `+${scoreLabel(candidate.delta, advisor.unknown)}` })}
            {' · '}{fillTemplate(advisor.owner, { owner: String(candidate.owner), location: candidate.location, quantity: candidate.quantity })}
            {candidate.mayBeSoulbound && advisor.soulbound}
        </Typography>
        <Typography variant='caption' component='div' color='text.secondary'>
            {evidenceLabel(candidate.holdingEvidence, advisor)} · {evidenceLabel(candidate.item.statsEvidence, advisor)}
        </Typography>
    </Box>
    );
};

const SlotComparison = ({ slot, sets }: { slot: Slot; sets: SetNames }) => {
    const { advisor } = useTranslation(gearText);
    return (
    <Paper variant='outlined' sx={{ p: 1.5 }}>
        <Typography component='h3' variant='subtitle2'>{slot.name}</Typography>
        <Typography variant='body2'>
            {fillTemplate(advisor.equippedLine, { item: slot.equipped ? `${itemLabel(slot.equipped, advisor.itemFallback)}${inSets(sets, slot.equipped.itemId, advisor)}` : slot.observedEmpty ? advisor.observedEmpty : advisor.equippedUnknown, score: scoreLabel(slot.equippedScore, advisor.unknown) })}
        </Typography>
        <Typography variant='caption' color='text.secondary'>
            {evidenceLabel(slot.equipmentEvidence, advisor)}{slot.equipped && ` · ${evidenceLabel(slot.equipped.statsEvidence, advisor)}`}
        </Typography>
        {slot.candidates.length > 0 ? (
            <Box component='ul' sx={{ my: 0.5, pl: 2.5 }}>
                {slot.candidates.map((candidate, index) => <CandidateRow key={`${candidate.ownerId}-${candidate.location}-${candidate.item.itemId}-${index}`} candidate={candidate} sets={sets} />)}
            </Box>
        ) : <Typography variant='body2' color='text.secondary'>{advisor.noCandidates}</Typography>}
    </Paper>
    );
};

const ScaleAssignment = ({ workspaceId, characterId, active }: { workspaceId: Guid; characterId: Guid; active?: string }) => {
    const { advisor } = useTranslation(gearText);
    const [query] = UpgradeScalesInWorkspace.use({ workspaceId });
    const [assign, setValues] = AssignUpgradeScale.use();
    const runner = useCommandRunner(advisor.assignFailed);
    const scales = query.data[0]?.scales ?? [];
    const select = (id: string) => {
        setValues({ workspaceId, characterId, scaleId: id ? Guid.parse(id) : undefined });
        void runner.run(() => assign.execute());
    };
    return (
        <QueryState {...query}>
            <TextField select label={advisor.scaleFor} size='small' value={scales.some(row => String(row.id) === active) ? active : ''}
                disabled={runner.busy || scales.length === 0} onChange={event => select(event.target.value)} sx={{ maxWidth: 360 }}>
                <MenuItem value=''>{advisor.noScale}</MenuItem>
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
    const { sets: setsText, advisor } = useTranslation(gearText);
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
        <QueryState {...query} isEmpty={!comparison} emptyMessage={setsText.empty}>
            {comparison && <Box component='section' sx={{ display: 'grid', gap: 1 }}>
                <Typography component='h2' variant='h6'>{advisor.title}</Typography>
                {comparison.isDemo && <Chip label={advisor.demo} size='small' sx={{ justifySelf: 'start' }} />}
                <ScaleAssignment workspaceId={workspaceId} characterId={characterId} active={comparison.scaleId == null ? undefined : String(comparison.scaleId)} />
                {comparison.hasWeights ? <>
                    <Typography variant='body2' color='text.secondary'>
                        {advisor.baseOnly}
                    </Typography>
                    {comparison.unverifiedHoldings > 0 && <Typography variant='body2' color='text.secondary'>
                        {fillTemplate(advisor.unverified, { count: comparison.unverifiedHoldings })}
                    </Typography>}
                    {comparison.slots.map(slot => <SlotComparison key={slot.slot} slot={slot} sets={sets} />)}
                </> : <Typography color='text.secondary'>{comparison.scaleId == null ? advisor.createScale : advisor.addWeights}</Typography>}
            </Box>}
        </QueryState>
    );
};
