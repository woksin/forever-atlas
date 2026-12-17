// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { MatrixForWorkspace } from '../../Professions/Matrix/Overview/Overview';
import { SkillPaceForWorkspace } from '../../Professions/Pace/SkillPace';
import { SkillPaceLine } from '../../Professions/Pace/SkillPaceLine';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { freshnessOf } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Profession skill and cooldown readiness for this character. Recipes and cooldown lengths come from the synthetic catalog. */
export const ProfessionsSection = ({ characterId, workspaceId }: HubProps) => {
    const { hub } = useTranslation(charactersText);
    const text = hub.professions;
    const unknownTime = hub.unknownTime;
    const format = useMessageFormat();
    const workspace = Guid.parse(workspaceId);
    const [result] = MatrixForWorkspace.use({ workspaceId: workspace });
    const [pace] = SkillPaceForWorkspace.use({ workspaceId: workspace });
    const paceReady = pace.isReady && pace.hasData;
    const characterPace = paceReady ? pace.data.find(row => row.characterId.toString() === characterId) : undefined;
    const data = result.isReady && result.hasData ? result.data : undefined;
    const mine = data?.characters.find(character => character.characterId.toString() === characterId);
    const professions = mine?.professions ?? [];
    const cooldowns = (data?.cooldowns ?? []).filter(cooldown => cooldown.characterId.toString() === characterId);
    // Skill entered by hand counts as data even when the import never saw professions.
    const freshness = professions.length > 0 && !mine?.importObservedAt ? 'fresh' : freshnessOf(mine?.importObservedAt, mine?.importCompleteness);
    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshness}
            observedAt={mine?.importObservedAt ?? undefined}
            howToImport={text.howToImport}
            link={{ to: `/professions?character=${characterId}`, label: text.open }}>
            <HubRows label={text.title}>
                {professions.slice(0, top).map(profession => (
                    <li key={profession.professionKey}>
                        {format.fill(text.skill, { profession: profession.professionKey, skill: profession.skill })}{profession.maxSkill ? format.fill(text.skillMax, { max: profession.maxSkill }) : ''}
                        {paceReady && <SkillPaceLine character={characterPace} professionKey={profession.professionKey} />}
                    </li>
                ))}
            </HubRows>
            {cooldowns.length > 0 && (
                <HubRows label={text.cooldowns}>
                    {cooldowns.slice(0, top).map(cooldown => (
                        <li key={`${cooldown.professionKey}:${cooldown.cooldownGroup}`}>
                            {format.fill(text.cooldown, { group: cooldown.cooldownGroup, status: cooldown.status === 'ready' ? text.ready : cooldown.status === 'waiting' ? format.fill(text.readyAt, { time: cooldown.readyAt ? format.instant(cooldown.readyAt) : unknownTime }) : text.unknown })}
                        </li>
                    ))}
                </HubRows>
            )}
        </HubSection>
    );
};
