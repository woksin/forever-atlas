import { toast, type ToastId } from '@cratis/components/Notifications';
import { DateOnly } from '@cratis/fundamentals';
import type { TargetCondition } from '../LevelingTarget';
import type { Guid } from '@cratis/fundamentals';
import type { ClearLevelingTarget } from '../TargetClearing/TargetClearing';
import type { SetLevelingTarget } from '../TargetSetting/TargetSetting';

type TargetValue = Required<TargetCondition>;
type TargetCommands = {
    set: (value: TargetValue, expected: TargetCondition) => Promise<boolean>;
    clear: (expected: TargetCondition) => Promise<boolean>;
};

/** Wraps the Set and Clear proxies the view obtained with `use()` as the editor's commands; the view model owns the execution. */
export const levelingTargetCommands = (set: SetLevelingTarget, clear: ClearLevelingTarget, workspaceId: Guid, characterId: Guid): TargetCommands => ({
    set: async ({ level, date }, expected) => {
        set.workspaceId = workspaceId;
        set.characterId = characterId;
        set.level = level;
        set.date = date.toString();
        set.expected = expected;
        return (await set.execute()).isSuccess;
    },
    clear: async expected => {
        clear.workspaceId = workspaceId;
        clear.characterId = characterId;
        clear.expected = expected;
        return (await clear.execute()).isSuccess;
    },
});

const absent: TargetCondition = { level: undefined, date: undefined };

/** Owns only a mounted editor's transient state. A refused inverse stays available to retry. */
export class TargetEditorViewModel {
    notification: ToastId | undefined = undefined;
    opening: TargetCondition | undefined = undefined;
    busy = false;
    failed = false;

    private inverse: ReturnType<TargetEditorViewModel['restore']> | undefined = undefined;
    private submitted: { previous: TargetCondition; value: Pick<SetLevelingTarget, 'level' | 'date'> } | undefined = undefined;

    open(previous?: TargetValue) {
        this.opening = { level: previous?.level, date: previous?.date };
        this.failed = false;
    }

    prepareSave(command: SetLevelingTarget) {
        const previous = this.opening ?? absent;
        command.expected = previous;
        this.submitted = { previous, value: { level: command.level, date: command.date } };
        return command;
    }

    saved(commands: TargetCommands) {
        if (!this.submitted) return this.succeeded();
        const { previous: { level, date }, value } = this.submitted;
        const expected = { level: value.level, date: DateOnly.parse(value.date) };
        this.succeeded(this.restore(commands, level != null && date != null ? { level, date } : undefined, expected));
    }

    clearTarget(previous: TargetValue, commands: TargetCommands) {
        return this.run(() => commands.clear(previous), this.restore(commands, previous, absent));
    }

    private restore(commands: TargetCommands, previous: TargetValue | undefined, expected: TargetCondition) {
        return { restoreDate: previous?.date, execute: previous ? () => commands.set(previous, expected) : () => commands.clear(expected) };
    }

    canUndo(now: Date) {
        if (!this.inverse) return false;
        const date = this.inverse.restoreDate;
        if (date == null) return true;
        if (date.year < 2020 || date.year > 2100) return false;

        // Match Set's inclusive UTC window; other stored dates need Recent Changes.
        const earliest = new Date(now.getTime());
        earliest.setUTCDate(earliest.getUTCDate() - 1);
        const latest = new Date(now.getTime());
        const month = latest.getUTCMonth();
        latest.setUTCFullYear(latest.getUTCFullYear() + 5);
        // DateOnly.AddYears clamps Feb 29 instead of rolling into March.
        if (latest.getUTCMonth() !== month) latest.setUTCDate(0);
        latest.setUTCDate(latest.getUTCDate() + 1);

        const day = date.toString();
        return day >= earliest.toISOString().slice(0, 10) && day <= latest.toISOString().slice(0, 10);
    }

    async undo(now = new Date()) {
        if (this.inverse && this.canUndo(now)) await this.run(this.inverse.execute);
        else this.detached();
    }

    close() { this.opening = undefined; this.submitted = undefined; }
    private succeeded(inverse?: TargetEditorViewModel['inverse']) { this.inverse = inverse; this.failed = false; this.close(); }
    detached() { if (this.notification !== undefined) toast.dismiss(this.notification); }
    offer(title: string, label: string, now = new Date()) {
        this.detached();
        const inverse = this.inverse;
        if (!inverse) return;
        this.notification = toast.success({ title, action: this.canUndo(now) ? { children: label, onClick: () => {
            if (this.inverse === inverse) void this.undo();
        } } : undefined });
    }
    private async run(command: () => Promise<boolean>, inverse?: TargetEditorViewModel['inverse']) {
        if (this.busy) return;
        this.busy = true;
        try { if (await command()) { this.detached(); this.succeeded(inverse); } else this.failed = true; }
        catch { this.failed = true; }
        finally { this.busy = false; }
    }
}
