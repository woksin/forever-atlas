// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Advice } from '../../Today/Advice/Current/adviceTypes';
import { useAdviceNote } from '../../Today/Advice/useAdviceNote';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { labelOf, todayText } from '../../Today/todayText';
import { charactersText } from '../charactersText';
import { HubRows, HubSection } from './HubSection';

const top = 3;

/** The best-ranked Today recommendations for this character. Advice is computed on read; it has no import time of its own. */
export const TodaySection = ({ characterId, data, isLoading }: { characterId: string; data?: Advice; isLoading: boolean }) => {
    const { kind: kindLabels } = useTranslation(todayText);
    const { hub: { today: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const note = useAdviceNote();
    const mine = (data?.activities ?? []).filter(activity => activity.characterId?.toString() === characterId).slice(0, top);
    return (
        <HubSection
            title={text.title}
            isLoading={isLoading}
            freshness={mine.length > 0 ? 'fresh' : 'none'}
            observedAt={data?.evaluatedAt}
            howToImport={text.howToImport}
            link={{ to: `/today?character=${encodeURIComponent(characterId)}`, label: text.open }}>
            <HubRows label={text.recommendations}>
                {mine.map(activity => (
                    <li key={activity.key}>{format.fill(text.row, { title: note(activity.title), kind: labelOf(kindLabels, activity.kind), eligibility: activity.eligibility, stale: activity.hasStaleInputs ? text.staleInputs : '' })}</li>
                ))}
            </HubRows>
            {mine.length > 0 && <span className='hub-section__caption'>{format.fill(text.ranked, { time: data?.evaluatedAt ? format.time(data.evaluatedAt) : text.unknownTime })}</span>}
        </HubSection>
    );
};
