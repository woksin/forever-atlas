import { useState, type ChangeEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { lootAddonNames } from '../../../../Accounts/Import/LootAddons/LootAddonImport';
import { ImportFilePicker } from '../../../../Accounts/Import/Upload/ImportFilePicker';
import { readUtf8 } from '../../../../Accounts/Import/importOutcome';
import { refusalMessages } from '../../../../Design/Commands/commandFeedback';
import { LabeledDropdown } from '../../../../Design/LabeledDropdown';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { awardImportSummaryText, lootRulesText } from '../../lootRulesText';
import { PreviewAwardHistory } from '../PreviewingImport/PreviewingImport';
import type { AwardHistorySummary } from './AwardHistory';
import { ImportAwardHistory } from './Importing';

const maxBytes = 12 * 1024 * 1024;
type Review = { content?: string; summary: AwardHistorySummary };

export const AwardHistoryImport = ({ workspaceId, onImported }: { workspaceId: Guid; onImported: () => void }) => {
    const text = useTranslation(lootRulesText);
    const summaryText = useTranslation(awardImportSummaryText);
    const format = useMessageFormat();
    const [preview] = PreviewAwardHistory.use();
    const [record] = ImportAwardHistory.use();
    const [adapter, setAdapter] = useState('gargul');
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const [review, setReview] = useState<Review>();
    const [done, setDone] = useState<AwardHistorySummary>();

    const reset = () => { setReview(undefined); setDone(undefined); setError(''); };
    const read = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file) return;
        reset();
        if (file.size > maxBytes) { setError(text.awardFileTooLarge); return; }
        setBusy(true);
        try {
            let content: string;
            try { content = await readUtf8(file); }
            catch { setError(text.awardFileUnreadable); return; }
            preview.workspaceId = workspaceId;
            preview.adapterId = adapter;
            preview.content = content;
            const result = await preview.execute();
            if (!result.isSuccess || !result.response) setError(refusalMessages(result, text.awardImportFailed).join(' '));
            else setReview({ content: result.response.newAwards > 0 ? content : undefined, summary: result.response });
        } catch { setError(text.awardImportFailed); }
        finally { preview.content = ''; setBusy(false); }
    };
    const confirm = async () => {
        if (!review?.content || busy) return;
        setBusy(true);
        setError('');
        try {
            record.workspaceId = workspaceId;
            record.adapterId = adapter;
            record.content = review.content;
            const result = await record.execute();
            if (!result.isSuccess || !result.response) setError(refusalMessages(result, text.awardImportFailed).join(' '));
            else {
                setReview(undefined);
                setDone(result.response);
                onImported();
            }
        } catch { setError(text.awardImportFailed); }
        finally { record.content = ''; setBusy(false); }
    };
    const summary = done ?? review?.summary;
    return <details><summary>{text.awardImport}</summary>
        <Surface className='agenda-stack'>
            <p>{text.awardImportHelp}</p>
            <LabeledDropdown label={text.awardAddon} value={adapter} disabled={busy} onChange={value => { setAdapter(value); reset(); }}
                options={Object.entries(lootAddonNames).map(([value, label]) => ({ value, label }))} />
            <ImportFilePicker label={text.awardFile} accept='.lua' disabled={busy} onChange={event => void read(event)} />
            {error && <p role='alert'>{error}</p>}
            {summary && <p role='status'>{format.fill(done ? summaryText.done : summaryText.preview, {
                awards: format.number(summary.newAwards), duplicates: format.number(summary.alreadyImported),
                unmatched: format.number(summary.unmatchedWinners), future: format.number(summary.futureAwards),
            })}</p>}
            {review && <div>
                {review.content && <Button variant='solid' disabled={busy} onClick={() => void confirm()}>{text.awardImportConfirm}</Button>}
                <Button variant='ghost' disabled={busy} onClick={reset}>{text.cancel}</Button>
            </div>}
        </Surface>
    </details>;
};
