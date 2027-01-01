// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { professionsText } from '../../professionsText';
import { RecordProfessionManually } from './ManualEntry';
import { ManualProfessionFormViewModel } from './ManualProfessionFormViewModel';
import { FoldedSection } from '../../../Design/FoldedSection';
import { isUnsavedDraft, type SectionSign } from '../../../Design/fold';
import { FreeTextSuggestInput } from '../../../Design/FreeTextSuggestInput';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import './ManualProfessionForm.css';

export interface ManualProfessionFormProps {
    characters: { characterId: Guid; characterName: string }[];
    professionKeys: string[];
}

const emptyDraft = { characterId: '', professionKey: '', skill: '', maxSkill: '' };

/** Records a profession skill by hand, for a character whose professions were not imported or are out of date. */
export const ManualProfessionForm = withViewModel<ManualProfessionFormViewModel, ManualProfessionFormProps>(ManualProfessionFormViewModel, ({ viewModel: form, props: { characters, professionKeys } }) => {
    const { manual: text, page } = useTranslation(professionsText);
    const [choice, setChoice] = useState<boolean>();
    const [saved, setSaved] = useState(emptyDraft);
    const [command] = RecordProfessionManually.use();
    const { busy, succeeded, errors } = form.feedback;
    const draft = { characterId: form.characterId, professionKey: form.professionKey, skill: form.skill, maxSkill: form.maxSkill };
    const sign: SectionSign = errors.length || !form.skillIsValid || !form.maxIsValid ? 'problem' : isUnsavedDraft(draft, [emptyDraft, saved]) ? 'unsaved' : undefined;
    const save = async () => {
        if (await form.save(command, text.failed)) setSaved(draft);
    };

    return (
        <FoldedSection title={page.manualTitle} level='h2' choice={choice} onChoose={setChoice} sign={sign}>
            <p className='professions-text professions-text--body professions-text--secondary'>{page.manualHint}</p>
            <div className='manual-profession-form'>
                <div className='manual-profession-form__fields'>
                    <LabeledDropdown className='manual-profession-form__character' label={text.character} value={form.characterId} onChange={value => { form.characterId = value; }}
                        options={characters.map(candidate => ({ value: candidate.characterId.toString(), label: candidate.characterName }))} />
                    <div className='manual-profession-form__field manual-profession-form__field--profession'>
                        <FreeTextSuggestInput label={text.profession} options={professionKeys.map(key => ({ key, label: key }))}
                            text={form.professionKey} onTextChange={value => { form.professionKey = value; }} onSelect={option => { form.professionKey = option.key; }} />
                    </div>
                    <LabeledTextInput label={text.skill} width='110px' inputMode='numeric' value={form.skill} onChange={value => { form.skill = value; }} invalid={!form.skillIsValid} />
                    <LabeledTextInput label={text.currentMaximum} width='160px' inputMode='numeric' value={form.maxSkill} onChange={value => { form.maxSkill = value; }}
                        invalid={!form.maxIsValid} help={form.maxIsValid ? text.optional : undefined} error={form.maxIsValid ? undefined : text.atLeastSkill} />
                    <Button className='manual-profession-form__save' onClick={save} disabled={busy || !form.isValid}>{busy ? text.saving : text.record}</Button>
                </div>
                {succeeded && <div role='alert'><Message severity='success' text={text.recorded} live={false} /></div>}
                {errors.map(error => <Message key={error} severity='error' text={error} />)}
            </div>
        </FoldedSection>
    );
});
