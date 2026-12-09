// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { gearText } from '../../Progression/Gear/gearText';
import { GearUpgradesForCharacter } from '../../Progression/Gear/UpgradeAdvisor/Comparing/Comparing';
import { itemLabel, scoreLabel } from '../../Progression/Gear/UpgradeAdvisor/Comparing/UpgradeAdvisorTab';
import { HubProps, HubRows } from './HubSection';
import './CharacterHub.css';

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
        <Surface as='section' className='hub-section hub-section--grid'>
            <h2 className='hub-section__title'>{text.title}</h2>
            <QueryState {...query} hasData={query.hasData} isEmpty={upgrades.length === 0} emptyMessage={message}>
                <HubRows label={text.ariaLabel}>
                    {upgrades.map(({ slot, candidate, delta }, index) => (
                        <li className='hub-rows__item' key={`${slot}-${candidate.item.itemId}-${index}`}>
                            {slot}: {itemLabel(candidate.item, advisor.itemFallback)} · +{scoreLabel(delta, advisor.unknown)} · {String(candidate.owner)} / {candidate.location}
                            {' · '}{candidate.holdingEvidence.freshness === 'stale' && text.stale}{formatRelative(candidate.holdingEvidence.observedAt ?? undefined, undefined, format.locale)}
                            {candidate.mayBeSoulbound && text.soulbound}
                        </li>
                    ))}
                </HubRows>
            </QueryState>
            <AtlasLinkButton to={`/progression?tab=upgrades&character=${encodeURIComponent(characterId)}`} size='small' variant='ghost' style={{ justifySelf: 'start' }}>
                {text.open}
            </AtlasLinkButton>
        </Surface>
    );
};
