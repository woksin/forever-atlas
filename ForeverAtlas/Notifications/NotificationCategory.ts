// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export enum NotificationCategory {
    Agenda = 'agenda',
    MarketAlerts = 'market-alerts',
    Opportunities = 'opportunities',
    Undercuts = 'undercuts',
    WeeklyReview = 'weekly-review',
}

export const notificationCategoryLabel = (category: string): string => {
    switch (category) {
        case NotificationCategory.Agenda: return 'Agenda';
        case NotificationCategory.MarketAlerts: return 'Market alerts';
        case NotificationCategory.Opportunities: return 'Opportunities';
        case NotificationCategory.Undercuts: return 'Undercuts';
        case NotificationCategory.WeeklyReview: return 'Weekly review';
        default: return category;
    }
};
