// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { FairBenchInputIssue } from './FairBenchInputIssue';
import type { FairBenchPlan } from './FairBenchPlan';

export type FairBenchResult = { state: 'empty' } | { state: 'invalid'; issues: readonly FairBenchInputIssue[] } | { state: 'ready'; plan: FairBenchPlan };
