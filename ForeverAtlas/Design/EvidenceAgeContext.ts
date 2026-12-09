// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext, useContext } from 'react';
import type { EvidenceAgeHours } from './evidence';

export const EvidenceAgeContext = createContext<EvidenceAgeHours | undefined>(undefined);
export const useEvidenceAgeLimits = () => useContext(EvidenceAgeContext);
