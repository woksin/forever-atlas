import { toast, type ToastId } from '@cratis/components/Notifications';
import type { DateOnly } from '@cratis/fundamentals';

/** Owns only a mounted editor's transient state. A refused inverse stays available to retry. */
export class TargetEditorViewModel {
    notification: ToastId | undefined = undefined;
    editing = false;
    busy = false;
    failed = false;
    inverse: (() => Promise<boolean>) | undefined = undefined;

    submitted: { level: number; date: DateOnly } | undefined = undefined;
    remember(level: number, date: DateOnly) { this.submitted = { level, date }; }
    open() { this.editing = true; this.failed = false; }
    close() { this.editing = false; }
    succeeded(inverse?: () => Promise<boolean>) { this.inverse = inverse; this.failed = false; this.close(); }
    detached() { if (this.notification !== undefined) toast.dismiss(this.notification); }
    offer(title: string, label: string) {
        this.detached();
        const inverse = this.inverse;
        if (inverse) this.notification = toast.success({ title, action: { children: label, onClick: () => void this.run(inverse) } });
    }
    async run(command: () => Promise<boolean>, inverse?: () => Promise<boolean>) {
        if (this.busy) return;
        this.busy = true;
        try { if (await command()) { this.detached(); this.succeeded(inverse); } else this.failed = true; }
        catch { this.failed = true; }
        finally { this.busy = false; }
    }
}
