// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { Button, Surface } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import type { Guid } from '@cratis/fundamentals';
import { AttunementState } from '../../../Accounts/Import/AttunementState';
import type { ObservedLockout } from '../../../Accounts/Import/LockoutObservations';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { ObservedLockoutsInWorkspace, type CharacterObservedLockouts } from '../../../Agenda/Lockouts/Observing';
import { lowestDurability, observedDurability } from '../../../Characters/Equipment/Audit/equipmentAudit';
import { CharacterByIdInWorkspace, type CharacterDetail, type EquipmentSection, type InventorySection } from '../../../Characters/Roster/Detail';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory';
import { assessEvidenceAge, type EvidenceAgeHours, type EvidenceSource } from '../../../Design/evidence';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { QueryState } from '../../../Design/QueryState';
import { ShareableTextPreview } from '../../../Exporting/ExportNotice';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { AttunementChainsForCharacter, type AttunementChains } from '../../Quests/Attunements';
import type { RaidPlan } from '../../Raids/Plans';
import type { RaidPrepOverview } from '../Readiness';
import { formatReadinessCard } from './formatReadinessCard';
import { readinessCardText } from './readinessCardText';

const fresh = (at: Date | undefined, now: Date, source: EvidenceSource, limits?: EvidenceAgeHours) =>
    at != null && new Date(at) <= now && !assessEvidenceAge(at, source, limits, now).stale;

const heldStock = (stock: InventorySection | undefined, now: Date) => stock && stock.completeness !== SectionCompleteness.unknown &&
    fresh(stock.observedAt, now, 'characterSection') ? { complete: stock.completeness === SectionCompleteness.complete, items: stock.items ?? [] } : undefined;

const instanceKey = (name: string) => name.trim().toUpperCase();

const raidRows = (snapshot?: CharacterObservedLockouts) => snapshot?.instances.filter(row => row.raid !== false) ?? [];

const observedLockout = ({ locked, extended, resetsAt }: ObservedLockout, now: Date): boolean | undefined => {
    const resetPending = resetsAt != null && new Date(resetsAt) > now;
    if (resetsAt != null && !resetPending) return undefined;
    if (locked || extended) return resetPending ? true : undefined;
    return locked === false ? false : undefined;
};

const lockoutState = (snapshot: CharacterObservedLockouts | undefined, instance: string, now: Date, limits: EvidenceAgeHours | undefined) => {
    // Partial lists can retain older rows, and even complete lists do not prove that a missing raid is free.
    if (!instance || snapshot?.completeness !== SectionCompleteness.complete) return undefined;
    const states = new Set(raidRows(snapshot).filter(row => instanceKey(row.name) === instanceKey(instance))
        .map(row => observedLockout(row, now)));
    // The plan has no difficulty, so all matching observations must agree.
    if (states.size !== 1) return undefined;
    const [state] = states;
    return fresh(snapshot.observedAt, now, state === false ? 'unsavedLockout' : 'recordedTimer', limits) ? state : undefined;
};

const durabilityOf = (equipment: EquipmentSection | undefined, now: Date, limits: EvidenceAgeHours | undefined) => {
    if (!equipment || equipment.completeness === SectionCompleteness.unknown) return undefined;
    return fresh(equipment.observedAt, now, 'characterSection', limits) ? lowestDurability(observedDurability(equipment.slots)) : undefined;
};

const consumablesOf = (prep: RaidPrepOverview | undefined, characterId: string, planId: string | undefined) => (prep?.checklists ?? [])
    .filter(({ assignment }) => assignment.characterId.toString() === characterId && (!assignment.raidPlanId || assignment.raidPlanId.toString() === planId))
    .flatMap(({ items, substitutions }) => [
        ...items.map(item => ({ itemIds: [item.itemId], planned: item.requiredQuantity })),
        ...(substitutions ?? []).map(need => ({ itemIds: need.group.itemIds, planned: need.target })),
    ]);

const attunementsOf = (attunements: AttunementChains | undefined, characterId: string, plan: RaidPlan | undefined, instance: string) => {
    if (attunements?.characterId?.toString() !== characterId) return [];
    return attunements.chains.filter(chain => chain.observed && [AttunementState.complete, AttunementState.inProgress].includes(chain.observedState))
        .filter(chain => plan ? chain.content === plan.content : !instance || instanceKey(chain.contentName) === instanceKey(instance))
        .map(chain => ({ catalogName: chain.contentName, complete: chain.observedState === AttunementState.complete }));
};

const ownedDetail = (detail: CharacterDetail | undefined, workspaceId: string, id: string) =>
    detail?.workspaceId?.toString() === workspaceId && detail.id?.toString() === id && !detail.isDemo ? detail : undefined;

const planChoices = (plans: RaidPlan[], workspace: string, id: string, dateTime: (at: Date) => string) => plans
    .filter(plan => plan.workspaceId.toString() === workspace && !plan.cancelled)
    .filter(plan => plan.characters.length === 0 || plan.characters.some(member => member.toString() === id))
    .map(plan => ({ value: `plan:${plan.id}`, label: `${plan.contentName} · ${dateTime(plan.plannedAt)}`, instance: plan.contentName, plan }));

