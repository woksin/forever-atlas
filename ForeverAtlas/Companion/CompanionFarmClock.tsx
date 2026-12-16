// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { useNow } from '../Agenda/useNow';
import { QueryState } from '../Design/QueryState';
import { formatOptionalCopper } from '../Farming/money';
import { FarmSessionState } from '../Farming/Sessions/FarmSessionState';
import { SessionsInWorkspace, type FarmSessionView } from '../Farming/Sessions/Journal/Journal';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { CompanionBagForecast } from './CompanionBagForecast';
import { CompanionSessionTarget } from './CompanionSessionTarget';
import { activeSessionSeconds, sessionCopperPerHour } from './companionSessionRate';
import { companionText } from './companionText';
import './CompanionStrip.css';

const SessionClockAndYield = ({ session }: { session: FarmSessionView }) => {
    const now = useNow(1000);
    const locale = useLocale()?.formatLocale;
    const text = useTranslation(companionText);
    const format = useMessageFormat();
    const seconds = activeSessionSeconds(session.startedAt, session.pausedAt, session.inactiveSeconds, now);
    const digits = new Intl.NumberFormat(locale, { minimumIntegerDigits: 2, useGrouping: false });
    const clock = [Math.floor(seconds / 3600), Math.floor(seconds / 60) % 60, seconds % 60].map(value => digits.format(value)).join(':');
    const estimate = session.runningYield;
    const rate = estimate ? sessionCopperPerHour(estimate.gainedCopper, seconds, estimate.minimumRateSeconds) : undefined;

    return <>
        <p role='timer' aria-labelledby='strip-session' className='companion-strip__clock'>{clock}</p>
        {estimate && <>
            <p className='companion-strip__text'>{format.fill(text.sessionGained, { amount: formatOptionalCopper(estimate.gainedCopper, '—', locale) })}</p>
            <p className='companion-strip__text'>{format.fill(text.sessionRate, { amount: formatOptionalCopper(rate, '—', locale) })}</p>
            {rate === undefined && <p className='companion-strip__detail'>{text.sessionNotEnoughData}</p>}
            {estimate.includesSamplePrices && <p className='companion-strip__detail'>{text.sessionSamplePrices}</p>}
            {estimate.excludesUnpricedLoot && <p className='companion-strip__detail'>{text.sessionUnpricedLoot}</p>}
        </>}
        <CompanionBagForecast session={session} activeSeconds={seconds} now={now} />
    </>;
};

export const CompanionFarmClock = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(companionText);
    const [sessions] = SessionsInWorkspace.use({ workspaceId });
    const characters = useCharacterNames(workspaceId.toString());
    // The journal supplies newest sessions first. Never present a fixture as a running clock.
    const session = sessions.data.find(row => row.workspaceId.toString() === workspaceId.toString() &&
        (row.state === FarmSessionState.active || row.state === FarmSessionState.paused) && !row.isSample);

    return <section aria-labelledby='strip-session' className='companion-strip__section'>
        <h2 id='strip-session' className='companion-strip__heading'>{text.clock}</h2>
        <QueryState {...sessions} hasData={sessions.hasData} isEmpty={!session} emptyMessage={text.noSession}>
            {session && <>
                <SessionClockAndYield session={session} />
                <p className='companion-strip__detail'>
                    {characters.nameOf(session.characterId)}{session.state === FarmSessionState.paused && ` · ${text.paused}`}
                </p>
                {session.runningYield && <CompanionSessionTarget
                    key={`${workspaceId}:${session.id}`}
                    storageKey={`forever-atlas.strip-target.${workspaceId}.${session.id}`}
                    gainedCopper={session.runningYield.gainedCopper}
                />}
            </>}
        </QueryState>
    </section>;
};
