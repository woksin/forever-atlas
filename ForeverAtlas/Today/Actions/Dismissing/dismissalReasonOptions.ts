// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ActivityDismissalReason } from './ActivityDismissalReason';

/** The same four reason labels are used to record and to display a dismissal. */
export const dismissalReasonOptions = (labels: Record<keyof typeof ActivityDismissalReason, string>) => [
    { value: ActivityDismissalReason.priceLooksWrong, label: labels.priceLooksWrong },
    { value: ActivityDismissalReason.notPlanned, label: labels.notPlanned },
    { value: ActivityDismissalReason.tooFar, label: labels.tooFar },
    { value: ActivityDismissalReason.notWorthMyTime, label: labels.notWorthMyTime },
];
