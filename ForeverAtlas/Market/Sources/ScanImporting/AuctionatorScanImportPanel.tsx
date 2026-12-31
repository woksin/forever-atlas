// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { AuctionatorMarketPreview, PreviewAuctionatorScan } from '../ScanPreviewing/ScanPreviewing';
import { ImportAuctionatorScan } from './ScanImporting';
import { AuctionatorScanImportPanelViewModel } from './AuctionatorScanImportPanelViewModel';
import { useSourceAttention } from '../Registry/sourceAttention';
import { useSourcesLabels } from '../useSourcesLabels';
import { formatRange } from '../../../Design/evidence';
import { useTranslation } from '@cratis/arc.react';
import { onboardingText } from '../../../Onboarding/onboardingText';
import '../SourcesViews.css';

/**
 * Manual import of the player's own Auctionator scan: choose the file, review what was recognized, map each realm and faction key
 * to a market by hand, then import. No market scope is suggested from the addon's key.
 */
export const AuctionatorScanImportPanel = withViewModel<AuctionatorScanImportPanelViewModel, { workspaceId?: Guid }>(AuctionatorScanImportPanelViewModel, ({ viewModel, props: { workspaceId } }) => {
    const { text: sources, format, dateTime: formatDateTime } = useSourcesLabels();
    const text = sources.scanImport;
    const { mapping: { rulesetLabels } } = useTranslation(onboardingText);
    const datingText = (market: AuctionatorMarketPreview, determinable: boolean) => {
        if (!determinable || market.itemsDatedByScanDay === 0) return text.fileTimeOnly;
        const range = formatRange(formatDateTime(market.oldestObservedAt), formatDateTime(market.newestObservedAt), format.locale);
        const undated = market.pricedItems - market.itemsDatedByScanDay;
        return undated > 0 ? format.fill(text.byScanDayWithUndated, { range, undated }) : format.fill(text.byScanDay, { range });
    };
    const [previewCommand] = PreviewAuctionatorScan.use();
    const [importCommand] = ImportAuctionatorScan.use();
    const { file, preview, busy, message, mapped, halfMapped } = viewModel;
    useSourceAttention(message && message.severity !== 'success' ? 'problem' : file ? 'unsaved' : undefined);

    if (!workspaceId) return <p className='sources-text sources-muted'>{sources.selectWorkspaceToImport}</p>;

    const context = { workspaceId, preview: previewCommand, import: importCommand, text, fill: format.fill };

    return (
        <div className='sources-import sources-import--scan'>
            <p className='sources-text sources-muted'>{text.instructions}</p>
            <label className='sources-file' aria-disabled={busy || undefined}>
                <span className='sources-file__label'>{busy ? text.working : text.choose}</span>
                <input className='sources-file__input' type='file' accept='.lua' disabled={busy} onChange={event => {
                    const chosen = event.target.files?.[0];
                    event.target.value = '';
                    if (chosen) void viewModel.chooseFile(chosen, context);
                }} />
            </label>
            {message?.severity === 'error' && <div role='alert'><Message severity='error' text={message.text} live={false} /></div>}
            {message && message.severity !== 'error' && <Message severity={message.severity} text={message.text} />}
            {file && preview && (
                <div className='sources-import'>
                    <p className='sources-text'>
                        <strong>{file.name}</strong> · {preview.label} · {format.fill(text.fileLine, { schema: preview.schemaVersion, time: formatDateTime(file.modifiedAt) })}
                    </p>
                    {preview.warnings.map(warning => <div key={warning} role='alert'><Message severity='info' text={warning} live={false} /></div>)}
                    <div role='alert'><Message severity='warn' text={text.enterScope} live={false} /></div>
                    <NativeCardTable layout='scroll' aria-label={text.tableLabel}>
                        <thead>
                            <tr>
                                <th scope='col'>{text.keyInFile}</th>
                                <th scope='col'>{text.pricedItems}</th>
                                <th scope='col'>{text.observed}</th>
                                <th scope='col'>{text.belongsTo}</th>
                            </tr>
                        </thead>
                        <tbody>
                            {preview.markets.map(market => (
                                <tr key={market.providerMarketKey}>
                                    <th scope='row'>{market.providerMarketKey || text.blankKey}</th>
                                    {market.isReadable ? (
                                        <>
                                            <td>
                                                {market.pricedItems}
                                                {market.invalidRows + market.skippedItemKeys > 0 && (
                                                    <div className='sources-muted-caption'>
                                                        {format.fill(text.unusable, { invalid: market.invalidRows, skipped: market.skippedItemKeys })}
                                                    </div>
                                                )}
                                            </td>
                                            <td>{datingText(market, preview.scanDaysDeterminable)}</td>
                                            <td>
                                                <div className='sources-row'>
                                                    {(['region', 'ruleset', 'house'] as const).map(part => {
                                                        const value = viewModel.draft(market.providerMarketKey, part);
                                                        const onChange = (next: string) => viewModel.setPart(market.providerMarketKey, part, next);
                                                        return part === 'ruleset'
                                                            ? <LabeledDropdown key={part} label={text[part]} value={value} onChange={onChange} disabled={busy}
                                                                aria-label={format.fill(text.partLabel, { part: text[part], key: market.providerMarketKey })}
                                                                options={Object.entries(rulesetLabels).map(([code, label]) => ({ value: code, label }))} />
                                                            : <LabeledTextInput key={part} label={text[part]} value={value} onChange={onChange} disabled={busy} maxLength={40}
                                                                aria-label={format.fill(text.partLabel, { part: text[part], key: market.providerMarketKey })} />;
                                                    })}
                                                </div>
                                            </td>
                                        </>
                                    ) : (
                                        <td colSpan={3}>{format.fill(text.notReadable, { reason: market.unreadableReason ?? '' })}</td>
                                    )}
                                </tr>
                            ))}
                        </tbody>
                    </NativeCardTable>
                    {halfMapped && <p className='sources-text sources-warning'>{text.halfMapped}</p>}
                    <div className='sources-row sources-actions'>
                        <Button variant='solid' onClick={() => void viewModel.importScan(context)} disabled={busy || mapped.length === 0}>
                            {busy ? text.importing : format.fill(text.importMapped, { count: mapped.length })}
                        </Button>
                        <Button variant='ghost' onClick={() => viewModel.reset()} disabled={busy}>{text.discard}</Button>
                    </div>
                </div>
            )}
        </div>
    );
});
