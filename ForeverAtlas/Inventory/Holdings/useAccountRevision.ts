// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { ReservesInWorkspace } from '../Reservations/Listing/Listing';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { PolicyInWorkspace } from '../Availability/Listing/Listing';
import { ProfessionRecordsInWorkspace } from '../../Professions/Matrix/Records/Records';

const time = (value: Date | string) => new Date(value).getTime();

export interface AccountRevision {
    /** Changes whenever an import, a manual profession record or a reserve or the availability policy changes. */
    revision: string;
    /** True once the character list has answered and holds no characters. */
    hasNoCharacters: boolean;
}

/**
 * Watches the live read models that the computed inventory, profession and workshop queries are built from.
 * Those queries are snapshots; a screen asks for them again when the revision changes.
 */
export const useAccountRevision = (workspaceId: Guid): AccountRevision => {
    const [characters] = CharactersInWorkspace.use({ workspaceId });
    const [records] = ProfessionRecordsInWorkspace.use({ workspaceId });
    const [reserves] = ReservesInWorkspace.use({ workspaceId });
    const [policies] = PolicyInWorkspace.use({ workspaceId });

    const revision = [
        ...characters.data.map(character => `c:${character.id}:${time(character.lastObservedAt)}:${character.faction}:${character.region}:${character.ruleset}:${character.bagsObservedAt}:${character.bankObservedAt}`),
        ...records.data.map(record => `p:${record.id}:${record.recipes.length}:${[...record.professions, ...record.cooldowns].map(entry => time(entry.recordedAt)).join(',')}`),
        ...reserves.data.map(reserve => `r:${reserve.itemId}:${reserve.quantity}:${reserve.earmark}`),
        ...policies.data.map(policy => `a:${policy.countMailAttachments}:${policy.countUnsoldListings}`),
    ].join('|');

    return { revision, hasNoCharacters: !characters.isPerforming && characters.isSuccess && characters.data.length === 0 };
};
