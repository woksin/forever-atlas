// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext, useContext } from 'react';

export interface QualityIssue {
    id: string;
    title: string;
    description: string;
    action: string;
    path: string;
}

export interface DataQualityState {
    issues: QualityIssue[];
    state: 'loading' | 'unavailable' | 'ready' | 'noWorkspace' | 'demo';
    clientChanges?: { workspaceId: string; notices: QualityIssue[] };
}

export const dataQualityPath = '/settings/data-quality';
export const DataQualityContext = createContext<DataQualityState>({ issues: [], state: 'noWorkspace' });
export const useDataQuality = () => useContext(DataQualityContext);
