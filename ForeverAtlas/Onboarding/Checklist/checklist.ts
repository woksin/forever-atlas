// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AdapterStatus } from '../../Settings/Addons/AdapterStatus';
import { InterfaceMatch } from '../../Settings/Addons/InterfaceMatch';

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
export const addonSteps = (input: ChecklistInput): ChecklistStep[] => {
    const seen = new Set<string>();
    const steps: ChecklistStep[] = [];
    for (const addon of input.report?.addons ?? []) {
        const known = addon.known;
        if (!known || addon.folder.toLowerCase() === 'foreveratlas' || seen.has(known.name)) continue;
        seen.add(known.name);
        const id = `addon-${addon.folder.toLowerCase()}`;
        if (known.adapter !== AdapterStatus.supported) {
            steps.push({ id, title: `${known.name}`, state: 'na',
                why: known.adapter === AdapterStatus.planned ? 'Detected. An adapter is planned but not built.' : 'Detected. No adapter exists.',
                next: 'No adapter: nothing to import from this addon.' });
            continue;
        }
        const first = known.name.split(/[ /]/)[0].toLowerCase();
        const imported = input.imports.some(batch => !batch.isDemo && batch.sourceName.toLowerCase().includes(first));
        steps.push({ id, title: `${known.name}`, state: imported ? 'done' : 'todo',
            why: imported ? 'Detected, adapter supported, and an import from it is recorded.' : 'Detected and its adapter is supported; no import from it is recorded yet (Auctionator scans and AutoBiographer journeys are not listed in import history).',
            next: addon.hasFiles ? 'Import its SavedVariables.' : 'Log out of the game once so it writes its SavedVariables, then import.',
            link: known.importPath ?? undefined, linkLabel: 'Open import' });
    }
    return steps;
};

export const buildChecklist = (input: ChecklistInput): ChecklistStep[] => {
    const addon = input.report?.addons.find(entry => entry.folder.toLowerCase() === 'foreveratlas');
    const real = input.imports.filter(batch => !batch.isDemo);
    const unmapped = input.characters.filter(c => isMissing(c.region) || isMissing(c.ruleset) || isMissing(c.faction)).length;
    const { fresh, total, characters } = input.coverage;
    return [
        { id: 'workspace', title: 'Workspace exists', state: input.hasWorkspace ? 'done' : 'todo',
            why: input.hasWorkspace ? 'A workspace is selected.' : 'No workspace exists.', next: input.hasWorkspace ? undefined : 'Finish the setup wizard.', link: input.hasWorkspace ? undefined : '/welcome', linkLabel: 'Open wizard' },
        { id: 'connector', title: 'Connector paired or addon report received',
            state: input.report || input.imports.some(batch => batch.viaConnector) ? 'done' : 'todo',
            why: input.report ? `An addon report was received (scanned ${new Date(input.report.scannedAt).toLocaleString()}).` : input.imports.some(batch => batch.viaConnector) ? 'A connector import is recorded.' : 'No addon report and no connector import yet. The connector is optional.',
            next: input.report ? undefined : 'Run "addons --send" with the connector, or skip it and import files by hand.' },
        { id: 'addon', title: 'Forever Atlas addon detected, Interface matches',
            state: !input.report ? 'todo' : addon && addon.interfaceMatch === InterfaceMatch.matches ? 'done' : 'todo',
            why: !input.report ? 'No addon report to judge from.' : !addon ? 'The Forever Atlas addon was not found in the scanned folder.'
                : addon.interfaceMatch === InterfaceMatch.matches ? `Found, and it declares Interface ${input.report.targetInterface}.` : 'Found, but it does not declare the target Interface (not a verified failure).',
            next: !input.report ? 'Send an addon report.' : !addon ? 'Install the Forever Atlas addon.' : addon.interfaceMatch === InterfaceMatch.matches ? undefined : 'Update the addon.',
            link: '/settings#addons', linkLabel: 'Open compatibility center' },
        { id: 'import', title: 'First import done', state: real.length > 0 ? 'done' : 'todo',
            why: real.length > 0 ? `${real.length} import(s) recorded.` : input.imports.length > 0 ? 'Only demo data is imported.' : 'Nothing is imported yet.',
            next: real.length > 0 ? undefined : 'Import the addon file, or load the demo to explore.', link: '/settings#import-atlas', linkLabel: 'Open import' },
        { id: 'mapping', title: 'Characters mapped', state: input.characters.length === 0 ? 'na' : unmapped === 0 ? 'done' : 'todo',
            why: input.characters.length === 0 ? 'No characters yet.' : unmapped === 0 ? 'Region, ruleset and faction are known for every character.' : `${unmapped} of ${input.characters.length} character(s) have an unknown region, ruleset or faction.`,
            next: unmapped > 0 ? 'Confirm only what you know; unknown stays unknown.' : undefined, link: unmapped > 0 ? '/settings#sources' : undefined, linkLabel: 'Map characters' },
        ...addonSteps(input),
        { id: 'notifications', title: 'Notifications opt-in', state: input.notifications === 'enabled' ? 'done' : input.notifications === 'unavailable' ? 'na' : 'todo',
            why: input.notifications === 'enabled' ? 'Browser notifications are on for this workspace.' : input.notifications === 'unavailable' ? 'Not available in a demo workspace.' : 'Off by default; optional.',
            next: input.notifications === 'disabled' ? 'Turn them on if you want agenda and market alerts.' : undefined, link: '/settings', linkLabel: 'Open Settings' },
        { id: 'coverage', title: 'Data coverage', state: characters === 0 ? 'na' : total > 0 && fresh === total ? 'done' : 'todo',
            why: characters === 0 ? 'No characters to cover.' : `${fresh} of ${total} bags, bank and currency sections are fresh on ${characters} character(s).`,
            next: characters > 0 && fresh < total ? 'See per-section gaps and what to do in game.' : undefined, link: '/settings/coverage', linkLabel: 'Open data coverage' },
    ];
};
