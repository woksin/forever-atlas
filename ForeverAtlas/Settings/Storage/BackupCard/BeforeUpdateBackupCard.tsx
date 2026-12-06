// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { Box, Button, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { PrintActions } from '../../../Design/PrintActions';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { lastWorkspaceExport } from '../../../Workspaces/Workspace/Exporting/exportReceipt';
import { readBackupCard, type BackupCardSnapshot } from './backupCardSnapshot';
import { backupCardText } from './backupCardText';

const minuteMs = 60_000;

const relativeAge = (at: number, now: number, locale?: string) => {
    const minutes = Math.floor((now - at) / minuteMs);
    const relative = new Intl.RelativeTimeFormat(locale, { numeric: 'auto' });
    if (minutes >= 1440) return relative.format(-Math.floor(minutes / 1440), 'day');
    if (minutes >= 60) return relative.format(-Math.floor(minutes / 60), 'hour');
    return relative.format(-minutes, 'minute');
};

/** Mount with the workspace as key so private paths disappear on workspace change. */
export const BeforeUpdateBackupCard = ({ workspaceId }: { workspaceId?: string }) => {
    const text = useTranslation(backupCardText);
    const format = useMessageFormat();
    const [snapshot, setSnapshot] = useState<BackupCardSnapshot>();
    const [invalid, setInvalid] = useState(false);
    const now = Date.now();
    const age = (at?: number | null) => at == null || at > now ? text.unknown : format.fill(text.ageAndDate, {
        age: relativeAge(at, now, format.locale), when: format.dateTime(new Date(at)),
    });
    const size = (bytes: number | null) => bytes === null ? text.unknown : format.fill(text.size, {
        number: new Intl.NumberFormat(format.locale).format(bytes),
    });

    const inventory = (report: BackupCardSnapshot): string[] => {
        const groups = report.folders.map(folder => {
            const files = report.files.filter(file => file.folder === folder.path && file.path !== null);
            const distinct = new Map(files.map(file => [file.path, file]));
            const known = [...distinct.values()].flatMap(file => file.sizeBytes === null ? [] : [file.sizeBytes]);
            const total = known.reduce((sum, bytes) => sum + bytes, 0);
            return [
                format.fill(text.folder, { path: folder.path }),
                format.fill(text.modified, { age: age(folder.lastWrite) }),
                format.fill(text.folderSize, { size: size(known.length > 0 && Number.isSafeInteger(total) ? total : null) }),
                ...[...distinct.values()].map(file => `  ${format.fill(text.file, { path: file.path ?? '' })}\n    ${size(file.sizeBytes)} · ${format.fill(text.modified, { age: age(file.lastWrite) })}`),
                '',
            ];
        });
        return [
            format.fill(text.scanned, { when: format.dateTime(new Date(report.scannedAt)) }),
            ...(report.files.length === 0 ? [text.noSources] : []),
            ...groups.flat(),
            ...report.files.filter(file => file.path === null).map(file => format.fill(text.noPath, { number: file.number })),
        ];
    };

    const card = [
        text.title,
        format.fill(text.agesAsOf, { when: format.dateTime(new Date(now)) }),
        '',
        ...text.steps.map((step, index) => `${index + 1}. ${step}`),
        '',
        format.fill(text.lastExport, { age: age(lastWorkspaceExport(workspaceId)) }),
        text.exportNote,
        '',
        ...(snapshot ? inventory(snapshot) : [text.noReport]),
    ].join('\n');

    return (
        <Stack component='section' spacing={1.5}>
            <Stack spacing={1} className='atlas-no-print'>
                <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.title}</Typography>
                <Typography color='text.secondary'>{workspaceId ? text.instructions : text.selectWorkspace}</Typography>
                <Typography color='text.secondary'>{text.privacy}</Typography>
                {workspaceId && <TextField size='small' label={text.paste} value='' onChange={() => {}} autoComplete='off' error={invalid} helperText={invalid ? text.invalid : undefined}
                    onPaste={event => {
                        event.preventDefault();
                        const report = readBackupCard(event.clipboardData.getData('text/plain'), workspaceId);
                        setSnapshot(report);
                        setInvalid(!report);
                    }} />}
                {(snapshot || invalid) && <Button size='small' sx={{ alignSelf: 'start' }} onClick={() => { setSnapshot(undefined); setInvalid(false); }}>{text.clear}</Button>}
            </Stack>
            <Box component='pre' sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', m: 0, p: 2, border: '1px solid', borderColor: 'divider' }}>{card}</Box>
            <PrintActions audience={ExportAudience.Private} text={card} />
        </Stack>
    );
};
