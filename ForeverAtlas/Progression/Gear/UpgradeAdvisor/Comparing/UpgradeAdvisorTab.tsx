// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Dropdown } from '@cratis/components/Dropdown';
import { Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../../../Accounts/Import/SectionCompleteness';
import { formatRelative } from '../../../../Design/format';
import { QueryState } from '../../../../Design/QueryState';
import { AssignUpgradeScale } from '../../UpgradeScales/Assigning/Assigning';
import { UpgradeScalesInWorkspace } from '../../UpgradeScales/UpgradeScaleBook';
import { UpgradeScaleEditor } from '../../UpgradeScales/UpgradeScaleEditor';
import { ScaleAssignmentViewModel } from './ScaleAssignmentViewModel';
import { GearUpgradesForCharacter } from './Comparing';
import { GearSetsForCharacter } from '../../GearSets/Listing/Listing';
import { fillTemplate } from '../../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { gearText, GearText } from '../../gearText';
import '../../Gear.css';

type Comparison = ReturnType<typeof GearUpgradesForCharacter.use>[0]['data'][number];
type Slot = Comparison['slots'][number];
type Candidate = Slot['candidates'][number];
type Evidence = Slot['equipmentEvidence'];

/** The item name, or a localized "Item <id>" when the name is unknown. */
export const itemLabel = (item: Candidate['item'], fallback = 'Item {id}'): string => item.name ?? fillTemplate(fallback, { id: item.itemId });
export const scoreLabel = (score: number | null | undefined, unknown = 'Unknown'): string => score == null ? unknown : String(score);

const evidenceLabel = (evidence: Evidence, text: GearText['advisor'], locale: string | undefined): string => {
    if (!evidence.observedAt) return fillTemplate(text.evidenceUnknown, { source: evidence.source });
    const partial = evidence.completeness === SectionCompleteness.partial ? text.partial : '';
    return `${evidence.source}${partial} · ${evidence.freshness === 'stale' ? text.stale : ''}${formatRelative(evidence.observedAt, undefined, locale)}`;
};

/** Names of this character's gear sets by item id. */
type SetNames = Map<number, string[]>;
const inSets = (sets: SetNames, itemId: number, text: GearText['advisor']): string => sets.has(itemId) ? fillTemplate(text.inSet, { names: sets.get(itemId)!.join(', ') }) : '';

const CandidateRow = ({ candidate, sets }: { candidate: Candidate; sets: SetNames }) => {
    const { locale } = useMessageFormat();
    const { advisor } = useTranslation(gearText);
    return (
    <li className='gear-candidate'>
        <span>
            {fillTemplate(advisor.candidate, { item: itemLabel(candidate.item, advisor.itemFallback), sets: inSets(sets, candidate.item.itemId, advisor), score: scoreLabel(candidate.item.score, advisor.unknown), delta: candidate.delta == null ? advisor.unknown : `+${scoreLabel(candidate.delta, advisor.unknown)}` })}
            {' · '}{fillTemplate(advisor.owner, { owner: String(candidate.owner), location: candidate.location, quantity: candidate.quantity })}
            {candidate.mayBeSoulbound && advisor.soulbound}
        </span>
        <div className='gear-muted gear-caption'>
            {evidenceLabel(candidate.holdingEvidence, advisor, locale)} · {evidenceLabel(candidate.item.statsEvidence, advisor, locale)}
        </div>
    </li>
    );
};

const SlotComparison = ({ slot, sets }: { slot: Slot; sets: SetNames }) => {
    const { locale } = useMessageFormat();
    const { advisor } = useTranslation(gearText);
    return (
    <Surface as='section' className='gear-card gear-card--compact'>
        <h3 className='gear-heading'>{slot.name}</h3>
        <p className='gear-text'>
            {fillTemplate(advisor.equippedLine, { item: slot.equipped ? `${itemLabel(slot.equipped, advisor.itemFallback)}${inSets(sets, slot.equipped.itemId, advisor)}` : slot.observedEmpty ? advisor.observedEmpty : advisor.equippedUnknown, score: scoreLabel(slot.equippedScore, advisor.unknown) })}
        </p>
        <span className='gear-muted gear-caption'>
            {evidenceLabel(slot.equipmentEvidence, advisor, locale)}{slot.equipped && ` · ${evidenceLabel(slot.equipped.statsEvidence, advisor, locale)}`}
        </span>
        {slot.candidates.length > 0 ? (
            <ul className='gear-list'>
                {slot.candidates.map((candidate, index) => <CandidateRow key={`${candidate.ownerId}-${candidate.location}-${candidate.item.itemId}-${index}`} candidate={candidate} sets={sets} />)}
            </ul>
        ) : <p className='gear-text gear-muted'>{advisor.noCandidates}</p>}
    </Surface>
    );
};

type ScaleAssignmentProps = { workspaceId: Guid; characterId: Guid; active?: string };

const ScaleAssignmentView = ({ viewModel, props: { workspaceId, characterId, active } }: IViewContext<ScaleAssignmentViewModel, ScaleAssignmentProps>) => {
    const { advisor } = useTranslation(gearText);
    const scaleId = useId();
    const [query] = UpgradeScalesInWorkspace.use({ workspaceId });
    const [assign] = AssignUpgradeScale.use();
    const { assigning } = viewModel;
    const scales = query.data[0]?.scales ?? [];
    const select = (id: string) => { void viewModel.assign(assign, workspaceId, characterId, id, advisor.assignFailed); };
    return (
        <QueryState {...query} hasData={query.hasData}>
            <div className='gear-field gear-field--scale'>
                <label id={`${scaleId}-label`} htmlFor={scaleId}>{advisor.scaleFor}</label>
                <Dropdown<string | null> id={scaleId} aria-labelledby={`${scaleId}-label`} placeholder='' value={scales.some(row => String(row.id) === active) ? active : ''}
                    disabled={assigning.busy || scales.length === 0} onChange={value => { if (value != null) select(value); }}
                    options={[{ value: '', label: advisor.noScale }, ...scales.map(row => ({ value: String(row.id), label: row.name }))]} />
            </div>
            {assigning.errors.map(error => <Message key={error} severity='error' text={error} />)}
        </QueryState>
    );
};

const ScaleAssignment = withViewModel(ScaleAssignmentViewModel, ScaleAssignmentView);

export const UpgradeAdvisorTab = ({ workspaceId, characterId }: { workspaceId: Guid; characterId?: Guid }) => (
    <div className='gear-stack gear-stack--loose'>
        <UpgradeScaleEditor key={String(workspaceId)} workspaceId={workspaceId} />
        {characterId && <CharacterUpgrades key={String(characterId)} workspaceId={workspaceId} characterId={characterId} />}
    </div>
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
        <QueryState {...query} hasData={query.hasData} isEmpty={!comparison} emptyMessage={setsText.empty}>
            {comparison && <section className='gear-stack'>
                <h2 className='gear-heading gear-heading--section'>{advisor.title}</h2>
                {comparison.isDemo && <div><Tag value={advisor.demo} severity='secondary' /></div>}
                <ScaleAssignment workspaceId={workspaceId} characterId={characterId} active={comparison.scaleId == null ? undefined : String(comparison.scaleId)} />
                {comparison.hasWeights ? <>
                    <p className='gear-text gear-muted'>
                        {advisor.baseOnly}
                    </p>
                    {comparison.unverifiedHoldings > 0 && <p className='gear-text gear-muted'>
                        {fillTemplate(advisor.unverified, { count: comparison.unverifiedHoldings })}
                    </p>}
                    {comparison.slots.map(slot => <SlotComparison key={slot.slot} slot={slot} sets={sets} />)}
                </> : <p className='gear-text gear-muted'>{comparison.scaleId == null ? advisor.createScale : advisor.addWeights}</p>}
            </section>}
        </QueryState>
    );
};
