// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { CharacterFilterSelect } from '../../Characters/Filter/CharacterFilterSelect';
import { useCharacterFilter } from '../../Characters/Filter/useCharacterFilter';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { FoldedSection } from '../../Design/FoldedSection';
import { useScrollToAnchor } from '../../Design/useScrollToAnchor';
import { useCharacterNames } from '../../Farming/useCharacterNames';
import { agendaText } from '../agendaText';
import { InstanceCapSources } from '../Instances/InstanceCapSummary';
import { InstanceExitsInWorkspace } from '../Instances/Exits/Exits';
import { AccountCapsInWorkspace } from '../Instances/Observing/Observing';
import { HourlyCapInWorkspace } from '../Instances/Tracking/Tracking';
import { InstanceTracker } from '../Instances/InstanceTracker';
import { AgendaSectionPage } from '../Navigation/AgendaSectionPage';
import { RealmClockSection } from '../RealmClock/Reading/RealmClock';
import { RegionalResets } from '../Resets/Upcoming/RegionalResets';
import { useNow } from '../useNow';
import { WorldBuffsSection } from '../WorldBuffs/WorldBuffsSection';
import { BossAttemptsPanel } from './BossAttempts/BossAttemptsPanel';
import { LockoutMatrixPanel } from './Matrix/LockoutMatrixPanel';
import { WeeklyLockoutsInWorkspace } from './Matrix/Matrix';
import type { CapEstimate } from '../Instances/useInstanceCapText';

type CapScenario = CapEstimate['scenarios'][number];

const AboutLimits = ({ scenarios }: { scenarios: CapScenario[] }) => {
    const { instances: text } = useTranslation(agendaText);
    const [choice, setChoice] = useState<boolean>();
    if (scenarios.length === 0) return null;
    const unique = new Map(scenarios.map(rule => [JSON.stringify([rule.source, rule.sourceUrl, rule.entriesPerHour, rule.entriesPerDay]), rule]));
    return <FoldedSection title={text.aboutLimits} level='h2' choice={choice} onChoose={setChoice}>
        <InstanceCapSources scenarios={[...unique.values()]} />
    </FoldedSection>;
};

const Lockouts = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const id = Guid.parse(workspaceId);
    useScrollToAnchor();
    const [directory] = CharactersInWorkspace.use({ workspaceId: id });
    const [matrix] = WeeklyLockoutsInWorkspace.use({ workspaceId: id });
    const [instanceCounts] = HourlyCapInWorkspace.use({ workspaceId: id });
    const [accountCaps] = AccountCapsInWorkspace.use({ workspaceId: id });
    const [exits] = InstanceExitsInWorkspace.use({ workspaceId: id });
    const scenarios = [
        ...(matrix.isReady && matrix.hasData && matrix.isAuthorized && matrix.isSuccess ? matrix.data?.accountEntries ?? [] : []),
        ...(accountCaps.data ?? []),
        ...(instanceCounts.data ?? []),
    ].flatMap(entry => entry.estimate?.scenarios ?? []);
    if (exits.isAuthorized && exits.isSuccess && exits.hasData) {
        scenarios.push(...exits.data.flatMap(entry => entry.window?.rule ? [entry.window.rule] : []));
    }
    const characters = useCharacterNames(workspaceId);
    const filter = useCharacterFilter(characters);
    const now = useNow();
    const regions = useMemo(() => [...new Set(directory.data.map(character => character.region.toString()))], [directory.data]);

    return (
        <>
            <LockoutMatrixPanel query={matrix} now={now} />
            {!isDemo && <>
                <CharacterFilterSelect characters={characters} filter={filter} />
                <BossAttemptsPanel key={workspaceId} workspaceId={id} characterId={characters.options.find(option => option.id === filter.characterId)?.id}
                    characters={characters.options} />
            </>}
            <InstanceTracker workspaceId={workspaceId} characters={characters} now={now} result={instanceCounts} accountCaps={accountCaps} exits={exits} />
            <AboutLimits scenarios={scenarios} />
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
