// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, AlertTitle, Stack, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { useBrowserOnline } from '../../../Design/useBrowserOnline';
import { useNow } from '../../../Agenda/useNow';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatRelative } from '../../../Design/format';
import { marketText } from '../../marketText';
import { RefreshSourceButton } from '../Refreshing/RefreshSourceButton';
import { DegradedSource, DegradedSources } from './DegradedMode';
import { degradedModeText } from './degradedModeText';

const FeedStatus = ({ source, online, now }: { source: DegradedSource; online: boolean; now: Date }) => {
    const text = useTranslation(degradedModeText);
    const format = useMessageFormat();
    const { freshness } = useTranslation(marketText);
    const feeds = source.feeds.filter(feed => !online || feed.isUnavailable);
    const manualAvailable = source.manualRetryAt && new Date(source.manualRetryAt) <= now;
    return <Stack spacing={0.5}>
        <Typography variant='subtitle2'>{source.name}</Typography>
        {feeds.length === 0 && <Typography variant='body2'>{text.noEvidence}</Typography>}
        {feeds.map(feed => <Stack key={feed.marketKey} direction='row' spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
            <Typography variant='body2'>{feed.marketKey}</Typography>
            <Typography variant='body2'>{feed.lastDataAt
                ? format.fill(freshness.observed, { time: formatRelative(feed.lastDataAt, now, format.locale) }) : freshness.neverObserved}</Typography>
        </Stack>)}
        {source.isUnavailable && <Typography variant='body2'>
            {source.nextRetryAt ? format.fill(text.nextRetry, { time: format.dateTime(source.nextRetryAt) }) : text.manualOnly}
            {source.nextRetryAt && new Date(source.nextRetryAt) <= now ? ` ${text.retryDue}` : null}
        </Typography>}
        {source.manualRetryAt && <>
            {!manualAvailable && <Typography variant='body2'>{format.fill(text.manualAvailableAt, { time: format.dateTime(source.manualRetryAt) })}</Typography>}
            <RefreshSourceButton providerId={source.id} label={text.retry} disabled={!manualAvailable} />
        </>}
    </Stack>;
};

/** One connectivity and provider status map across the app, independent of the selected route. */
export const DegradedModeBanner = () => {
    const text = useTranslation(degradedModeText);
    const online = useBrowserOnline();
    const [result] = DegradedSources.use();
    const sources = result.hasData ? result.data.filter(source => !online || source.isUnavailable) : [];
    const now = useNow();
    if (online && sources.length === 0) return null;

    return <Alert severity='warning' className='atlas-no-print' sx={{ mb: 2 }}>
        <AlertTitle>{online ? text.outage : text.offline}</AlertTitle>
        <Stack spacing={1}>
            <Typography variant='body2'>{text.local}</Typography>
            <Typography variant='body2'>{text.cached} {online ? text.outageAdvice : text.offlineAdvice}</Typography>
            <Typography variant='body2'>{online ? text.unavailable : text.unavailableOffline}</Typography>
            {sources.map(source => <FeedStatus key={source.id} source={source} online={online} now={now} />)}
            <Link to='/market?tab=sources'>{text.sources}</Link>
        </Stack>
    </Alert>;
};
