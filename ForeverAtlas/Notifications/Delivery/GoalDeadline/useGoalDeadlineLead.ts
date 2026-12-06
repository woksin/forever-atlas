// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { GoalDeadlineLeadForWorkspace } from './GoalDeadline';

export const defaultLeadDays = 3;

export const useGoalDeadlineLead = (workspaceId: Guid) => {
    const [query] = GoalDeadlineLeadForWorkspace.use({ workspaceId });
    const leadDays = query.isReady && query.isSuccess && query.isAuthorized
        ? query.data.find(row => row.id.toString() === workspaceId.toString())?.leadDays ?? defaultLeadDays
        : undefined;
    return { query, leadDays };
};
