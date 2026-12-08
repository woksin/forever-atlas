import { writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { compose, resultsDir } from './stack.mjs';

const patterns = [
    'RefreshFailed', 'ReadEligibilityUnavailable', 'ResourceExhausted', 'STREAM_CLOSED', 'ENHANCE_YOUR_CALM',
    'HTTP/2', 'Http2ConnectionErrorException', 'Read-model storage is not available', 'read protection',
    'SQLite Error', 'SQLite Error 10', 'database is locked', 'PermissionDenied'
];
const tail = 500;
const lines = [`Case-insensitive matching-line counts from the last ${tail} lines per service.`,
    'Only allowlisted pattern names and counts are retained. A zero is not evidence of absence outside this sample.'];

for (const service of ['app', 'chronicle']) {
    lines.push('', `[${service}]`);
    try {
        const result = compose(['logs', '--no-color', '--no-log-prefix', '--tail', String(tail), service], 4 * 1024 * 1024);
        if (result.status !== 0) throw new Error();
        const sample = `${result.stdout}\n${result.stderr}`.toLowerCase().split('\n').filter(Boolean);
        lines.push(`Sample lines: ${sample.length}`, `Lines starting with fail:: ${sample.filter(line => line.startsWith('fail:')).length}`);
        for (const pattern of patterns) {
            lines.push(`${pattern}: ${sample.filter(line => line.includes(pattern.toLowerCase())).length}`);
        }
        // The app logs JSON with messages redacted; keep only level, logger category and numeric event id.
        const events = new Map();
        for (const line of `${result.stdout}\n${result.stderr}`.split('\n')) {
            let entry;
            try { entry = JSON.parse(line); } catch { continue; }
            const { LogLevel: level, Category: category, EventId: id } = entry ?? {};
            if (!['Warning', 'Error', 'Critical'].includes(level) || !/^[\w.`]{1,120}$/.test(category ?? '') || !Number.isSafeInteger(id)) continue;
            const key = `${level} ${category} #${id}`;
            events.set(key, (events.get(key) ?? 0) + 1);
        }
        for (const [key, count] of [...events].sort(([a], [b]) => a.localeCompare(b)).slice(0, 40)) lines.push(`${key}: ${count}`);
    } catch {
        lines.push('Log capture unavailable or exceeded its bounds.');
        process.exitCode = 1;
    }
}
writeFileSync(join(resultsDir, 'compose-logs.txt'), `${lines.join('\n')}\n`);
