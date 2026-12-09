// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useContext, useState } from 'react';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { Button, Surface } from '@cratis/components/Common';
import { ProgressBar, Tag, type TagSeverity } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { onboardingText } from '../onboardingText';
import { AddonCompatibilityForWorkspace } from '../../Settings/Addons/Report/Report';
import { ImportHistory } from '../../Accounts/Import/History/History';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { BrowserNotificationContext } from '../../Notifications/BrowserNotificationContext';
import { cellOf, summarize } from '../../Settings/Coverage/coverage';
import { buildChecklist, ChecklistInput, StepState } from './checklist';
import './SetupChecklist.css';

const stateSeverity: Record<StepState, TagSeverity> = { done: 'success', todo: 'warn', na: 'secondary' };

const dismissKey = (workspaceId?: string) => `forever-atlas.setup-checklist.dismissed.${workspaceId ?? 'none'}`;

/** Setup progress derived from existing reads only. Dismissal is stored in this browser per workspace. */
export const SetupChecklist = ({ workspaceId, prioritySteps }: { workspaceId?: string; prioritySteps?: ReactNode }) => {
    const { checklist: text } = useTranslation(onboardingText);
    const format = useMessageFormat();
    const id = workspaceId ? Guid.parse(workspaceId) : undefined;
    const [report] = AddonCompatibilityForWorkspace.when(!!id).use(id ? { workspaceId: id } : undefined);
    const [history] = ImportHistory.when(!!id).use(id ? { workspaceId: id } : undefined);
    const [roster] = CharactersInWorkspace.when(!!id).use(id ? { workspaceId: id } : undefined);
    const notifications = useContext(BrowserNotificationContext);
    const [dismissed, setDismissed] = useState(() => localStorage.getItem(dismissKey(workspaceId)) === '1');

    const setDismiss = (value: boolean) => {
        if (value) localStorage.setItem(dismissKey(workspaceId), '1'); else localStorage.removeItem(dismissKey(workspaceId));
        setDismissed(value);
    };

    const latest = report.data[0];
    const characters = roster.isReady && roster.hasData ? roster.data : [];
    const input: ChecklistInput = {
        hasWorkspace: !!workspaceId,
        report: latest && {
            targetInterface: latest.targetInterface, scannedAt: latest.scannedAt,
            addons: latest.addons.map(addon => ({
                folder: addon.folder, title: addon.title, interfaceMatch: addon.interfaceMatch, hasFiles: addon.files.length > 0,
                known: addon.known && { name: addon.known.name, adapter: addon.known.adapter, importPath: addon.known.importPath },
            })),
        },
        imports: (history.isReady && history.hasData ? history.data : []).map(batch => ({ sourceName: String(batch.sourceName), viaConnector: !!batch.viaConnector, isDemo: batch.isDemo })),
        characters: characters.map(c => ({ region: String(c.region ?? ''), ruleset: String(c.ruleset ?? ''), faction: c.faction ?? undefined })),
        notifications: !notifications ? 'unavailable' : notifications.enabled ? 'enabled' : 'disabled',
        coverage: summarize(Object.fromEntries(characters.map(c => [c.id.toString(), [
            cellOf('bags', { completeness: c.bagsCompleteness, observedAt: c.bagsObservedAt }),
            cellOf('bank', { completeness: c.bankCompleteness, observedAt: c.bankObservedAt }),
            cellOf('currency', { completeness: c.currencyCompleteness, observedAt: c.currencyObservedAt }),
        ]]))),
    };
    const steps = buildChecklist(input, { text, format });
    const applicable = steps.filter(step => step.state !== 'na');
    const done = applicable.filter(step => step.state === 'done').length;

    if (dismissed) return <div><Button size='small' variant='ghost' tone='accent' label={text.show} onClick={() => setDismiss(false)} /></div>;
    return (
        <Surface as='section' aria-label={text.ariaLabel} className='setup-checklist'>
            <div className='setup-checklist__header'>
                <h2 className='setup-checklist__heading'>{format.fill(text.title, { done, total: applicable.length })}</h2>
                <Button size='small' variant='ghost' tone='accent' label={text.dismiss} onClick={() => setDismiss(true)} />
            </div>
            <ProgressBar mode='determinate' showValue={false} value={applicable.length === 0 ? 0 : (done / applicable.length) * 100} aria-label={text.progress} />
            <p className='setup-checklist__copy'>{text.intro}</p>
            {prioritySteps}
            <ul className='setup-checklist__steps' role='list'>
                {steps.map(step => (
                    <li key={step.id}>
                        <div className='setup-checklist__step-header'>
                            <Tag rounded severity={stateSeverity[step.state]} value={(text.state as Record<StepState, string>)[step.state]} className='setup-checklist__state' />
                            <h6 className='setup-checklist__step-title'>{step.title}</h6>
                        </div>
                        <p className='setup-checklist__copy'>{step.why}{step.next ? ` ${step.next}` : ''}</p>
                        {/* The Components Button has no router-link root in v4.82.0. */}
                        {step.link && step.state !== 'done' && <AtlasLinkButton size='small' variant='ghost' to={step.link}>{step.linkLabel ?? text.open}</AtlasLinkButton>}
                    </li>
                ))}
            </ul>
        </Surface>
    );
};
