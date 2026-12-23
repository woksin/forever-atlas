// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useMemo } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Switch } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { ContrastPreference, DisplayPreferences, MotionPreference, RowDensity, TimePreference, defaultDisplayPreferences, formatDateTime, textScaleSteps } from '../../Design/DisplayPreferences';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { settingsText } from '../settingsText';
import { settingsChangesText } from '../Changes/settingsChangesText';
import { useSettingsAnchor } from '../Search/useSettingsAnchor';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { QueryState } from '../../Design/QueryState';
import { AccessibilityFormViewModel } from './AccessibilityFormViewModel';
import { ResetAccessibilityPreferences } from './Resetting/Resetting';
import { AccessibilityForWorkspace, SetAccessibilityPreferences } from './Preferences/Preferences';
import { displayFromServer } from './preferenceMapping';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import './AccessibilitySettingsPage.css';

const DisplayFields = ({ draft, change }: { draft: DisplayPreferences; change: (patch: Partial<DisplayPreferences>) => void }) => {
    const { accessibility: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    const chipIconsHelpId = useId();
    return (
        <>
            <LabeledDropdown label={text.motion} value={draft.reducedMotion} onChange={reducedMotion => change({ reducedMotion })} help={text.motionHelp}
                options={[
                    { value: 'system', label: text.followSystem },
                    { value: 'on', label: text.on },
                    { value: 'off', label: text.off },
                ] satisfies { value: MotionPreference; label: string }[]} />
            <LabeledDropdown label={text.contrast} value={draft.contrast} onChange={contrast => change({ contrast })} help={text.contrastHelp}
                options={[
                    { value: 'standard', label: text.standard },
                    { value: 'high', label: text.high },
                ] satisfies { value: ContrastPreference; label: string }[]} />
            <LabeledDropdown label={text.textSize} value={draft.textScalePercent} onChange={textScalePercent => change({ textScalePercent })} help={text.textSizeHelp}
                options={textScaleSteps.map(step => ({ value: step, label: `${step}%` }))} />
            <LabeledDropdown label={text.timeFormat} value={draft.timeFormat} onChange={timeFormat => change({ timeFormat })}
                help={format.fill(text.timeExample, { example: formatDateTime(new Date(2026, 0, 31, 17, 5), draft.timeFormat, format.locale) })}
                options={[
                    { value: 'system', label: text.followSystem },
                    { value: 'hour24', label: text.hour24 },
                    { value: 'hour12', label: text.hour12 },
                ] satisfies { value: TimePreference; label: string }[]} />
            <LabeledDropdown label={text.device.density} value={draft.rowDensity} onChange={rowDensity => change({ rowDensity })} help={text.device.densityHelp}
                options={[
                    { value: 'standard', label: text.device.densityStandard },
                    { value: 'compact', label: text.device.densityCompact },
                    { value: 'relaxed', label: text.device.densityRelaxed },
                ] satisfies { value: RowDensity; label: string }[]} />
            <div className='accessibility-settings__switch'>
                <Switch label={text.device.chipIcons} checked={draft.chipIcons} onChange={chipIcons => change({ chipIcons })}
                    aria-describedby={chipIconsHelpId} />
                <small id={chipIconsHelpId} className='accessibility-settings__help'>{text.device.chipIconsHelp}</small>
            </div>
        </>
    );
};

const WorkspaceForm = withViewModel<AccessibilityFormViewModel, { workspaceId: Guid }>(AccessibilityFormViewModel, ({ viewModel: form, props: { workspaceId } }) => {
    const { accessibility: text } = useTranslation(settingsText);
    const [query] = AccessibilityForWorkspace.use({ workspaceId });
    const [command] = SetAccessibilityPreferences.use();
    const [resetCommand] = ResetAccessibilityPreferences.use();
    const stored = query.data[0];
    const initial = useMemo(() => stored ? displayFromServer(stored) : defaultDisplayPreferences, [stored]);
    useEffect(() => form.load(initial), [form, initial]);

    return (
        <QueryState {...query} hasData={query.hasData} isEmpty={false}>
            <div className='accessibility-settings__form'>
                <DisplayFields draft={form.draft} change={patch => form.change(patch)} />
                <div className='accessibility-settings__actions'>
                    <Button disabled={form.busy} onClick={() => void form.save(command, workspaceId, text.saveFailed)}>{text.save}</Button>
                    <Button variant='ghost' disabled={form.busy || !stored} onClick={() => void form.reset(resetCommand, workspaceId, text.saveFailed)}>{text.resetWorkspace}</Button>
                </div>
                <div role='status'>{form.saved && <Message severity='success' text={text.saved} live={false} />}</div>
                {form.error && <div role='alert'><Message severity='error' text={form.error} live={false} /></div>}
            </div>
        </QueryState>
    );
});

const DeviceForm = () => {
    const { accessibility: { device: text } } = useTranslation(settingsText);
    const { device, preferences, resolved, setDevice } = useAccessibility();
    return (
        <section className='accessibility-settings__form accessibility-settings__anchor' id='device-display' tabIndex={-1} aria-label={text.title}>
            <h2 className='accessibility-settings__heading'>{text.title}</h2>
            <p className='accessibility-settings__note'>{text.intro}</p>
            {device ? <>
                <div role='alert'><Message severity='info' text={text.active} live={false} /></div>
                <DisplayFields draft={preferences} change={patch => setDevice({ ...device, ...patch })} />
                <div><Button variant='outline' onClick={() => setDevice(undefined)}>{text.reset}</Button></div>
            </> : <div><Button variant='outline' onClick={() => setDevice({ ...preferences, contrast: resolved.highContrast ? 'high' : 'standard' })}>{text.enable}</Button></div>}
        </section>
    );
};

export const AccessibilitySettingsPage = () => {
    const { accessibility: text } = useTranslation(settingsText);
    const { workspaceDisplay } = useTranslation(settingsChangesText);
    const { selected } = useSelectedWorkspace();
    const workspaceId = selected?.id;
    useSettingsAnchor(workspaceId?.toString());

    return (
        <div className='accessibility-settings'>
            <h1 className='accessibility-settings__title'>{text.title}</h1>
            <div><AtlasLinkButton variant='ghost' to='/settings'>{text.back}</AtlasLinkButton></div>
            <p className='accessibility-settings__note'>{text.intro}</p>
            {workspaceId
                ? <section className='accessibility-settings__anchor' id='workspace-display' tabIndex={-1} aria-label={workspaceDisplay}>
                    <WorkspaceForm key={workspaceId.toString()} workspaceId={workspaceId} />
                </section>
                : <div role='alert'><Message severity='info' text={text.noWorkspace} live={false} /></div>}
            <DeviceForm />
            <p className='accessibility-settings__note accessibility-settings__note--small'>{text.languageNote}</p>
        </div>
    );
};
