import { DateOnly } from '@cratis/fundamentals';

/** Owns only a mounted editor's transient state. A refused inverse stays available to retry. */
export class TargetEditorViewModel {
    editing = false;
    busy = false;
    failed = false;
    date: DateOnly | undefined = undefined;
    inverse: (() => Promise<boolean>) | undefined = undefined;

    canRestore(date: DateOnly, now: Date) {
        const earliest = new Date(now);
        earliest.setUTCDate(earliest.getUTCDate() - 1);
        const latest = new Date(now);
        latest.setUTCFullYear(latest.getUTCFullYear() + 5);
        latest.setUTCDate(latest.getUTCDate() + 1);
        return date.toString() >= earliest.toISOString().slice(0, 10) && date.toString() <= latest.toISOString().slice(0, 10);
    }
    open(date?: DateOnly) { this.date = date; this.editing = true; this.failed = false; }
    selectDate(value: Date | null) { this.date = value ? DateOnly.from(value.getFullYear(), value.getMonth() + 1, value.getDate()) : undefined; }
    close() { this.editing = false; }
    succeeded(inverse?: () => Promise<boolean>) { this.inverse = inverse; this.failed = false; this.close(); }
    async run(command: () => Promise<boolean>, inverse?: () => Promise<boolean>) {
        if (this.busy) return;
        this.busy = true;
        try { if (await command()) this.succeeded(inverse); else this.failed = true; }
        catch { this.failed = true; }
        finally { this.busy = false; }
    }
}
