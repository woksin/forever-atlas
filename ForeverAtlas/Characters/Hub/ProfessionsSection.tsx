// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { MatrixForWorkspace } from '../../Professions/Matrix/Overview/Overview';
import { formatInstant } from '../../Farming/money';
import { freshnessOf } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Profession skill and cooldown readiness for this character. Recipes and cooldown lengths come from the synthetic catalog. */
export const ProfessionsSection = ({ characterId, workspaceId }: HubProps) => {
    const [result] = MatrixForWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const data = result.hasData ? result.data : undefined;
    const mine = data?.characters.find(character => character.characterId.toString() === characterId);
    const professions = mine?.professions ?? [];
    const cooldowns = (data?.cooldowns ?? []).filter(cooldown => cooldown.characterId.toString() === characterId);
    // Skill entered by hand counts as data even when the import never saw professions.
    const freshness = professions.length > 0 && !mine?.importObservedAt ? 'fresh' : freshnessOf(mine?.importObservedAt, mine?.importCompleteness);
    return (
        <HubSection
            title='Professions'
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshness}
            observedAt={mine?.importObservedAt ?? undefined}
            howToImport='No professions were imported. Open your profession windows with the addon enabled, or enter skill on the Professions page.'
            link={{ to: `/professions?character=${characterId}`, label: 'Open Professions' }}>
            <HubRows label='Professions'>
                {professions.slice(0, top).map(profession => (
                    <li key={profession.professionKey}>{profession.professionKey}: {profession.skill}{profession.maxSkill ? ` / ${profession.maxSkill}` : ''}</li>
                ))}
            </HubRows>
            {cooldowns.length > 0 && (
                <HubRows label='Cooldowns'>
                    {cooldowns.slice(0, top).map(cooldown => (
                        <li key={`${cooldown.professionKey}:${cooldown.cooldownGroup}`}>
                            {cooldown.cooldownGroup}: {cooldown.status === 'ready' ? 'ready' : cooldown.status === 'waiting' ? `ready ${formatInstant(cooldown.readyAt)}` : 'unknown'}
                        </li>
                    ))}
                </HubRows>
            )}
        </HubSection>
    );
};
