// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { NotificationDeliveryPreferences } from './Preferences';

export type DeliveryPolicy = Omit<NotificationDeliveryPreferences, 'id'>;

export const defaultDeliveryPolicy: DeliveryPolicy = {
    quietEnabled: false,
    startMinute: 22 * 60,
    endMinute: 7 * 60,
    daysMask: 127,
    groupingEnabled: true,
};

export const groupingThreshold = 3;
