// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { CharacterFilterSelect } from '../../Characters/Filter/CharacterFilterSelect';
import { useCharacterFilter } from '../../Characters/Filter/useCharacterFilter';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useCharacterNames } from '../../Farming/useCharacterNames';
import { agendaText } from '../agendaText';
import { InstanceTracker } from '../Instances/InstanceTracker';
import { AgendaSectionPage } from '../Navigation/AgendaSectionPage';
import { RealmClockSection } from '../RealmClock/Reading/RealmClock';
import { RegionalResets } from '../Resets/Upcoming/RegionalResets';
import { useNow } from '../useNow';
import { WorldBuffsSection } from '../WorldBuffs/WorldBuffsSection';
import { BossAttemptsPanel } from './BossAttempts/BossAttemptsPanel';
import { LockoutMatrixPanel } from './Matrix/LockoutMatrixPanel';

const Lockouts = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const id = Guid.parse(workspaceId);
    const [directory] = CharactersInWorkspace.use({ workspaceId: id });
    const characters = useCharacterNames(workspaceId);
    const filter = useCharacterFilter(characters);
    const now = useNow();
    const regions = useMemo(() => [...new Set(directory.data.map(character => character.region.toString()))], [directory.data]);

    return (
        <>
            <LockoutMatrixPanel workspaceId={id} now={now} />
            {!isDemo && <>
                <CharacterFilterSelect characters={characters} filter={filter} />
                <BossAttemptsPanel key={workspaceId} workspaceId={id} characterId={characters.options.find(option => option.id === filter.characterId)?.id}
                    characters={characters.options} />
            </>}
            <InstanceTracker workspaceId={workspaceId} characters={characters} now={now} />
            <WorldBuffsSection workspaceId={workspaceId} characters={characters} now={now} />
            <RealmClockSection workspaceId={workspaceId} now={now} />
            <RegionalResets regions={regions} now={now} />
        </>
    );
};

export const LockoutsPage = () => {
    const { sections } = useTranslation(agendaText);
    return (
        <AgendaSectionPage section='lockouts' title={sections.lockouts}>
            {(workspaceId, isDemo) => <Lockouts key={workspaceId} workspaceId={workspaceId} isDemo={isDemo} />}
        </AgendaSectionPage>
    );
};
