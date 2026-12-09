// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CreateWorkspace } from '../Creation/Creation';

export const defaultWorkspaceName = 'Local workspace';

/** Creates the default workspace once, when the account has none. */
export class WorkspaceSelectorViewModel {
    private requested = false;

    createDefaultWhenEmpty(workspaceCount: number, isLoading: boolean, isFailed: boolean, command: CreateWorkspace) {
        if (isLoading || isFailed || workspaceCount > 0 || this.requested) return false;
        this.requested = true;
        command.name = defaultWorkspaceName;
        void command.execute();
        return true;
    }
}
