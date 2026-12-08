// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { formatRange } from '../../../Design/evidence';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { XpGainCause } from '../../../Accounts/Import/XpGainCause';
import { formatPlayed } from '../formatPlayed';
import { levelingText } from '../levelingText';
import type { LevelingEta } from './Eta';
import { levelingEtaText } from './levelingEtaText';

export const ActivityPace = ({ eta }: { eta: LevelingEta }) => {
    const { activity: text, underMinute } = useTranslation(levelingEtaText);
    const { played } = useTranslation(levelingText);
    const { fill, instant, locale } = useMessageFormat();
    const pace = eta.activityPace;
    const next = eta.level == null || (eta.levelCap != null && eta.level >= eta.levelCap) ? undefined : pace?.nextLevel;
    const number = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
    const duration = (seconds: number) => seconds < 60 ? underMinute : formatPlayed(seconds, played);
    const causes: Record<XpGainCause, string> = {
        [XpGainCause.kill]: text.kill,
        [XpGainCause.quest]: text.quest,
        [XpGainCause.exploration]: text.exploration,
        [XpGainCause.other]: text.other,
        [XpGainCause.restedBonus]: text.restedBonus,
    };

    return (
        <div className='progression-stack progression-stack--tight'>
            <h3 className='progression-subheading'>{text.title}</h3>
            {pace ? (
                <>
                    <span className='progression-caption'>{fill(text.latest, { time: instant(pace.latestGainAt) })}</span>
                    <ul className='progression-list'>
                        {pace.activities.map(({ cause, range }) => {
                            const rate = range.minimumPerHour != null && range.maximumPerHour != null
                                ? fill(text.rate, { range: formatRange(number.format(range.minimumPerHour), number.format(range.maximumPerHour), locale) })
                                : text.insufficient;
                            return <li key={cause} className='progression-text progression-text--small'>
                                {fill(text.activityRow, { cause: causes[cause], rate, count: range.sampleCount })}
                            </li>;
                        })}
                    </ul>
                    <span className='progression-caption'>{text.method}</span>
                    {next && <p className='progression-text progression-text--small'>
                        {fill(text.next, {
                            time: instant(next.barObservedAt), count: next.sampleCount,
                            range: formatRange(duration(next.minimumSeconds), duration(next.maximumSeconds), locale),
                        })}
                    </p>}
                </>
            ) : <p className='progression-text progression-text--small progression-muted'>{text.empty}</p>}
        </div>
    );
};
