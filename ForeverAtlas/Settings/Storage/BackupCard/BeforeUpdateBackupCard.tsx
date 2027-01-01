// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { useTranslation } from '@cratis/arc.react';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { FoldedSection } from '../../../Design/FoldedSection';
import { PrintActions } from '../../../Design/PrintActions';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { lastWorkspaceExport } from '../../../Workspaces/Workspace/Exporting/exportReceipt';
import { readBackupCard, type BackupCardSnapshot } from './backupCardSnapshot';
import { backupCardText } from './backupCardText';
import './BeforeUpdateBackupCard.css';

const minuteMs = 60_000;

const relativeAge = (at: number, now: number, locale?: string) => {
    const minutes = Math.floor((now - at) / minuteMs);
    const relative = new Intl.RelativeTimeFormat(locale, { numeric: 'auto' });
    if (minutes >= 1440) return relative.format(-Math.floor(minutes / 1440), 'day');
    if (minutes >= 60) return relative.format(-Math.floor(minutes / 60), 'hour');
    return relative.format(-minutes, 'minute');
};

/** Mount with the workspace as key so private paths disappear on workspace change. */
export const BeforeUpdateBackupCard = ({ workspaceId, choice, onChoose }: { workspaceId?: string; choice: boolean | undefined; onChoose: (open: boolean) => void }) => {
    const text = useTranslation(backupCardText);
    const format = useMessageFormat();
    const [snapshot, setSnapshot] = useState<BackupCardSnapshot>();
    const [invalid, setInvalid] = useState(false);
    const [copyFailed, setCopyFailed] = useState(false);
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
        <FoldedSection title={text.title} level='h2' choice={choice} onChoose={onChoose} sign={invalid || copyFailed ? 'problem' : undefined}>
            <div className='before-update-backup__controls atlas-no-print'>
                <p className='before-update-backup__note'>{workspaceId ? text.instructions : text.selectWorkspace}</p>
                <p className='before-update-backup__note'>{text.privacy}</p>
                {workspaceId && <LabeledTextInput label={text.paste} value='' onChange={() => undefined} autoComplete='off' error={invalid ? text.invalid : undefined}
                    onPaste={event => {
                        event.preventDefault();
                        const report = readBackupCard(event.clipboardData.getData('text/plain'), workspaceId);
                        setSnapshot(report);
                        setInvalid(!report);
                    }} />}
                {(snapshot || invalid) && <Button size='small' variant='ghost' onClick={() => { setSnapshot(undefined); setInvalid(false); }} label={text.clear} />}
            </div>
            <pre className='before-update-backup__card'>{card}</pre>
            <PrintActions audience={ExportAudience.Private} text={card} onCopyFailure={setCopyFailed} />
        </FoldedSection>
    );
};
