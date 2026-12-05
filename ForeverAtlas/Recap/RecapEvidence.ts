// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { RecapSample } from './RecapSample';

export interface RecapEvidence {
    current?: RecapSample;
    previous?: RecapSample;
    best?: { start: string; end: string; sample: RecapSample };
}
