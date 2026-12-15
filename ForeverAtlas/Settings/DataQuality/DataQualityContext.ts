// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext, useContext } from 'react';

/** The one kind of row caveat an inbox issue about a character raises. */
export type CharacterCaveatKind = 'unmapped' | 'missingSection' | 'staleSection' | 'unknownIds';

export interface QualityIssue {
    id: string;
    title: string;
    description: string;
    action: string;
    path: string;
    /** Set when the issue affects a single character, so that character's rows can carry a caveat. */
    subject?: { characterId: string; caveat: CharacterCaveatKind };
}

export interface DataQualityState {
    issues: QualityIssue[];
    state: 'loading' | 'unavailable' | 'ready' | 'noWorkspace' | 'demo';
    clientChanges?: { workspaceId: string; notices: QualityIssue[] };
}

export const dataQualityPath = '/settings/data-quality';
export const DataQualityContext = createContext<DataQualityState>({ issues: [], state: 'noWorkspace' });
export const useDataQuality = () => useContext(DataQualityContext);
