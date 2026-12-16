// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { QueryState } from '../Design/QueryState';
import { formatRelative } from '../Design/format';
import type { FarmSessionView } from '../Farming/Sessions/Journal/Journal';
import { StorageCapacityForCharacter } from '../Inventory/Storage/Capacity';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { forecastBagsFull } from './bagFullForecast';
import { companionText } from './companionText';

interface CompanionBagForecastProps {
    session: FarmSessionView;
    activeSeconds: number;
    now: Date;
}

export const CompanionBagForecast = ({ session, activeSeconds, now }: CompanionBagForecastProps) => {
    const text = useTranslation(companionText);
    const format = useMessageFormat();
    const { characterId, workspaceId } = session;
    const [capacity] = StorageCapacityForCharacter.when(!!characterId).use(characterId ? { characterId, workspaceId } : undefined);
    if (!characterId) return <p className='companion-strip__detail'>{text.bagsUnknown}</p>;

    const bags = capacity.data.find(row => row.id.toString() === characterId.toString() &&
        row.workspaceId.toString() === workspaceId.toString())?.bags;
    const forecast = forecastBagsFull(bags, session.loot, activeSeconds, now);
    const summary = forecast ? format.fill(forecast.minutes === 0 ? text.bagsFull : text.bagsEstimate, {
        minutes: forecast.minutes,
        age: formatRelative(forecast.observedAt, now, format.locale),
    }) : text.bagsUnknown;

    return <QueryState {...capacity} hasData={capacity.hasData}>
        <p className='companion-strip__detail'>{summary}</p>
    </QueryState>;
};
