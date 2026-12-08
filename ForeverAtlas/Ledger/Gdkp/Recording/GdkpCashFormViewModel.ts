// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { parseGoldToCopper, toLocalInput } from '../../../Farming/money';
import { CashDirection } from '../../CashDirection';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { GdkpCashRow } from '../Listing/Listing';
import type { ReviseGdkpCash } from '../Revising/Revising';
import type { RecordGdkpCash } from './Recording';

const goldInput = (copper: number) => (copper / 10000).toFixed(4).replace(/\.?0+$/, '');
const validCopper = (amount: number | undefined): amount is number => amount !== undefined && amount > 0 && amount <= 10_000_000_000;

interface Props { entry?: GdkpCashRow; initialCharacterId?: string }

/** The draft of one GDKP cash entry, new or revised, and the outcome of saving it. */
export class GdkpCashFormViewModel {
    raid = '';
    raidDate = toLocalInput(new Date()).slice(0, 10);
    characterId = '';
    direction: CashDirection = CashDirection.income;
    gold = '';
    saved = false;
    feedback = idleFeedback();
    private initialised = false;

    handleProps({ entry, initialCharacterId }: Props) {
        // The form is opened for one entry; live row updates must not overwrite the draft.
        if (this.initialised) return;
        this.initialised = true;
        this.raid = entry?.raid ?? '';
        this.raidDate = entry?.raidDate ?? this.raidDate;
        this.characterId = entry ? entry.characterId?.toString() ?? '' : initialCharacterId ?? '';
        this.direction = entry?.direction ?? CashDirection.income;
        this.gold = entry ? goldInput(entry.copper) : '';
    }

    get amount() {
        return parseGoldToCopper(this.gold);
    }

    get hasValidAmount() {
        return validCopper(this.amount);
    }

    get isValid() {
        return !!this.raid.trim() && /^\d{4}-\d{2}-\d{2}$/.test(this.raidDate) && this.hasValidAmount;
    }

    async save(workspaceId: string, entry: GdkpCashRow | undefined, record: RecordGdkpCash, revise: ReviseGdkpCash, failure: string) {
        if (!this.isValid || this.feedback.busy) return false;
        this.saved = false;
        const done = await performCommand(this.feedback, () => {
            const command = entry ? revise : record;
            if (entry) revise.entryId = entry.id as never;
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = (this.characterId ? Guid.parse(this.characterId) : undefined) as never;
            command.raid = this.raid.trim() as never;
            command.raidDate = this.raidDate as never;
            command.direction = this.direction;
            command.amount = this.amount as never;
            return command.execute();
        }, failure);
        return done;
    }

    /** A form that stays open after saving confirms it and clears the amount for the next entry. */
    stayOpen() {
        this.saved = true;
        this.gold = '';
    }
}
