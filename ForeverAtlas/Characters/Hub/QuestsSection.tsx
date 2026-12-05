// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QuestLogForCharacter } from '../../Progression/Quests/Journal/Journal';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { freshnessOf } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Completed quests from the observed journal and manual marks. Quest names come from the fixture catalog. */
export const QuestsSection = ({ characterId }: Pick<HubProps, 'characterId'>) => {
    const { hub: { quests: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const [result] = QuestLogForCharacter.use({ characterId: Guid.parse(characterId) });
    const log = result.data;
    const completed = (log?.entries ?? []).filter(entry => entry.countsAsComplete);
    const total = completed.length + (log?.observedCompletedOutsideCatalog ?? 0);
    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(log?.observedAt, log?.completeness)}
            observedAt={log?.observedAt}
            howToImport={text.howToImport}
            link={{ to: `/progression?tab=quests&character=${characterId}`, label: text.open }}>
            <Typography variant='body2'>{(log?.conflicts ?? 0) > 0 ? format.fill(text.completedConflicts, { count: total, conflicts: log?.conflicts ?? 0 }) : format.fill(text.completed, { count: total })}</Typography>
            <HubRows label={text.ariaLabel}>
                {completed.slice(0, top).map(entry => <li key={entry.quest.toString()}>{entry.name}{entry.manuallyMarked ? text.marked : ''}</li>)}
            </HubRows>
        </HubSection>
    );
};
