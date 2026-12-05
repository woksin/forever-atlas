// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Link as RouterLink, useParams } from 'react-router-dom';
import { Box, Button, Chip, Paper, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ForeverProgressionPanel } from '../../../Progression/ForeverMechanics/Observing/ForeverProgressionPanel';
import { CharacterById } from './Detail';
import { JourneyPanel } from '../../Journey/Timeline/JourneyPanel';
import { CharacterHubSections } from '../../Hub/CharacterHubSections';
import { freshnessOf } from '../../Hub/freshness';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { QueryState } from '../../../Design/QueryState';
import { formatCopper, formatRelative } from '../../../Design/format';

interface SectionCardProps {
    title: string;
    completeness?: SectionCompleteness;
    observedAt?: Date;
    detail?: ReactNode;
    howToRefresh: string;
}

const SectionCard = ({ title, completeness, observedAt, detail, howToRefresh }: SectionCardProps) => {
    const unknown = completeness === undefined || completeness === SectionCompleteness.unknown;
    const stale = !unknown && freshnessOf(observedAt, completeness) === 'stale';
    return (
        <Paper variant='outlined' sx={{ p: 2, flex: '1 1 260px' }}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
                <Typography variant='h6' component='h2'>{title}</Typography>
                <Box sx={{ display: 'flex', gap: 0.5 }}>
                    {stale && <Chip size='small' color='warning' label='Stale' />}
                    <CompletenessChip completeness={completeness} />
                </Box>
            </Box>
            <Typography variant='body2' color='text.secondary'>Observed: {observedAt ? formatRelative(observedAt) : 'Never'}</Typography>
            {detail && <Typography variant='body2' sx={{ mt: 0.5 }}>{detail}</Typography>}
            {unknown && <Typography variant='body2' color='text.secondary' sx={{ mt: 1 }}>{howToRefresh}</Typography>}
        </Paper>
    );
};

export const CharacterDetailPage = () => {
    const { id } = useParams();
    const [result] = CharacterById.when(!!id).use(id ? { id: Guid.parse(id) } : undefined);
    const c = result.data;

    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Button component={RouterLink} to='/characters' sx={{ alignSelf: 'flex-start' }}>← Characters</Button>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!c || !c.name} emptyMessage='Character not found.'>
                {c && (
                    <>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, flexWrap: 'wrap' }}>
                            <Typography variant='h1' component='h1'>{c.name}</Typography>
                            {c.isDemo && <Chip size='small' color='warning' label='DEMO DATA' />}
                        </Box>
                        <Typography color='text.secondary'>
                            {[c.level != null ? `Level ${c.level}` : 'Level unknown', c.race, c.class, c.faction].filter(Boolean).join(' · ')} — {c.region} · {c.ruleset} — last observed {formatRelative(c.lastObservedAt)}
                        </Typography>
                        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                            {[['gear', 'Gear'], ['leveling', 'Leveling'], ['quests', 'Quests & attunements'], ['reputation', 'Reputation'], ['training', 'Training']].map(([tab, text]) => (
                                <Button key={tab} size='small' variant='outlined' component={RouterLink} to={`/progression?tab=${tab}&character=${c.id}`}>{text}</Button>
                            ))}
                        </Box>
                        <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
                            <SectionCard title='Bags' completeness={c.bags?.completeness} observedAt={c.bags?.observedAt} detail={c.bags?.items ? `${c.bags.items.length} item stacks${c.bags.source ? ` · ${c.bags.source}` : ''}` : undefined} howToRefresh='Log in with the addon and open your bags to record them.' />
                            <SectionCard title='Bank' completeness={c.bank?.completeness} observedAt={c.bank?.observedAt} detail={c.bank?.items ? `${c.bank.items.length} item stacks${c.bank.source ? ` · ${c.bank.source}` : ''}` : undefined} howToRefresh='Open the bank at a banker with the addon enabled, then re-export.' />
                            <SectionCard title='Equipment' completeness={c.equipment?.completeness} observedAt={c.equipment?.observedAt} detail={c.equipment ? `${c.equipment.slots.length} equipped items` : undefined} howToRefresh='Log in with the addon enabled to record equipped gear.' />
                            <SectionCard title='Professions' completeness={c.professions?.completeness} observedAt={c.professions?.observedAt} detail={c.professions ? `${c.professions.skills.length} professions` : undefined} howToRefresh='Open your profession windows with the addon enabled.' />
                            <SectionCard title='Currency' completeness={c.currency?.completeness} observedAt={c.currency?.observedAt} detail={c.currency?.copper != null ? formatCopper(c.currency.copper) : undefined} howToRefresh='Log in with the addon enabled to record money.' />
                        </Box>
                        <Box><Button size='small' component={RouterLink} to='/settings/coverage'>Data coverage</Button></Box>
                        <CharacterHubSections characterId={c.id.toString()} workspaceId={c.workspaceId.toString()} characterName={c.name.toString()} />
                        <ForeverProgressionPanel characterId={c.id} />
                        <JourneyPanel characterId={c.id.toString()} workspaceId={c.workspaceId.toString()} isDemo={c.isDemo} />
                    </>
                )}
            </QueryState>
        </Box>
    );
};
