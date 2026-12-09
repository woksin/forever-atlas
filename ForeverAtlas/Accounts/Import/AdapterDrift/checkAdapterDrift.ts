// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { CheckAdapterLayout } from './Checking/Checking';
import type { AdapterDriftFinding } from './Reporting/Reporting';

const byFileName = new Map([
    ['foreveratlas.lua', 'forever-atlas-addon'], ['altsforever.lua', 'alts-forever'], ['altstable.lua', 'altstable'],
    ['novainstancetracker.lua', 'nova-instance-tracker'], ['novaworldbuffs.lua', 'novaworldbuffs'],
    ['itemrack.lua', 'itemrack'], ['outfitter.lua', 'outfitter'], ['questie.lua', 'questie'], ['rxpquesttracker.lua', 'restedxp'],
    ['lootappraiserreloaded.lua', 'lootappraiser-reloaded'],
]);

export type AdapterLayoutCommand = Pick<CheckAdapterLayout, 'workspaceId' | 'adapterId' | 'files' | 'report' | 'expectedAdapterId' | 'execute'>;

/** Asks the server whether the SavedVariables layout drifted from what the adapter reads; undefined means it did not. */
export const checkAdapterDrift = async (command: AdapterLayoutCommand, workspaceId: Guid | string, adapterId: string,
    files: string[], fileName?: string): Promise<AdapterDriftFinding | undefined> => {
    command.workspaceId = typeof workspaceId === 'string' ? Guid.parse(workspaceId) : workspaceId;
    command.adapterId = adapterId;
    command.files = files;
    command.report = true;
    command.expectedAdapterId = fileName ? byFileName.get(fileName.toLowerCase()) : undefined;
    const outcome = await command.execute();
    return outcome.isSuccess ? outcome.response?.drift ?? undefined : undefined;
};
