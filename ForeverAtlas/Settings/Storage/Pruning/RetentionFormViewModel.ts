// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { props } from '@cratis/arc.react.mvvm';
import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { MarketRetentionOption, SetMarketRetention } from '../Retention/Retention';

export const minimumRawDays = 7;
export const maximumDays = 3650;

export interface RetentionDraft { providerId: string; raw: string; hourly: string; daily: string }

const whole = (value: string) => /^\d+$/.test(value.trim()) ? Number(value) : NaN;

// The draft stays text, so validity keeps refusing exactly what it refused before.
export const isValidDraft = (draft: RetentionDraft) => {
    const raw = whole(draft.raw);
    const hourly = whole(draft.hourly);
    const daily = draft.daily.trim() === '' ? null : whole(draft.daily);
    return raw >= minimumRawDays && raw <= maximumDays && hourly >= raw && hourly <= maximumDays &&
        (daily === null || (daily >= hourly && daily <= maximumDays));
};

/** Holds the per-source retention drafts and the feedback of saving them. The form is keyed by the stored rules, so it restarts from them. */
@injectable()
export class RetentionFormViewModel {
    drafts: RetentionDraft[];
    savedDrafts: RetentionDraft[];
    readonly saving = idleFeedback();

    constructor(@props initial: { options: MarketRetentionOption[] }) {
        this.drafts = initial.options.map(option => ({
            providerId: option.providerId,
            raw: String(option.rule.rawDays),
            hourly: String(option.rule.hourlyDays),
            daily: option.rule.dailyDays == null ? '' : String(option.rule.dailyDays),
        }));
        this.savedDrafts = this.drafts;
    }

    get busy() {
        return this.saving.busy;
    }

    get canSave() {
        return !this.busy && this.drafts.length > 0 && this.drafts.every(isValidDraft);
    }

    change(providerId: string, field: 'raw' | 'hourly' | 'daily', value: string) {
        this.drafts = this.drafts.map(draft => draft.providerId === providerId ? { ...draft, [field]: value } : draft);
    }

    /** Saves the drafts, or restores the default rule; resolves with whether the command went through. */
    async save(command: SetMarketRetention, useDefault: boolean, failure: string) {
        const drafts = this.drafts;
        const saved = await performCommand(this.saving, () => {
            command.useDefault = useDefault;
            command.sources = useDefault ? [] : drafts.map(draft => ({
                providerId: draft.providerId,
                rawDays: whole(draft.raw),
                hourlyDays: whole(draft.hourly),
                dailyDays: draft.daily.trim() === '' ? undefined : whole(draft.daily),
            }));
            return command.execute();
        }, failure);
        if (saved) this.savedDrafts = drafts;
        return saved;
    }
}
