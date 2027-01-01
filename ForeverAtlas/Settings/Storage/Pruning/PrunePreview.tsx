// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { FoldedSection } from '../../../Design/FoldedSection';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { PreviewMarketPrune, PruneMarketAnalytics, type PruneAgeCount } from './Pruning';
import { PrunePreviewViewModel, confirmationWord } from './PrunePreviewViewModel';
import { retentionText } from './retentionText';
import './RetentionPanel.css';

const AgeCells = ({ count, number, date }: { count: PruneAgeCount; number: Intl.NumberFormat; date: (value: Date) => string }) => {
    const text = useTranslation(retentionText);
    const { fill } = useMessageFormat();
    return (
        <td className='retention-panel__number'>
            {number.format(count.rows)}
            <span className='retention-panel__caption'>
                {count.before == null ? text.kept : fill(text.pastRetention, { rows: number.format(count.pastRetention), date: date(count.before) })}
            </span>
        </td>
    );
};

export const PrunePreview = withViewModel<PrunePreviewViewModel, { revision: number }>(PrunePreviewViewModel, ({ viewModel: pruning, props: { revision } }) => {
    const text = useTranslation(retentionText);
    const { fill, locale } = useMessageFormat();
    const number = new Intl.NumberFormat(locale);
    const date = (value: Date) => new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(value));
    const [result, perform] = PreviewMarketPrune.use();
    const [sourceChoice, setSourceChoice] = useState<boolean>();
    const [command] = PruneMarketAnalytics.use();
    const { busy, confirmation, pruning: { errors, succeeded } } = pruning;
    // Before the first answer and after a failed one the data is an empty object, and children are evaluated before QueryState hides them.
    const preview = result.isReady && result.isSuccess ? result.data : undefined;

    // Saved retention changes what a prune would remove, so the dry run is read again.
    useRefreshOn(String(revision), () => void perform());

    const prune = () => pruning.prune(command, preview?.token, text.pruneFailed, perform);

    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={!preview || !preview.isAvailable} emptyMessage={text.storeUnavailable}>
            {preview && <div className='retention-panel__body'>
                <p className='retention-panel__secondary'>{text.previewNote}</p>
                <p role='status' className='retention-panel__text'>
                    {preview.rowsToRemove > 0 ? fill(text.wouldRemove, { rows: number.format(preview.rowsToRemove) }) : text.nothingToPrune}
                </p>
                <div><Button variant='ghost' disabled={busy || result.isPerforming} onClick={() => void perform()} label={text.refresh} /></div>
                {preview.rowsToRemove > 0 && <>
                    <div role='alert'><Message severity='warn' text={text.pruneWarning} live={false} /></div>
                    <div className='retention-panel__row'>
                        <LabeledTextInput label={fill(text.confirmLabel, { word: confirmationWord })} value={confirmation} disabled={busy}
                            onChange={value => pruning.setConfirmation(value)} />
                        <Button tone='critical' variant='outline' disabled={!pruning.canPrune} onClick={() => void prune()} label={text.prune} />
                    </div>
                </>}
                {succeeded && <p role='status' className='retention-panel__text retention-panel__small'>{text.pruned}</p>}
                {errors.map(error => <Message key={error} severity='error' text={error} />)}
                {preview.sources.length === 0 ? <p role='status' className='retention-panel__text'>{text.nothingStored}</p> :
                    <FoldedSection title={text.sourceBreakdown} level='h3' choice={sourceChoice} onChoose={setSourceChoice}>
                        <NativeCardTable density='compact' aria-label={text.preview}>
                            <thead><tr>
                                <th scope='col'>{text.source}</th>
                                <th scope='col' className='retention-panel__number'>{text.raw}</th>
                                <th scope='col' className='retention-panel__number'>{text.hourly}</th>
                                <th scope='col' className='retention-panel__number'>{text.daily}</th>
                            </tr></thead>
                            <tbody>{preview.sources.map(source => (
                                <tr key={source.providerId}>
                                    <th scope='row'>
                                        {source.name}{source.isFixture ? text.synthetic : ''}
                                        {source.raw.oldest != null && source.raw.newest != null && <span className='retention-panel__caption'>
                                            {fill(text.rawRange, { oldest: date(source.raw.oldest), newest: date(source.raw.newest) })}
                                        </span>}
                                    </th>
                                    <AgeCells count={source.raw} number={number} date={date} />
                                    <AgeCells count={source.hourly} number={number} date={date} />
                                    <AgeCells count={source.daily} number={number} date={date} />
                                </tr>
                            ))}</tbody>
                        </NativeCardTable>
                    </FoldedSection>}
            </div>}
        </QueryState>
    );
});
