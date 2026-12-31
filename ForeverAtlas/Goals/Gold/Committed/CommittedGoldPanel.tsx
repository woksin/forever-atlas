// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { designText } from '../../../Design/designText';
import { type EvidenceSource, formatRange, isOlderThanLimit } from '../../../Design/evidence';
import { FoldedSection, type FoldedSectionProps } from '../../../Design/FoldedSection';
import { completenessLabel, formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useScrollToAnchor } from '../../../Design/useScrollToAnchor';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import type { EntityRef } from '../../../Layout/Cards/entityDestinations';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CommittedGoldInWorkspace, type GoldClaim, type GoldCommitment, type GoldCommitmentPosition, type GoldCopperRange } from './Committed';
import { committedGoldAnchor, committedGoldText } from './committedGoldText';
import '../../Goals.css';

type GoldGoalCards = ReadonlyMap<string, string>;
type SectionChoice = Pick<FoldedSectionProps, 'choice' | 'onChoose'>;

const useGoldLabels = () => {
    const text = useTranslation(committedGoldText);
    const { evidence } = useTranslation(designText);
    const { locale, fill } = useMessageFormat();
    const copper = (value: number) => formatCopper(value, locale);
    const range = (value?: GoldCopperRange | null) => value == null ? evidence.unknown : value.high == null
        ? fill(text.rangeOpen, { low: copper(value.low) })
        : formatRange(copper(value.low), copper(value.high), locale);
    const age = (at?: Date | null, source?: EvidenceSource) => at == null
        ? evidence.unknown : [formatRelative(at, undefined, locale), source && isOlderThanLimit(at, undefined, source) ? evidence.stale : null].filter(Boolean).join(' · ');
    return { text, evidence, locale, fill, copper, range, age };
};

const PositionCells = ({ position }: { position: GoldCommitmentPosition }) => {
    const { text, evidence, fill, copper, range, age } = useGoldLabels();
    return <>
        <td className='goals-table__gold'>
            {position.observedCopper == null ? evidence.unknown : copper(position.observedCopper)}
            {position.oldestGoldAt && <p className='goals-body2 goals-secondary'>
                {fill(text.oldest, { age: age(position.oldestGoldAt, 'characterSection') })}
            </p>}
            <p className='goals-body2 goals-secondary'>{fill(text.excluded, { count: position.unknownBalances })}</p>
        </td>
        <td className='goals-table__gold'>
            {range(position.counted)}
            {position.unpricedClaims > 0 && <p className='goals-body2 goals-secondary'>
                {fill(text.priceGaps, { count: position.unpricedClaims })}
            </p>}
        </td>
        <td className='goals-table__gold'>{range(position.overlap)}</td>
        <td className='goals-table__gold'>{range(position.free)}</td>
        <td className='goals-table__gold'><p className={isOverCommitted(position) ? 'goals-body2 goals-error' : 'goals-body2'}>
            {range(position.overCommitted)}
        </p></td>
    </>;
};

const EntityLabel = ({ name, entity }: { name: string; entity?: EntityRef }) => <span className='goals-body2'>
    {name}{entity && <EntityCardTrigger entity={entity} name={name} />}
</span>;

const isOverCommitted = (position: GoldCommitmentPosition) => (position.overCommitted?.low ?? 0) > 0;

const PositionTable = ({ label, children }: { label: string; children: ReactNode }) => {
    const { text } = useGoldLabels();
    return <NativeCardTable layout='brief' aria-label={label}>
        <thead><tr>
            {[text.scope, text.observed, text.counted, text.overlap, text.free, text.over].map(heading => <th key={heading} scope='col'>{heading}</th>)}
        </tr></thead>
        <tbody>{children}</tbody>
    </NativeCardTable>;
};

/** The whole account stays visible; the characters are one closed section that says when one of them is over-committed. */
const Positions = ({ data, choice, onChoose }: { data: GoldCommitment } & SectionChoice) => {
    const { text, age, locale, fill } = useGoldLabels();
    const title = fill(text.perCharacter, { count: data.characters.length });
    return <>
        <PositionTable label={text.title}>
            <tr><th scope='row'>{text.account}</th><PositionCells position={data.account} /></tr>
        </PositionTable>
        {data.characters.length > 0 && <FoldedSection title={title} level='h3' choice={choice} onChoose={onChoose}
            sign={data.characters.some(character => isOverCommitted(character.position)) ? 'problem' : undefined}>
            <PositionTable label={title}>
                {data.characters.map(character => <tr key={character.id.toString()}>
                    <th scope='row'>
                        <EntityLabel entity={{ kind: 'character', id: character.id.toString() }} name={character.name} />
                        {character.position.observedCopper == null && <p className='goals-body2 goals-secondary'>
                            {completenessLabel(character.completeness, locale)} · {age(character.goldAt, 'characterSection')}
                        </p>}
                    </th>
                    <PositionCells position={character.position} />
                </tr>)}
            </PositionTable>
        </FoldedSection>}
    </>;
};

