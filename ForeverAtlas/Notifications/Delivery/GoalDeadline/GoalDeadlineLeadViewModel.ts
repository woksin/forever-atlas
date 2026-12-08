// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const parseLeadDays = (draft: string) => {
    const days = Number(draft);
    return Number.isInteger(days) && days >= 1 && days <= 365 ? days : undefined;
};

export interface LeadForm {
    isExecuting: boolean;
    execute(): Promise<{ isSuccess: boolean }>;
}

/** Owns the raw draft and save status of the goal-deadline lead form. */
export class GoalDeadlineLeadViewModel {
    edit: string | undefined = undefined;
    status: 'idle' | 'saving' | 'saved' | 'failed' = 'idle';

    get saving() {
        return this.status === 'saving';
    }

    /** A live update changes the untouched display and no-op baseline, never a user's raw draft. */
    draft(leadDays: number) {
        return this.edit ?? String(leadDays);
    }

    canSave(leadDays: number) {
        const days = parseLeadDays(this.draft(leadDays));
        return !this.saving && days !== undefined && days !== leadDays;
    }

    change(draft: string) {
        this.edit = draft;
        this.status = 'idle';
    }

    async save(form: LeadForm | null, leadDays: number) {
        if (!this.canSave(leadDays) || !form || form.isExecuting) return;
        this.status = 'saving';
        try {
            this.status = (await form.execute()).isSuccess ? 'saved' : 'failed';
        } catch {
            this.status = 'failed';
        }
    }
}
