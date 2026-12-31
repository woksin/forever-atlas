// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, NumberInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { MarketRetentionOption, MarketRetentionOptions, SetMarketRetention } from '../Retention/Retention';
import { PreviewMarketPrune, PruneMarketAnalytics, type PruneAgeCount } from './Pruning';
import { PrunePreviewViewModel, confirmationWord } from './PrunePreviewViewModel';
import { RetentionFormViewModel, isValidDraft, maximumDays, minimumRawDays } from './RetentionFormViewModel';
import { retentionText } from './retentionText';
import './RetentionPanel.css';

interface DaysFieldProps {
    label: string;
    value: string;
    disabled: boolean;
    invalid: boolean;
    description?: string;
    onChange: (value: string) => void;
}

// The draft stays text, so validDraft keeps refusing exactly what it refused before.
const DaysField = ({ label, value, disabled, invalid, description, onChange }: DaysFieldProps) => {
    const id = useId();
    return (
        <div className='retention-panel__field'>
            <label htmlFor={id}>{label}</label>
            <NumberInput id={id} value={value.trim() === '' ? null : Number(value)} disabled={disabled} invalid={invalid} description={description}
                useGrouping={false} maximumFractionDigits={20} showSteppers={false} onChange={next => onChange(next === null ? '' : String(next))} />
        </div>
    );
};

const RetentionForm = withViewModel<RetentionFormViewModel, { options: MarketRetentionOption[]; onSaved: () => void }>(RetentionFormViewModel, ({ viewModel: form, props: { options, onSaved } }) => {
    const text = useTranslation(retentionText);
    const { fill } = useMessageFormat();
    const [command] = SetMarketRetention.use();
    const { busy, drafts, saving: { errors, succeeded } } = form;
    const custom = options.some(option => !option.isDefault);
    const save = async (useDefault: boolean) => {
        if (await form.save(command, useDefault, text.saveFailed)) onSaved();
    };

    return (
        <div className='retention-panel__body'>
            <p role='status' className='retention-panel__text'>{custom ? text.custom : text.usingDefault}</p>
            <ul className='retention-panel__list'>
                {drafts.map(draft => {
                    const option = options.find(candidate => candidate.providerId === draft.providerId);
                    const name = `${option?.name ?? draft.providerId}${option?.isFixture ? text.synthetic : ''}`;
                    return (
                        <li key={draft.providerId} className='retention-panel__item'>
                            <details>
                                <summary className='retention-panel__summary'>
                                    <span className='retention-panel__source'>{name}</span>
                                    <span className='retention-panel__caption'>{fill(text.rule, { raw: draft.raw, hourly: draft.hourly, daily: draft.daily.trim() === '' ? text.dailyForever : fill(text.dailyFor, { days: draft.daily }) })}</span>
                                </summary>
                                <div className='retention-panel__row'>
                                    <DaysField label={fill(text.rawDays, { name })} value={draft.raw} disabled={busy} invalid={!isValidDraft(draft)}
                                        onChange={value => form.change(draft.providerId, 'raw', value)} />
                                    <DaysField label={fill(text.hourlyDays, { name })} value={draft.hourly} disabled={busy} invalid={!isValidDraft(draft)}
                                        onChange={value => form.change(draft.providerId, 'hourly', value)} />
                                    <DaysField label={fill(text.dailyDays, { name })} value={draft.daily} disabled={busy} invalid={!isValidDraft(draft)}
                                        description={text.dailyKept} onChange={value => form.change(draft.providerId, 'daily', value)} />
                                </div>
                            </details>
                        </li>
                    );
                })}
            </ul>
            <p className='retention-panel__secondary retention-panel__small'>{fill(text.limits, { minimum: minimumRawDays, maximum: maximumDays })}</p>
            <div className='retention-panel__row'>
                <Button disabled={!form.canSave} onClick={() => void save(false)} label={text.save} />
                <Button variant='ghost' disabled={busy || !custom} onClick={() => void save(true)} label={text.restoreDefault} />
            </div>
            {succeeded && <p role='status' className='retention-panel__text retention-panel__small'>{text.saved}</p>}
            {errors.map(error => <Message key={error} severity='error' text={error} />)}
        </div>
    );
});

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

const PrunePreview = withViewModel<PrunePreviewViewModel, { revision: number }>(PrunePreviewViewModel, ({ viewModel: pruning, props: { revision } }) => {
    const text = useTranslation(retentionText);
    const { fill, locale } = useMessageFormat();
    const number = new Intl.NumberFormat(locale);
    const date = (value: Date) => new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(value));
    const [result, perform] = PreviewMarketPrune.use();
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
                {preview.sources.length === 0 ? <p role='status' className='retention-panel__text'>{text.nothingStored}</p> :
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
                    </NativeCardTable>}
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
            </div>}
        </QueryState>
    );
});

/** Retention per source, the dry run of a prune, and the confirmed prune of the analytical market store. */
export const RetentionPanel = () => {
    const text = useTranslation(retentionText);
    const [options, reload] = MarketRetentionOptions.use();
    const [revision, setRevision] = useState(0);
    const saved = () => {
        setRevision(current => current + 1);
        void reload();
    };

    return (
        <div className='retention-panel'>
            <p className='retention-panel__secondary'>{text.intro}</p>
            <section className='retention-panel__section'>
                <h3 className='retention-panel__heading'>{text.settings}</h3>
                <QueryState {...options} hasData={options.hasData} isEmpty={options.data.length === 0} emptyMessage={text.noSources}>
                    <RetentionForm key={JSON.stringify(options.data.map(option => option.rule))} options={options.data} onSaved={saved} />
                </QueryState>
            </section>
            <section className='retention-panel__section'>
                <h3 className='retention-panel__heading'>{text.preview}</h3>
                <PrunePreview revision={revision} />
            </section>
        </div>
    );
};
