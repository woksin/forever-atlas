// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QuestLogForCharacter } from '../../Progression/Quests/Journal/Journal';
import { freshnessOf } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Completed quests from the observed journal and manual marks. Quest names come from the fixture catalog. */
export const QuestsSection = ({ characterId }: Pick<HubProps, 'characterId'>) => {
    const [result] = QuestLogForCharacter.use({ characterId: Guid.parse(characterId) });
    const log = result.data;
    const completed = (log?.entries ?? []).filter(entry => entry.countsAsComplete);
    const total = completed.length + (log?.observedCompletedOutsideCatalog ?? 0);
    return (
        <HubSection
            title='Quests'
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(log?.observedAt, log?.completeness)}
            observedAt={log?.observedAt}
            howToImport='No quest state was imported. Log in with the addon enabled and export again.'
            link={{ to: `/progression?tab=quests&character=${characterId}`, label: 'Open Quests' }}>
            <Typography variant='body2'>{total} completed{(log?.conflicts ?? 0) > 0 ? `, ${log?.conflicts} conflicting` : ''}.</Typography>
            <HubRows label='Completed quests'>
                {completed.slice(0, top).map(entry => <li key={entry.quest.toString()}>{entry.name}{entry.manuallyMarked ? ' (marked by you)' : ''}</li>)}
            </HubRows>
        </HubSection>
    );
};
