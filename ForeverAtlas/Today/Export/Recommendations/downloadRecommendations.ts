// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';

/** Downloads the unchanged MVC file response. Returns refusal reasons without creating a file. */
export const downloadRecommendations = (
    request: { workspaceId: string; characterId: string; marketKey: string; characterKey: string },
    signal: AbortSignal
): Promise<string[]> => downloadAddonExport(
    '/api/today/export/recommendations', 'Today', 'recommendations',
    'Today refused the export. Check the selected character, market and local addon key.', request, signal
);
