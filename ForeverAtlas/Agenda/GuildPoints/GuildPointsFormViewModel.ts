// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { trackCommandMessages } from '../commandRun';
import type { RecordGuildPoints } from './Recording/Recording';

/** Owns the busy and refused state of recording a guild point balance. */
export class GuildPointsFormViewModel {
    busy = false;
    errors: string[] = [];

    record(command: RecordGuildPoints, failure: string) {
        return trackCommandMessages(this, () => command.execute(), failure);
    }
}
