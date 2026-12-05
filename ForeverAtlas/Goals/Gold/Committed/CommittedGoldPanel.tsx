// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';
import { useLocation } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Paper, Stack, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { designText } from '../../../Design/designText';
import { type EvidenceSource, formatRange, isOlderThanLimit } from '../../../Design/evidence';
import { completenessLabel, formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { panelPadding } from '../../../Design/responsive';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import type { EntityRef } from '../../../Layout/Cards/entityDestinations';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CommittedGoldInWorkspace, type GoldClaim, type GoldCommitment, type GoldCommitmentPosition, type GoldCopperRange } from './Committed';
import { committedGoldAnchor, committedGoldText } from './committedGoldText';

type GoldGoalCards = ReadonlyMap<string, string>;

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
        <TableCell>
            {position.observedCopper == null ? evidence.unknown : copper(position.observedCopper)}
            {position.oldestGoldAt && <Typography variant='body2' color='text.secondary'>
                {fill(text.oldest, { age: age(position.oldestGoldAt, 'characterSection') })}
            </Typography>}
            <Typography variant='body2' color='text.secondary'>{fill(text.excluded, { count: position.unknownBalances })}</Typography>
        </TableCell>
        <TableCell>
            {range(position.counted)}
            {position.unpricedClaims > 0 && <Typography variant='body2' color='text.secondary'>
                {fill(text.priceGaps, { count: position.unpricedClaims })}
            </Typography>}
        </TableCell>
        <TableCell>{range(position.overlap)}</TableCell>
        <TableCell>{range(position.free)}</TableCell>
        <TableCell><Typography variant='body2' color={(position.overCommitted?.low ?? 0) > 0 ? 'error.main' : 'text.primary'}>
            {range(position.overCommitted)}
        </Typography></TableCell>
    </>;
};

const EntityLabel = ({ name, entity }: { name: string; entity?: EntityRef }) => <Typography component='span' variant='body2'>
    {name}{entity && <EntityCardTrigger entity={entity} name={name} />}
</Typography>;

const Positions = ({ data }: { data: GoldCommitment }) => {
    const { text, age, locale } = useGoldLabels();
    return <TableContainer><CardTable size='small' aria-label={text.title}>
        <TableHead><TableRow>
            {[text.scope, text.observed, text.counted, text.overlap, text.free, text.over].map(heading => <TableCell key={heading} scope='col'>{heading}</TableCell>)}
        </TableRow></TableHead>
        <TableBody>
            <TableRow><TableCell component='th' scope='row'>{text.account}</TableCell><PositionCells position={data.account} /></TableRow>
            {data.characters.map(character => <TableRow key={character.id.toString()}>
                <TableCell component='th' scope='row'>
                    <EntityLabel entity={{ kind: 'character', id: character.id.toString() }} name={character.name} />
                    {character.position.observedCopper == null && <Typography variant='body2' color='text.secondary'>
                        {completenessLabel(character.completeness, locale)} · {age(character.goldAt, 'characterSection')}
                    </Typography>}
                </TableCell>
                <PositionCells position={character.position} />
            </TableRow>)}
        </TableBody>
    </CardTable></TableContainer>;
};

const ClaimName = ({ claim, goalCards }: { claim: GoldClaim; goalCards: GoldGoalCards }) => {
    const { text, fill } = useGoldLabels();
    const goalCard = claim.goalId == null ? undefined : goalCards.get(claim.goalId.toString());
    const source = text.sources[claim.source as keyof typeof text.sources];
    const nameDescribesItem = claim.source === 'restock' || claim.source === 'relist';
    return <Stack spacing={0.25} alignItems='flex-start'>
        <Typography variant='body2'>{source}</Typography>
        {!nameDescribesItem && claim.name && <EntityLabel name={claim.name} entity={goalCard ? { kind: 'goal', id: goalCard } : undefined} />}
        {claim.itemId != null && <EntityLabel entity={{ kind: 'item', id: claim.itemId.toString() }}
            name={(nameDescribesItem ? claim.name : undefined) || fill(text.item, { id: claim.itemId })} />}
    </Stack>;
};

const Claims = ({ data, goalCards }: { data: GoldCommitment; goalCards: GoldGoalCards }) => {
    const { text, age, range } = useGoldLabels();
    const names = new Map(data.characters.map(character => [character.id.toString(), character.name]));
    return <>
        <Typography variant='h3' component='h3'>{text.claims}</Typography>
        {data.claims.length === 0 ? <Typography color='text.secondary'>{text.noClaims}</Typography>
            : <TableContainer><CardTable size='small' aria-label={text.claims}>
                <TableHead><TableRow>
                    {[text.scope, text.claim, text.requested, text.counted, text.evidence].map(heading => <TableCell key={heading} scope='col'>{heading}</TableCell>)}
                </TableRow></TableHead>
                <TableBody>{data.claims.map(claim => {
                    const owner = claim.characterId?.toString();
                    return <TableRow key={claim.id}>
                        <TableCell>{owner ? names.get(owner) : claim.goalId ? text.account : text.unassigned}</TableCell>
                        <TableCell component='th' scope='row'><ClaimName claim={claim} goalCards={goalCards} /></TableCell>
                        <TableCell>{range(claim.amount)}</TableCell>
                        <TableCell>{range(claim.counted)}</TableCell>
                        <TableCell>{claim.evidence.map(input => <Typography key={input.source} variant='body2' color='text.secondary'>
                            {text.inputs[input.source as keyof typeof text.inputs]}: {age(input.at,
                                input.source === 'price' || input.source === 'savedPrice' ? 'marketStale' : input.source === 'listing' ? 'marketFresh'
                                    : ['bags', 'bank', 'recipientBags', 'recipientBank'].includes(input.source) ? 'characterSection' : undefined)}
                        </Typography>)}</TableCell>
                    </TableRow>;
                })}</TableBody>
            </CardTable></TableContainer>}
    </>;
};

export const CommittedGoldPanel = ({ workspaceId, goalCards }: { workspaceId: string; goalCards: GoldGoalCards }) => {
    const { text, evidence } = useGoldLabels();
    const request = { workspaceId: Guid.parse(workspaceId) };
    const [result, refresh] = CommittedGoldInWorkspace.use(request);
    const data = result.data?.workspaceId?.toString() === workspaceId ? result.data : undefined;
    const heading = useRef<HTMLHeadingElement>(null);
    const location = useLocation();
    useEffect(() => {
        if (location.hash === `#${committedGoldAnchor}`) heading.current?.focus();
    }, [location.hash, workspaceId]);
    return <Paper component='section' variant='outlined' aria-labelledby={committedGoldAnchor} sx={{ p: panelPadding }}>
        <Stack spacing={1.5}>
            <Typography id={committedGoldAnchor} ref={heading} tabIndex={-1} variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <Typography color='text.secondary'>{text.rules}</Typography>
            <Button size='small' sx={{ alignSelf: 'flex-start' }} disabled={result.isPerforming} onClick={() => refresh(request)}>{text.refresh}</Button>
            <QueryState {...result} isEmpty={!data || (data.characters.length === 0 && data.claims.length === 0)} emptyMessage={text.empty}>
                {data && <>
                    {data.isDemo && <Typography variant='body2'>{evidence.demo}</Typography>}
                    <Positions data={data} />
                    <Claims data={data} goalCards={goalCards} />
                    <Typography variant='body2' color='text.secondary'>{text.limitations}</Typography>
                </>}
            </QueryState>
        </Stack>
    </Paper>;
};
