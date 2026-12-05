// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext, useContext } from 'react';

export interface VisitWindow {
    previous: Date;
    current: Date;
}

export interface VisitDigest extends VisitWindow {
    workspaceId: string;
    visibility?: 'dismissed' | 'opened';
    dismiss: () => void;
    reopen: () => void;
}

export const VisitContext = createContext<VisitDigest | undefined>(undefined);
export const useVisitDigest = () => useContext(VisitContext);
