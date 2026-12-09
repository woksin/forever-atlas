// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { AtlasLink } from '../../../Design/AtlasLink';
import { useBrowserOnline } from '../../../Design/useBrowserOnline';
import { useNow } from '../../../Agenda/useNow';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatRelative } from '../../../Design/format';
import { marketText } from '../../marketText';
import { RefreshSourceButton } from '../Refreshing/RefreshSourceButton';
import { DegradedSource, DegradedSources } from './DegradedMode';
import { degradedModeText } from './degradedModeText';
import '../SourcesViews.css';

const FeedStatus = ({ source, online, now }: { source: DegradedSource; online: boolean; now: Date }) => {
    const text = useTranslation(degradedModeText);
    const format = useMessageFormat();
    const { freshness } = useTranslation(marketText);
    const feeds = source.feeds.filter(feed => !online || feed.isUnavailable);
    const manualAvailable = source.manualRetryAt && new Date(source.manualRetryAt) <= now;
    return <div className='sources-stack sources-stack--tight'>
        <h4 className='sources-subheading'>{source.name}</h4>
        {feeds.length === 0 && <p className='sources-text'>{text.noEvidence}</p>}
        {feeds.map(feed => <div key={feed.marketKey} className='sources-row'>
            <span>{feed.marketKey}</span>
            <span>{feed.lastDataAt
                ? format.fill(freshness.observed, { time: formatRelative(feed.lastDataAt, now, format.locale) }) : freshness.neverObserved}</span>
        </div>)}
        {source.isUnavailable && <p className='sources-text'>
            {source.nextRetryAt ? format.fill(text.nextRetry, { time: format.dateTime(source.nextRetryAt) }) : text.manualOnly}
            {source.nextRetryAt && new Date(source.nextRetryAt) <= now ? ` ${text.retryDue}` : null}
        </p>}
        {source.manualRetryAt && <>
            {!manualAvailable && <p className='sources-text'>{format.fill(text.manualAvailableAt, { time: format.dateTime(source.manualRetryAt) })}</p>}
            <RefreshSourceButton providerId={source.id} label={text.retry} disabled={!manualAvailable} />
        </>}
    </div>;
};

/** One connectivity and provider status map across the app, independent of the selected route. */
export const DegradedModeBanner = () => {
    const text = useTranslation(degradedModeText);
    const online = useBrowserOnline();
    const [result] = DegradedSources.use();
    const sources = result.isReady && result.hasData ? result.data.filter(source => !online || source.isUnavailable) : [];
    const now = useNow();
    if (online && sources.length === 0) return null;

    return <div role='alert' className='atlas-no-print sources-banner'>
        <Message severity='warn' live={false}>
            <div className='sources-stack'>
                <h3 className='sources-subheading'>{online ? text.outage : text.offline}</h3>
                <p className='sources-text'>{text.local}</p>
                <p className='sources-text'>{text.cached} {online ? text.outageAdvice : text.offlineAdvice}</p>
                <p className='sources-text'>{online ? text.unavailable : text.unavailableOffline}</p>
                {sources.map(source => <FeedStatus key={source.id} source={source} online={online} now={now} />)}
                <AtlasLink to='/market?tab=sources'>{text.sources}</AtlasLink>
            </div>
        </Message>
    </div>;
};
