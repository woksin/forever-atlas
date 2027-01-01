// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, NumberInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { FoldedSection } from '../../../Design/FoldedSection';
import { SectionSignTag } from '../../../Design/SectionSignTag';
import { isUnsavedDraft, type SectionSign } from '../../../Design/fold';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { MarketRetentionOption, MarketRetentionOptions, SetMarketRetention } from '../Retention/Retention';
import { PrunePreview } from './PrunePreview';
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

interface RetentionFormProps {
    options: MarketRetentionOption[];
    onSaved: () => void;
    onSign: (sign: SectionSign) => void;
    sourceChoices: Readonly<Record<string, boolean>>;
    onChooseSource: (source: string, open: boolean) => void;
}

const RetentionForm = withViewModel<RetentionFormViewModel, RetentionFormProps>(RetentionFormViewModel, ({ viewModel: form, props: { options, onSaved, onSign, sourceChoices, onChooseSource } }) => {
    const text = useTranslation(retentionText);
    const { fill } = useMessageFormat();
    const [command] = SetMarketRetention.use();
    const { busy, drafts, saving: { errors, succeeded } } = form;
    const sign = errors.length || drafts.some(draft => !isValidDraft(draft)) ? 'problem' : isUnsavedDraft(drafts, [form.savedDrafts]) ? 'unsaved' : undefined;
    useEffect(() => {
        onSign(sign);
        return () => onSign(undefined);
    }, [onSign, sign]);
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
                    const saved = form.savedDrafts.find(entry => entry.providerId === draft.providerId);
                    const sourceSign = !isValidDraft(draft) ? 'problem' : isUnsavedDraft(draft, [saved]) ? 'unsaved' : undefined;
                    const name = `${option?.name ?? draft.providerId}${option?.isFixture ? text.synthetic : ''}`;
                    return (
                        <li key={draft.providerId} className='retention-panel__item'>
                            <details open={sourceChoices[draft.providerId] ?? false} onToggle={event => {
                                const next = event.currentTarget.open;
                                if (event.target === event.currentTarget && next !== (sourceChoices[draft.providerId] ?? false)) onChooseSource(draft.providerId, next);
                            }}>
                                <summary className='retention-panel__summary'>
                                    <span className='retention-panel__source'>{name}</span><SectionSignTag sign={sourceSign} />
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

/** Retention per source, the dry run of a prune, and the confirmed prune of the analytical market store. */
export const RetentionPanel = () => {
    const text = useTranslation(retentionText);
    const [options, reload] = MarketRetentionOptions.use();
    const [choice, setChoice] = useState<boolean>();
    const [sourceChoices, setSourceChoices] = useState<Record<string, boolean>>({});
    const [formSign, setFormSign] = useState<SectionSign>();
    const sign = !options.isAuthorized || (options.isReady && !options.isPerforming && !options.isSuccess) ? 'problem' : formSign;
    const [revision, setRevision] = useState(0);
    const saved = () => {
        setRevision(current => current + 1);
        void reload();
    };

    return (
        <div className='retention-panel'>
            <p className='retention-panel__secondary'>{text.intro}</p>
            <FoldedSection title={text.settings} level='h3' choice={choice} onChoose={setChoice} sign={sign}>
                <div id='retention' tabIndex={-1} role='region' aria-label={text.settings} className='retention-panel__section'>
                    <QueryState {...options} hasData={options.hasData} isEmpty={options.data.length === 0} emptyMessage={text.noSources}>
                        <RetentionForm key={JSON.stringify(options.data.map(option => option.rule))} options={options.data} onSaved={saved} onSign={setFormSign}
                            sourceChoices={sourceChoices} onChooseSource={(source, open) => setSourceChoices(current => ({ ...current, [source]: open }))} />
                    </QueryState>
                </div>
            </FoldedSection>
            <section className='retention-panel__section'>
                <h3 className='retention-panel__heading'>{text.preview}</h3>
                <PrunePreview revision={revision} />
            </section>
        </div>
    );
};
