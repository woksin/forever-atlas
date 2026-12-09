// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Checkbox, TextArea } from '@cratis/components/Common';
import { Dialog } from '@cratis/components/Dialogs';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { characterRolesText } from '../../Roster/Roles/characterRolesText';
import { roleOptions } from '../../Roster/Roles/roleOptions';
import type { AltRosterCoverage } from '../Comparison/Comparison';
import { rosterPlanText } from '../rosterPlanText';
import { RosterPlanEditorViewModel } from './RosterPlanEditorViewModel';
import { SetRosterPlan } from './Setting';
import './rosterPlanEditor.css';

export const RosterPlanEditor = withViewModel<RosterPlanEditorViewModel, { character: AltRosterCoverage; workspaceId: Guid; close: () => void }>(RosterPlanEditorViewModel, ({ viewModel: editor, props: { character, workspaceId, close } }) => {
    const text = useTranslation(rosterPlanText);
    const ids = useId();
    const roleText = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const planCommand = SetRosterPlan.use();
    const { busy, errors } = editor;
    const professions = editor.professionsOf(character);
    const secondarySkills = editor.secondaryOf(character);
    const roles = editor.rolesOf(character);
    const save = () => editor.save(character, workspaceId, planCommand, text.failed);
    return <Dialog title={format.fill(text.editorTitle, { name: character.name })} buttons={DialogButtons.OkCancel}
        okLabel={text.save} cancelLabel={text.cancel} isBusy={busy} dismissable={!busy}
        onClose={() => { if (!busy) close(); }}
        onCancel={() => { close(); return true; }}
        onConfirm={async () => {
            if (await save()) { close(); return true; }
            return false;
        }}>
        <div className='roster-plan-editor'>
            <div className='roster-plan-editor__field'>
                <label htmlFor={`${ids}-professions`}>{text.professions}</label>
                <TextArea id={`${ids}-professions`} rows={2} disabled={busy} aria-describedby={`${ids}-professions-hint`}
                    value={professions} onChange={value => editor.setProfessions(value)} />
                <p id={`${ids}-professions-hint`} className='roster-plan-editor__hint'>{text.skillsHint}</p>
            </div>
            <div className='roster-plan-editor__field'>
                <label htmlFor={`${ids}-secondary`}>{text.secondary}</label>
                <TextArea id={`${ids}-secondary`} rows={2} disabled={busy} aria-describedby={`${ids}-secondary-hint`}
                    value={secondarySkills} onChange={value => editor.setSecondary(value)} />
                <p id={`${ids}-secondary-hint`} className='roster-plan-editor__hint'>{text.skillsHint}</p>
            </div>
            <fieldset className='roster-plan-editor__roles' disabled={busy}>
                <legend>{text.roles}</legend>
                {roleOptions.map(role => <Checkbox key={role.value} label={roleText[role.label]} checked={roles.includes(role.value)}
                    onChange={() => editor.toggle(character, role.value)} />)}
            </fieldset>
            {errors.length > 0 && <div role='alert'><Message severity='error' text={errors.join(' ')} live={false} /></div>}
        </div>
    </Dialog>;
});
