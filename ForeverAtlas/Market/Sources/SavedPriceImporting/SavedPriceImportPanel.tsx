// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../Accounts/Import/ImportDriftNotices';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, Checkbox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useSourcesLabels } from '../useSourcesLabels';
import { PreviewSavedPrices } from '../SavedPricePreviewing/SavedPricePreviewing';
import { ImportSavedPrices } from './SavedPriceImporting';
import { SavedPriceImportPanelViewModel, maxItems } from './SavedPriceImportPanelViewModel';
import { formatRange } from '../../../Design/evidence';
import { useTranslation } from '@cratis/arc.react';
import { onboardingText } from '../../../Onboarding/onboardingText';
import '../SourcesViews.css';

interface SavedPriceImportPanelProps {
    sourceId: 'ahdb-scan' | 'auctioneer-classic-era-scan';
    workspaceId?: Guid;
}

export const SavedPriceImportPanel = withViewModel<SavedPriceImportPanelViewModel, SavedPriceImportPanelProps>(SavedPriceImportPanelViewModel, ({ viewModel, props: { sourceId, workspaceId } }) => {
    const { text: sources, format, dateTime: formatDateTime } = useSourcesLabels();
    const text = sources.savedImport;
    const { mapping: { rulesetLabels } } = useTranslation(onboardingText);
    const drift = useAdapterDriftCheck();
    const [previewCommand] = PreviewSavedPrices.use();
    const [importCommand] = ImportSavedPrices.use();
    const { file, boardKey, region, ruleset, house, confirmed, busy, message, board, canImport } = viewModel;

    if (!workspaceId) return <p className='sources-text sources-muted'>{sources.selectWorkspaceToImport}</p>;

    const classicEra = sourceId === 'auctioneer-classic-era-scan';
    const fileName = classicEra ? 'Auc-ScanData.lua' : 'AuctionDB.lua';
    const context = { sourceId, workspaceId, preview: previewCommand, import: importCommand, drift, text, fill: format.fill };

    return (
        <div className='sources-import'>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <p className='sources-text sources-muted'>
                {classicEra ? text.classicOnly : text.foreverOnly}
                {text.instructions}
                {!classicEra && text.noShared}
            </p>
            <label className='sources-file' aria-disabled={busy || undefined}>
                <span className='sources-file__label'>{format.fill(text.choose, { file: fileName })}</span>
                <input className='sources-file__input' type='file' accept='.lua' disabled={busy} onChange={event => { const chosen = event.target.files?.[0]; event.target.value = ''; if (chosen) void viewModel.chooseFile(chosen, context); }} />
            </label>
            {message?.severity === 'error' && <div role='alert'><Message severity='error' text={message.text} live={false} /></div>}
            {message?.severity === 'success' && <div role='alert'><Message severity='success' text={message.text} live={false} /></div>}
            {file && <>
                <p className='sources-text'>{file.name} · {file.preview.label} · {file.preview.schema}</p>
                <LabeledDropdown label={text.key} value={boardKey} disabled={busy}
                    onChange={next => viewModel.chooseBoard(next)}
                    options={[{ value: '', label: text.chooseKey }, ...file.preview.boards.map(candidate => ({ value: candidate.key, label: candidate.key }))]} />
                {board && <>
                    <p className='sources-text'>
                        {format.fill(text.summary, { items: board.items, range: formatRange(formatDateTime(board.oldestObservedAt), formatDateTime(board.newestObservedAt), format.locale), skipped: board.skippedRows })}
                    </p>
                    {board.items > maxItems && <div role='alert'><Message severity='warn' text={text.overLimit} live={false} /></div>}
                    <div className='sources-import__fields'>
                        <LabeledTextInput label={text.region} value={region} disabled={busy} onChange={next => viewModel.setRegion(next)} />
                        {classicEra
                            ? <LabeledTextInput label={text.ruleset} value={ruleset} disabled={busy} help={text.rulesetClassic} onChange={next => viewModel.setRuleset(next)} />
                            : <LabeledDropdown label={text.ruleset} value={ruleset} disabled={busy} help={text.rulesetForever} onChange={next => viewModel.setRuleset(next)}
                                options={[{ value: '', label: '' }, ...Object.entries(rulesetLabels).map(([code, label]) => ({ value: code, label }))]} />}
                        <LabeledTextInput label={text.house} value={house} disabled={busy} onChange={next => viewModel.setHouse(next)} />
                    </div>
                    <Checkbox label={text.confirm} checked={confirmed} disabled={busy} onChange={value => viewModel.confirm(value)} />
                    <div><Button variant='solid' disabled={!canImport} onClick={() => void viewModel.importPrices(context)}>{text.import}</Button></div>
                </>}
            </>}
        </div>
    );
});
