// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RaidJobInputIssue } from './RaidJobInputIssue';
import type { RaidJobPlan } from './RaidJobPlan';

export type RaidJobResult = { state: 'empty' } | { state: 'invalid'; issues: readonly RaidJobInputIssue[] } | { state: 'ready'; plan: RaidJobPlan };
