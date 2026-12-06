// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';

export interface SettingChange {
    id: string;
    name: string;
    path: string;
    reset: () => void | Promise<{ isSuccess: boolean }>;
}

type ReadStatus = 'loading' | 'unavailable' | 'ready';

export interface SettingChangeGroup {
    id: string;
    scope: 'browser' | 'workspace' | 'browserWorkspace' | 'installation';
    status?: ReadStatus;
    rows: SettingChange[];
}

interface SettingRead {
    isReady: boolean;
    isAuthorized: boolean;
    isSuccess: boolean;
    isPerforming: boolean;
}

export const settingReadStatus = (read: SettingRead): ReadStatus => {
    if (!read.isAuthorized || (!read.isSuccess && !read.isPerforming)) return 'unavailable';
    return read.isReady && read.isSuccess ? 'ready' : 'loading';
};

export const workspaceSetting = <Row extends { id: Guid }>(rows: Row[], workspaceId: Guid | undefined) =>
    rows.find(row => row.id.toString() === workspaceId?.toString());
