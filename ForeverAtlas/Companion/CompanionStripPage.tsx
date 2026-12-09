// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useSearchParams } from 'react-router-dom';
import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import { useNow } from '../Agenda/useNow';
import { useSelectedMarket } from '../Market/useSelectedMarket';
import { marketText } from '../Market/marketText';
import { isQuietTime } from '../Notifications/Delivery/isQuietTime';
import { NotificationDeliveryForWorkspace } from '../Notifications/Delivery/Preferences/Preferences';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CompanionAgenda } from './CompanionAgenda';
import { CompanionFarmClock } from './CompanionFarmClock';
import { CompanionPrices } from './CompanionPrices';
import { CompanionSearch } from './CompanionSearch';
import { companionText } from './companionText';
import './CompanionStrip.css';

const QuietHours = ({ workspaceId, now }: { workspaceId: Guid; now: Date }) => {
    const text = useTranslation(companionText);
    const [query] = NotificationDeliveryForWorkspace.use({ workspaceId });
    const policy = query.isAuthorized && query.isSuccess && query.data.find(row => row.id.toString() === workspaceId.toString());
    return policy && isQuietTime(policy, now) ? <p className='companion-strip__secondary'>{text.quiet}</p> : null;
};

const StripContent = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const text = useTranslation(companionText);
    const { page: marketMessages } = useTranslation(marketText);
    const { selected: market, isLoading, isFailed } = useSelectedMarket();
    const now = useNow();
    return <>
        {isDemo && <Tag value={text.demo} severity='warn' className='companion-strip__demo' />}
        <QuietHours workspaceId={workspaceId} now={now} />
        <CompanionAgenda workspaceId={workspaceId} now={now} />
        <CompanionFarmClock workspaceId={workspaceId} />
        <CompanionSearch workspaceId={workspaceId} marketKey={market?.key} />
        {market ? <CompanionPrices key={market.key} workspaceId={workspaceId} market={market} now={now} isDemo={isDemo} /> : (
            <section aria-labelledby='strip-prices' className='companion-strip__section'>
                <h2 id='strip-prices' className='companion-strip__heading'>{text.prices}</h2>
                <p role='status' className='companion-strip__secondary'>
                    {isFailed ? marketMessages.marketsFailed : isLoading ? text.loadingMarket : text.noMarket}
                </p>
            </section>
        )}
    </>;
};

/** A passive second-window view: no shell notification sources, commands, or game integration. */
export const CompanionStripPage = () => {
    const text = useTranslation(companionText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const [params] = useSearchParams();
    const requested = params.get('workspace');
    const workspace = !requested || selected?.id.toString() === requested ? selected : undefined;
    useEffect(() => {
        const previousTitle = document.title;
        document.title = `${text.title} · Forever Atlas`;
        return () => { document.title = previousTitle; };
    }, [text.title]);

    return <main aria-labelledby='strip-title' className='companion-strip'>
        <h1 id='strip-title' className='companion-strip__title'>{text.title}</h1>
        {workspace && !isFailed ? <StripContent key={workspace.id.toString()} workspaceId={workspace.id} isDemo={workspace.isDemo} /> : (
            <p role='status' className='companion-strip__secondary'>
                {isFailed ? text.workspaceFailed : isLoading ? text.loadingWorkspace : text.noWorkspace}
            </p>
        )}
    </main>;
};
