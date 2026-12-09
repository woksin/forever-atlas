// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AdapterStatus } from '../../Settings/Addons/AdapterStatus';
import { InterfaceMatch } from '../../Settings/Addons/InterfaceMatch';
import type { useMessageFormat } from '../../Localization/useMessageFormat';
import type { onboardingText } from '../onboardingText';

export type StepState = 'done' | 'todo' | 'na';

export interface ChecklistStep {
    id: string;
    title: string;
    state: StepState;
    /** Why the step has this state, from real workspace data. */
    why: string;
    /** The next action; empty when there is nothing to do. */
    next?: string;
    /** In-app route, optionally with an anchor or query. */
    link?: string;
    linkLabel?: string;
}

export interface ChecklistAddon {
    folder: string;
    title?: string | null;
    interfaceMatch: InterfaceMatch;
    hasFiles: boolean;
    known?: { name: string; adapter: AdapterStatus | number; importPath?: string | null } | null;
}

/** The localized checklist copy and the formatter that fills its placeholders. */
export interface ChecklistLocale {
    text: ReturnType<typeof onboardingText.forLocale>['checklist'];
    format: ReturnType<typeof useMessageFormat>;
}

export interface ChecklistInput {
    hasWorkspace: boolean;
    isDemo?: boolean;
    report?: { targetInterface: number; scannedAt: Date | string; addons: ChecklistAddon[] };
    imports: { sourceName: string; viaConnector: boolean; isDemo: boolean }[];
    characters: { region?: string; ruleset?: string; faction?: string }[];
    notifications: 'enabled' | 'disabled' | 'unavailable';
    coverage: { fresh: number; total: number; characters: number };
}

const isMissing = (value?: string) => value == null || value === '' || value === 'Unknown';

/** Steps for each detected third-party addon; the adapter catalog on the server decides which have adapters. */
export const addonSteps = (input: ChecklistInput, { text }: ChecklistLocale): ChecklistStep[] => {
    const seen = new Set<string>();
    const steps: ChecklistStep[] = [];
    for (const addon of input.report?.addons ?? []) {
        const known = addon.known;
        if (!known || addon.folder.toLowerCase() === 'foreveratlas' || seen.has(known.name)) continue;
        seen.add(known.name);
        const id = `addon-${addon.folder.toLowerCase()}`;
        if (known.adapter !== AdapterStatus.supported) {
            steps.push({ id, title: `${known.name}`, state: 'na',
                why: known.adapter === AdapterStatus.planned ? text.addonPlanned : text.addonNoAdapter,
                next: text.addonNoAdapterNext });
            continue;
        }
        const first = known.name.split(/[ /]/)[0].toLowerCase();
        const imported = input.imports.some(batch => !batch.isDemo && batch.sourceName.toLowerCase().includes(first));
        steps.push({ id, title: `${known.name}`, state: imported ? 'done' : 'todo',
            why: imported ? text.addonImported : text.addonNotImported,
            next: addon.hasFiles ? text.addonImportNext : text.addonLogout,
            link: known.importPath ?? undefined, linkLabel: text.addonOpenImport });
    }
    return steps;
};

export const buildChecklist = (input: ChecklistInput, locale: ChecklistLocale): ChecklistStep[] => {
    const { text, format } = locale;
    const addon = input.report?.addons.find(entry => entry.folder.toLowerCase() === 'foreveratlas');
    const real = input.imports.filter(batch => !batch.isDemo);
    const unmapped = input.characters.filter(c => isMissing(c.region) || isMissing(c.ruleset) || isMissing(c.faction)).length;
    const { fresh, total, characters } = input.coverage;
    return [
        { id: 'workspace', title: text.workspaceTitle, state: input.hasWorkspace ? 'done' : 'todo',
            why: input.hasWorkspace ? text.workspaceDone : text.workspaceTodo, next: input.hasWorkspace ? undefined : text.workspaceNext, link: input.hasWorkspace ? undefined : '/welcome', linkLabel: text.workspaceLink },
        { id: 'connector', title: text.connectorTitle,
            state: input.report || input.imports.some(batch => batch.viaConnector) ? 'done' : 'todo',
            why: input.report ? format.fill(text.connectorReport, { time: format.dateTime(input.report.scannedAt) }) : input.imports.some(batch => batch.viaConnector) ? text.connectorImport : text.connectorNone,
            next: input.report ? undefined : text.connectorNext },
        { id: 'addon', title: text.addonTitle,
            state: !input.report ? 'todo' : addon && addon.interfaceMatch === InterfaceMatch.matches ? 'done' : 'todo',
            why: !input.report ? text.addonNoReport : !addon ? text.addonNotFound
                : addon.interfaceMatch === InterfaceMatch.matches ? format.fill(text.addonMatches, { interface: input.report.targetInterface }) : text.addonMismatch,
            next: !input.report ? text.addonSend : !addon ? text.addonInstall : addon.interfaceMatch === InterfaceMatch.matches ? undefined : text.addonUpdate,
            link: '/settings#addons', linkLabel: text.addonLink },
        { id: 'import', title: text.importTitle, state: real.length > 0 ? 'done' : 'todo',
            why: real.length > 0 ? format.fill(text.importDone, { count: real.length }) : input.imports.length > 0 ? text.importDemoOnly : text.importNone,
            next: real.length > 0 ? undefined : text.importNext, link: '/settings#import-atlas', linkLabel: text.importLink },
        { id: 'mapping', title: text.mappingTitle, state: input.characters.length === 0 ? 'na' : unmapped === 0 ? 'done' : 'todo',
            why: input.characters.length === 0 ? text.mappingNone : unmapped === 0 ? text.mappingAll : format.fill(text.mappingSome, { unmapped, total: input.characters.length }),
            next: unmapped > 0 ? text.mappingNext : undefined, link: unmapped > 0 ? '/settings#sources' : undefined, linkLabel: text.mappingLink },
        ...addonSteps(input, locale),
        { id: 'notifications', title: text.notificationsTitle, state: input.notifications === 'enabled' ? 'done' : input.notifications === 'unavailable' ? 'na' : 'todo',
            why: input.notifications === 'enabled' ? text.notificationsOn : input.notifications === 'unavailable' ? text.notificationsUnavailable : text.notificationsOff,
            next: input.notifications === 'disabled' ? text.notificationsNext : undefined, link: '/settings', linkLabel: text.notificationsLink },
        { id: 'coverage', title: text.coverageTitle, state: characters === 0 ? 'na' : total > 0 && fresh === total ? 'done' : 'todo',
            why: characters === 0 ? text.coverageNone : format.fill(text.coverageSome, { fresh, total, characters }),
            next: characters > 0 && fresh < total ? text.coverageNext : undefined, link: '/settings/coverage', linkLabel: text.coverageLink },
    ];
};
