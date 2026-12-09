// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import '../../../Design/LabeledField.css';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useTranslation } from '@cratis/arc.react';
import { SetCharacterTimer } from './Setting';
import '../../agenda.css';
import { TimerKind } from '../TimerKind';
import { timerKindOptions } from '../../agendaItems';
import { agendaText } from '../../agendaText';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { fromLocalInput } from '../../../Farming/money';
import { SetTimerFormViewModel } from './SetTimerFormViewModel';

/** Manual entry of a cooldown or lockout. Setting the same character, kind and name again updates it. */
export const SetTimerForm = withViewModel<SetTimerFormViewModel, { workspaceId: string; characters: CharacterNames }>(SetTimerFormViewModel, ({ viewModel: runner, props: { workspaceId, characters } }) => {
    const [command] = SetCharacterTimer.use();
    const text = useTranslation(agendaText);
    const form = text.timerForm;
    const fieldId = useId();
    const [characterId, setCharacterId] = useState('');
    const [kind, setKind] = useState<TimerKind>(TimerKind.professionCooldown);
    const [label, setLabel] = useState('');
    const [sharedGroup, setSharedGroup] = useState('');
    const [readyText, setReadyText] = useState('');
    const valid = !!characterId && !!label.trim();

    const save = async () => {
        if (!valid) return;
        const done = await runner.save(command, workspaceId, characterId, kind, label, sharedGroup, fromLocalInput(readyText), form.failed);
        if (done) {
            setLabel('');
            setReadyText('');
        }
    };

    return (
        <div className='agenda-fields'>
            <LabeledDropdown label={form.character} value={characterId} onChange={setCharacterId} width='170px'
                options={characters.options.map(option => ({ value: option.id, label: option.name }))} />
            <LabeledDropdown label={form.kind} value={kind} onChange={setKind} width='190px'
                options={timerKindOptions(text).map(([value, label]) => ({ value, label }))} />
            <LabeledTextInput label={form.name} value={label} onChange={setLabel} width='200px' maxLength={120} />
            <LabeledTextInput label={form.sharedGroup} value={sharedGroup} onChange={setSharedGroup} width='190px' help={form.sharedGroupHint} maxLength={120} />
            <div className='labeled-field'>
                <label htmlFor={`${fieldId}-ready`}>{form.readyAt}</label>
                <input id={`${fieldId}-ready`} type='datetime-local' value={readyText} onChange={e => setReadyText(e.target.value)}
                    aria-describedby={`${fieldId}-ready-help`} />
                <small id={`${fieldId}-ready-help`} className='labeled-field__help'>{form.readyAtHint}</small>
            </div>
            <Button variant='solid' disabled={runner.busy || !valid} onClick={save}>{form.save}</Button>
            {runner.error && <div role='alert'><Message severity='error' text={runner.error} live={false} /></div>}
        </div>
    );
});
