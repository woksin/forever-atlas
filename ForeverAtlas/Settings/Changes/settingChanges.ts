// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';

/** A command already filled in to reset one setting; the view model executes it. */
export interface ResetCommand {
    execute: () => Promise<{ isSuccess: boolean }>;
}

export interface SettingChange {
    id: string;
    name: string;
    path: string;
    /** Changes a browser setting directly, or hands back the prepared command that resets a stored one. */
    reset: () => void | Promise<void> | ResetCommand;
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
