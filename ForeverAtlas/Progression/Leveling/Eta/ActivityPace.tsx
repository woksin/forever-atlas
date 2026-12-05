// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Typography } from '@mui/material';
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
        <Box sx={{ display: 'grid', gap: 0.5 }}>
            <Typography component='h3' variant='subtitle1'>{text.title}</Typography>
            {pace ? (
                <>
                    <Typography variant='caption' color='text.secondary'>{fill(text.latest, { time: instant(pace.latestGainAt) })}</Typography>
                    <Box component='ul' sx={{ my: 0, pl: 2.5 }}>
                        {pace.activities.map(({ cause, range }) => {
                            const rate = range.minimumPerHour != null && range.maximumPerHour != null
                                ? fill(text.rate, { range: formatRange(number.format(range.minimumPerHour), number.format(range.maximumPerHour), locale) })
                                : text.insufficient;
                            return <Typography key={cause} component='li' variant='body2'>
                                {fill(text.activityRow, { cause: causes[cause], rate, count: range.sampleCount })}
                            </Typography>;
                        })}
                    </Box>
                    <Typography variant='caption' color='text.secondary'>{text.method}</Typography>
                    {next && <Typography variant='body2'>
                        {fill(text.next, {
                            time: instant(next.barObservedAt), count: next.sampleCount,
                            range: formatRange(duration(next.minimumSeconds), duration(next.maximumSeconds), locale),
                        })}
                    </Typography>}
                </>
            ) : <Typography variant='body2' color='text.secondary'>{text.empty}</Typography>}
        </Box>
    );
};
