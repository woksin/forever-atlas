// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SettleUpInputIssue } from './SettleUpInputIssue.ts';
import type { SettleUpPlan } from './SettleUpPlan.ts';

export type SettleUpResult = { state: 'empty' } | { state: 'invalid'; issues: SettleUpInputIssue[] } | { state: 'ready'; plan: SettleUpPlan };
