// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SettleUpTransfer } from './SettleUpTransfer.ts';

export interface SettleUpPlan {
    totalPaid: number;
    players: { name: string; paid: number; share: number; balance: number; extra: number }[];
    payments: SettleUpTransfer[];
}