const instanceChoices = (snapshot?: CharacterObservedLockouts) => {
    const instances = new Map(raidRows(snapshot).filter(row => row.name.trim()).map(row => [instanceKey(row.name), row.name.trim()]));
    return Array.from(instances, ([key, name]) => ({ value: `instance:${key}`, label: name, instance: name, plan: undefined }));
};

const CopyReadiness = ({ value }: { value: string }) => {
    const text = useTranslation(readinessCardText);
    const [status, setStatus] = useState<'copied' | 'copyFailed'>();
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(value);
            setStatus('copied');
        } catch {
            setStatus('copyFailed');
        }
    };
    return <>
        <ShareableTextPreview value={value} />
        <Button variant='outline' size='small' onClick={copy} className='raid-prep-self-start'>{text.copy}</Button>
        {status && <p role='status' className='raid-prep-body'>{text[status]}</p>}
    </>;
};

interface ReadinessCardProps {
    workspaceId: Guid;
    roster: QueryResultWithState<CharacterDirectoryEntry[]>;
    prep: QueryResultWithState<RaidPrepOverview[]>;
    raids: QueryResultWithState<RaidPlan[]>;
    now: Date;
    requestedCharacterId?: string;
    requestedPlanId?: string;
}

type CharacterReadinessProps = Pick<ReadinessCardProps, 'workspaceId' | 'prep' | 'raids' | 'now' | 'requestedPlanId'> & { character: CharacterDirectoryEntry };

const CharacterReadiness = ({ workspaceId, character, prep, raids, now, requestedPlanId }: CharacterReadinessProps) => {
    const text = useTranslation(readinessCardText);
    const { dateTime } = useMessageFormat();
    const limits = useEvidenceAgeLimits();
    const raidField = useId();
    const [chosen, setChosen] = useState(requestedPlanId ? `plan:${requestedPlanId}` : 'general');
    const [detail] = CharacterByIdInWorkspace.use({ workspaceId, id: character.id });
    const [lockouts] = ObservedLockoutsInWorkspace.use({ workspaceId });
    const [attunements] = AttunementChainsForCharacter.use({ characterId: character.id });
    const workspace = workspaceId.toString();
    const id = character.id.toString();
    const snapshot = lockouts.data.find(row => row.workspaceId.toString() === workspace && row.id.toString() === id);
    const owned = ownedDetail(detail.data, workspace, id);
    const choices = [...planChoices(raids.data, workspace, id, dateTime), ...instanceChoices(snapshot)];
    const selection = choices.find(choice => choice.value === chosen);
    const { instance, plan } = selection ?? { instance: '', plan: undefined };
    const results = [prep, raids, detail, lockouts, attunements];
    const value = formatReadinessCard({
        characterName: character.name,
        consumables: consumablesOf(prep.data.find(row => row.workspaceId.toString() === workspace), id, plan?.id.toString()),
        bags: heldStock(owned?.bags, now),
        bank: heldStock(owned?.bank, now),
        durability: durabilityOf(owned?.equipment, now, limits),
        locked: lockoutState(snapshot, instance, now, limits),
        attunements: attunementsOf(attunements.data, id, plan, instance),
    });
    return <QueryState isReady={results.every(result => result.isReady)} isSuccess={results.every(result => result.isSuccess)}
        isAuthorized={results.every(result => result.isAuthorized)} isPerforming={results.some(result => result.isPerforming)} hasData={results.every(result => result.hasData)}>
        <div className='raid-prep-field'>
            <label id={`${raidField}-label`} htmlFor={raidField}>{text.raid}</label>
            <Dropdown id={raidField} aria-labelledby={`${raidField}-label`} value={selection?.value ?? 'general'}
                onChange={next => setChosen(next ?? 'general')} options={[{ value: 'general', label: text.general }, ...choices]} />
        </div>
        <CopyReadiness key={value} value={value} />
    </QueryState>;
};

export const ReadinessCard = ({ roster, requestedCharacterId, requestedPlanId, ...evidence }: ReadinessCardProps) => {
    const text = useTranslation(readinessCardText);
    const heading = useId();
    const characterField = useId();
    const [chosen, setChosen] = useState(requestedCharacterId);
    const characters = roster.data.filter(row => row.workspaceId.toString() === evidence.workspaceId.toString() && !row.isDemo);
    const character = characters.find(row => row.id.toString() === chosen) ?? characters[0];
    return <Surface as='section' aria-labelledby={heading} className='raid-prep-card'>
        <div className='raid-prep-form'>
            <h2 id={heading} className='raid-prep-heading'>{text.title}</h2>
            <QueryState {...roster} hasData={roster.hasData} isEmpty={!character} emptyMessage={text.noCharacters}>
                {character && <>
                    <div className='raid-prep-field'>
                        <label id={`${characterField}-label`} htmlFor={characterField}>{text.character}</label>
                        <Dropdown id={characterField} aria-labelledby={`${characterField}-label`} value={character.id.toString()}
                            onChange={next => setChosen(next ?? undefined)} options={characters.map(row => ({ value: row.id.toString(), label: row.name }))} />
                    </div>
                    <CharacterReadiness key={character.id.toString()} character={character} {...evidence}
                        requestedPlanId={character.id.toString() === requestedCharacterId ? requestedPlanId : undefined} />
                </>}
            </QueryState>
        </div>
    </Surface>;
};
