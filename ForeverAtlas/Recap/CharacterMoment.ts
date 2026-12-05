// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { NamedMoment } from './recapBlocks';

export interface CharacterMoment extends NamedMoment {
    characterId: string;
    isDemo: boolean;
}
