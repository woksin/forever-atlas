// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { CharacterDirectoryEntry, CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { Workspace } from '../../Workspaces/Workspace/Listing/Listing';
import { SavedView } from './SavedView';
import { savedViewFilters } from './savedViewFilters';
import { SavedViewLink } from './SavedViewLink';
import { SavedViewPath } from './SavedViewPath';
import { savedViewsText } from './savedViewsText';
import { tableViewParam } from './tableForSavedView';

type Directory = ReturnType<typeof CharactersInWorkspace.use>[0];
type Text = ReturnType<typeof savedViewsText.forLocale>;

const directoryIssue = (directory: Directory, text: Text) => {
    if (directory.isPerforming && !directory.hasData) return text.characterLoading;
    if (!directory.isAuthorized || !directory.isSuccess) return text.characterCheckFailed;
    return undefined;
};

const resolveCharacter = (roster: CharacterDirectoryEntry[], character: string, path: SavedViewPath) => {
    const exact = roster.find(entry => entry.id.toString() === character);
    if (exact || path !== SavedViewPath.Today) return exact;
    // Today also accepts old name links, but only an unambiguous match can restore a character.
    const names = roster.filter(entry => entry.name === character);
    return names.length === 1 ? names[0] : undefined;
};

export const useSavedViewLinks = (workspace: Workspace | undefined, views: SavedView[]): SavedViewLink[] => {
    const text = useTranslation(savedViewsText);
    const filtered = views.map(view => ({ view, params: savedViewFilters(view.path, view.query) }));
    const args = workspace && filtered.some(({ params }) => params.has('character')) ? { workspaceId: workspace.id } : undefined;
    const [directory] = CharactersInWorkspace.when(!!args).use(args);
    if (!workspace) return [];

    const workspaceId = workspace.id.toString();
    const roster = directory.data.filter(entry => entry.workspaceId.toString() === workspaceId);
    const issue = directoryIssue(directory, text);
    return filtered.map(({ view, params }) => {
        const character = params.get('character');
        if (character) {
            if (issue) return { ...view, unavailable: issue };
            const match = resolveCharacter(roster, character, view.path);
            if (!match) return { ...view, unavailable: text.characterMissing };
            params.set('character', match.id.toString());
        }
        params.set('workspace', workspaceId);
        if (view.path === SavedViewPath.Market) params.set('tab', 'screener');
        if (view.tablePreferences) params.set(tableViewParam, view.id);
        return { ...view, params: Object.fromEntries(params) };
    });
};