const ClaimName = ({ claim, goalCards }: { claim: GoldClaim; goalCards: GoldGoalCards }) => {
    const { text, fill } = useGoldLabels();
    const goalCard = claim.goalId == null ? undefined : goalCards.get(claim.goalId.toString());
    const source = text.sources[claim.source as keyof typeof text.sources];
    const nameDescribesItem = claim.source === 'restock' || claim.source === 'relist';
    return <div className='goals-column goals-column--gap-quarter goals-align-start'>
        <p className='goals-body2'>{source}</p>
        {!nameDescribesItem && claim.name && <EntityLabel name={claim.name} entity={goalCard ? { kind: 'goal', id: goalCard } : undefined} />}
        {claim.itemId != null && <EntityLabel entity={{ kind: 'item', id: claim.itemId.toString() }}
            name={(nameDescribesItem ? claim.name : undefined) || fill(text.item, { id: claim.itemId })} />}
    </div>;
};

const Claims = ({ data, goalCards, choice, onChoose }: { data: GoldCommitment; goalCards: GoldGoalCards } & SectionChoice) => {
    const { text, age, range, fill } = useGoldLabels();
    const names = new Map(data.characters.map(character => [character.id.toString(), character.name]));
    if (data.claims.length === 0) return <>
        <h3 className='goals-display3'>{text.claims}</h3>
        <p className='goals-body goals-secondary'>{text.noClaims}</p>
    </>;
    return <FoldedSection title={fill(text.claimsWithCount, { count: data.claims.length })} level='h3' choice={choice} onChoose={onChoose}>
            <NativeCardTable layout='brief' aria-label={text.claims}>
                <thead><tr>
                    {[text.scope, text.claim, text.requested, text.counted, text.evidence].map(heading => <th key={heading} scope='col'>{heading}</th>)}
                </tr></thead>
                <tbody>{data.claims.map(claim => {
                    const owner = claim.characterId?.toString();
                    return <tr key={claim.id}>
                        <td>{owner ? names.get(owner) : claim.goalId ? text.account : text.unassigned}</td>
                        <th scope='row'><ClaimName claim={claim} goalCards={goalCards} /></th>
                        <td className='goals-table__gold'>{range(claim.amount)}</td>
                        <td className='goals-table__gold'>{range(claim.counted)}</td>
                        <td>{claim.evidence.map(input => <p key={input.source} className='goals-body2 goals-secondary'>
                            {text.inputs[input.source as keyof typeof text.inputs]}: {age(input.at,
                                input.source === 'price' || input.source === 'savedPrice' ? 'marketStale' : input.source === 'listing' ? 'marketFresh'
                                    : ['bags', 'bank', 'recipientBags', 'recipientBank'].includes(input.source) ? 'characterSection' : undefined)}
                        </p>)}</td>
                    </tr>;
                })}</tbody>
            </NativeCardTable>
    </FoldedSection>;
};

export const CommittedGoldPanel = ({ workspaceId, goalCards }: { workspaceId: string; goalCards: GoldGoalCards }) => {
    const { text, evidence } = useGoldLabels();
    const request = { workspaceId: Guid.parse(workspaceId) };
    const [result, refresh] = CommittedGoldInWorkspace.use(request);
    const data = result.data?.workspaceId?.toString() === workspaceId ? result.data : undefined;
    useScrollToAnchor(committedGoldAnchor);
    // Held above QueryState, so a refresh keeps what the user opened or closed.
    const [characterChoice, chooseCharacters] = useState<boolean>();
    const [claimChoice, chooseClaims] = useState<boolean>();
    return <Surface as='section' aria-labelledby={committedGoldAnchor} className='goals-panel'>
        <div className='goals-column goals-column--gap-1-5'>
            <h2 id={committedGoldAnchor} tabIndex={-1} className='goals-h2'>{text.title}</h2>
            <p className='goals-body goals-secondary'>{text.intro}</p>
            <p className='goals-body goals-secondary'>{text.rules}</p>
            <Button type='button' variant='ghost' size='small' className='goals-start' disabled={result.isPerforming} onClick={() => refresh(request)}>{text.refresh}</Button>
            <QueryState {...result} hasData={result.hasData} isEmpty={!data || (data.characters.length === 0 && data.claims.length === 0)} emptyMessage={text.empty}>
                {data && <>
                    {data.isDemo && <p className='goals-body2'>{evidence.demo}</p>}
                    <Positions data={data} choice={characterChoice} onChoose={chooseCharacters} />
                    <Claims data={data} goalCards={goalCards} choice={claimChoice} onChoose={chooseClaims} />
                    <p className='goals-body2 goals-secondary'>{text.limitations}</p>
                </>}
            </QueryState>
        </div>
    </Surface>;
};
