// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Folder { path: string; lastWrite: number | null }
interface FileEntry { number: number; path: string | null; folder: string | null; sizeBytes: number | null; lastWrite: number | null }
export interface BackupCardSnapshot { scannedAt: number; folders: Folder[]; files: FileEntry[] }

const maximumEntries = 32;
const maximumPathLength = 4096;
const maximumInputLength = 3 * 1024 * 1024; // Includes escaped UTF-16 path characters.
const isObject = (value: unknown): value is Record<string, unknown> => typeof value === 'object' && value !== null && !Array.isArray(value);
const isPath = (value: unknown): value is string => typeof value === 'string' && value.length > 0 &&
    value.length <= maximumPathLength && !/[\p{Cc}\p{Cf}]/u.test(value);
const isSize = (value: unknown): value is number => typeof value === 'number' && Number.isSafeInteger(value) && value >= 0;
const date = (value: unknown) => typeof value === 'string' ? Date.parse(value) : NaN;
const readDate = (value: unknown, scannedAt: number) => {
    const at = date(value);
    return Number.isFinite(at) && at > 0 && at <= scannedAt ? at : null;
};

/** Decode local plain-text input only; it is never persisted, sent or interpreted as a filesystem location. */
export const readBackupCard = (input: string, workspaceId: string): BackupCardSnapshot | undefined => {
    if (input.length > maximumInputLength) return undefined;
    let value: unknown;
    try { value = JSON.parse(input); } catch { return undefined; }
    if (!isObject(value) || value.schema !== 1 || typeof value.workspaceId !== 'string' || value.workspaceId.toLowerCase() !== workspaceId.toLowerCase()) return undefined;
    const scannedAt = date(value.scannedAt);
    if (!Number.isFinite(scannedAt) || scannedAt <= 0 || scannedAt > Date.now() ||
        !Array.isArray(value.folders) || value.folders.length > maximumEntries || !Array.isArray(value.files) || value.files.length > maximumEntries) return undefined;

    const folders = new Map<string, Folder>();
    for (const row of value.folders as unknown[]) {
        if (!isObject(row) || !isPath(row.path) || folders.has(row.path)) return undefined;
        folders.set(row.path, { path: row.path, lastWrite: readDate(row.lastWrite, scannedAt) });
    }
    const files: FileEntry[] = [];
    for (const row of value.files as unknown[]) {
        if (!isObject(row) || row.number !== files.length + 1) return undefined;
        if (row.path === null && row.folder === null) {
            files.push({ number: row.number, path: null, folder: null, sizeBytes: null, lastWrite: null });
        } else {
            if (!isPath(row.path) || typeof row.folder !== 'string' || !folders.has(row.folder)) return undefined;
            files.push({ number: row.number, path: row.path, folder: row.folder,
                sizeBytes: isSize(row.sizeBytes) ? row.sizeBytes : null, lastWrite: readDate(row.lastWrite, scannedAt) });
        }
    }
    return { scannedAt, folders: [...folders.values()], files };
};
