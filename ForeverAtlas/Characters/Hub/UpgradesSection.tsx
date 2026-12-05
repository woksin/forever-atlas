// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button, Paper, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { gearText } from '../../Progression/Gear/gearText';
import { GearUpgradesForCharacter } from '../../Progression/Gear/UpgradeAdvisor/Comparing/Comparing';
import { itemLabel, scoreLabel } from '../../Progression/Gear/UpgradeAdvisor/Comparing/UpgradeAdvisorTab';
import { HubProps, HubRows } from './HubSection';

export const UpgradesSection = ({ workspaceId, characterId }: HubProps) => {
    const { hub: { upgrades: text } } = useTranslation(charactersText);
    const { advisor } = useTranslation(gearText);
    const format = useMessageFormat();
    const [query] = GearUpgradesForCharacter.use({ workspaceId: Guid.parse(workspaceId), characterId: Guid.parse(characterId) });
    const overview = query.data[0];
    const upgrades = (overview?.slots ?? []).flatMap(slot => slot.candidates.flatMap(candidate =>
        candidate.delta == null ? [] : [{ slot: slot.name, candidate, delta: candidate.delta }]))
        .sort((a, b) => b.delta - a.delta).slice(0, 3);
    const message = overview?.hasWeights ? text.noScored
        : overview?.scaleId == null ? text.assignScale : text.noWeights;
    return (
        <Paper component='section' variant='outlined' sx={{ p: { xs: 1.5, sm: 2 }, display: 'grid', gap: 1, alignContent: 'start' }}>
            <Typography variant='h6' component='h2'>{text.title}</Typography>
            <QueryState {...query} isEmpty={upgrades.length === 0} emptyMessage={message}>
                <HubRows label={text.ariaLabel}>
                    {upgrades.map(({ slot, candidate, delta }, index) => (
                        <Typography component='li' variant='body2' key={`${slot}-${candidate.item.itemId}-${index}`}>
                            {slot}: {itemLabel(candidate.item, advisor.itemFallback)} · +{scoreLabel(delta, advisor.unknown)} · {String(candidate.owner)} / {candidate.location}
                            {' · '}{candidate.holdingEvidence.freshness === 'stale' && text.stale}{formatRelative(candidate.holdingEvidence.observedAt ?? undefined, undefined, format.locale)}
                            {candidate.mayBeSoulbound && text.soulbound}
                        </Typography>
                    ))}
                </HubRows>
            </QueryState>
            <Button component={RouterLink} to={`/progression?tab=upgrades&character=${encodeURIComponent(characterId)}`} size='small' sx={{ justifySelf: 'start' }}>
                {text.open}
            </Button>
        </Paper>
    );
};
