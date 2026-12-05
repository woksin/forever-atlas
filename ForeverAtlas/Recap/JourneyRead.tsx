// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { Guid } from '@cratis/fundamentals';
import { JourneyMoment } from '../Characters/Journey/JourneyMoment';
import { JourneyForCharacter } from '../Characters/Journey/Timeline/Timeline';

export type JourneyReadResult = { status: 'loading' | 'unavailable' } | { status: 'ready'; moments: JourneyMoment[] };

type Props = { id: Guid; report: (key: string, result: JourneyReadResult) => void };

/** Mount one existing timeline query per roster member so all hooks keep a fixed order. */
export const JourneyRead = ({ id, report }: Props) => {
    const [result] = JourneyForCharacter.use({ id });
    const { isReady, isSuccess, isAuthorized } = result;
    const moments = result.data?.moments;
    useEffect(() => {
        if (!isAuthorized || !isSuccess) report(id.toString(), { status: 'unavailable' });
        else if (!isReady) report(id.toString(), { status: 'loading' });
        else report(id.toString(), { status: 'ready', moments: moments ?? [] });
    }, [id, isReady, isSuccess, isAuthorized, moments, report]);
    return null;
};
