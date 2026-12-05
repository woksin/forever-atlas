// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useContext, useEffect, useRef } from 'react';
import { BrowserNotificationContext } from '../../../Notifications/BrowserNotificationContext';
import { NotificationCategory } from '../../../Notifications/NotificationCategory';
import { useMarketFormat } from '../../useMarketFormat';
import { OpportunityAlertsForWorkspace } from './OpportunityAlert';
import { opportunityAlertText } from './opportunityAlertText';

/** An active threshold band is one episode; repeated scans within that band do not re-alert. */
export const OpportunityNotificationSource = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = OpportunityAlertsForWorkspace.use({ workspaceId });
    const announce = useContext(BrowserNotificationContext)?.announce;
    const text = useTranslation(opportunityAlertText);
    const { format, price } = useMarketFormat();
    const episodes = useRef<Map<string, string | null> | undefined>(undefined);
    useEffect(() => {
        if (!result.isSuccess || !result.isAuthorized || result.isPerforming) {
            announce?.(NotificationCategory.Opportunities, [], 'opportunity-watches');
            return;
        }
        const now = Date.now();
        const rows = result.data.filter(row => row.observedAt.getTime() <= now && now < row.validUntil.getTime());
        const previous = episodes.current;
        const active = new Map(rows.map(row => {
            const remembered = previous?.get(row.subjectKey);
            return [row.subjectKey, remembered === undefined ? previous ? row.key : null : remembered];
        }));
        episodes.current = active;
        if (!previous) return; // Do not notify about conditions already active when the browser opened.
        announce?.(NotificationCategory.Opportunities, rows.flatMap(row => {
            const previousKey = previous.get(row.subjectKey);
            if (previousKey !== undefined && previousKey !== row.key) return [];
            return [{
                key: row.key,
                opportunity: { marketKey: row.marketKey, itemId: row.itemId },
                title: text.title,
                body: format.fill(row.direction === 'below' ? text.below : text.above, {
                    item: row.itemName?.slice(0, 160) || format.fill(text.item, { id: row.itemId }),
                    price: price(row.askCopper), market: row.marketKey, when: format.instant(row.observedAt),
                }),
                validUntil: row.validUntil.getTime(),
            }];
        }), 'opportunity-watches');
    }, [announce, result, text, format, price]);
    return null;
};
