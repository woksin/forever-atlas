// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { JournalNotesInWorkspace } from '../../Characters/Journal/Listing/Listing';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { formatCopper, formatRelative } from '../../Design/format';
import { PlaceNotesInWorkspace, type PlaceNoteRow } from '../../Farming/Places/Listing/Listing';
import { PlaceAttachmentKind } from '../../Farming/Places/PlaceAttachmentKind';
import { GoalMeasure } from '../../Goals/Tree/GoalMeasure';
import { goalTreeText } from '../../Goals/Tree/goalTreeText';
import { GoalStepKind } from '../../Goals/Tree/Overview/GoalStepKind';
import { GoalTreeInWorkspace, type AccountGoalProgress } from '../../Goals/Tree/Overview/Overview';
import { useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { WantedItemsInWorkspace } from '../../Market/Watchlist/ListingWantedItems/ListingWantedItems';
import { EncounterPrepInWorkspace } from '../../Progression/EncounterPrep/Listing/Listing';
import { useProgressionLabels } from '../../Progression/progressionShared';
import type { MarkdownExportEntry } from './MarkdownExportEntry';
import { markdownExportText } from './markdownExportText';

const recordedDate = (value?: Date) => value && Number.isFinite(new Date(value).getTime()) ? new Date(value).toISOString() : undefined;
const stepKeys = {
    [GoalStepKind.shoppingNeed]: 'shoppingNeed',
    [GoalStepKind.mailRoute]: 'mailRoute',
    [GoalStepKind.restockTarget]: 'restockTarget',
    [GoalStepKind.recipe]: 'recipe',
    [GoalStepKind.productionPlan]: 'productionPlan',
    [GoalStepKind.farmRoute]: 'farmRoute',
} as const;

const useGoalEntry = (names: ReadonlyMap<string, string>) => {
    const text = useTranslation(markdownExportText);
    const goalText = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const { standings } = useProgressionLabels();

    const amount = (measure: GoalMeasure, value?: number) => {
        if (value == null) return goalText.node.unknownValue;
        if (measure === GoalMeasure.gold) return formatCopper(value, format.locale);
        if (measure === GoalMeasure.reputation) return standings[value] ?? goalText.node.unknownValue;
        return format.number(value);
    };
    const evidence = (oldestObservedAt?: Date, evaluatedAt?: Date) => {
        const observed = recordedDate(oldestObservedAt);
        const evaluated = recordedDate(evaluatedAt);
        return observed && evaluated ? [format.fill(text.evidence, {
            age: formatRelative(observed, new Date(evaluated), format.locale), observed, evaluated,
        })] : [];
    };
    const progressDetails = ({ target, observed, required, oldestObservedAt, isLowerBound }: AccountGoalProgress, evaluatedAt?: Date) => {
        if (required == null) return [];
        return [
            format.fill(text.progress, { observed: amount(target.measure, observed), required: amount(target.measure, required) }),
            ...(isLowerBound ? [text.lowerBound] : []),
            ...(observed != null ? evidence(oldestObservedAt, evaluatedAt) : []),
        ];
    };
    const characterName = (id?: Guid) => id ? names.get(id.toString()) ?? text.unknownCharacter : '';
    const steps = (entries: AccountGoalProgress['nextSteps']) => entries.flatMap(step => {
        const key = stepKeys[step.kind as keyof typeof stepKeys];
        if (!key) return [];
        return [format.fill(goalText.step[key], {
            name: step.name ?? '',
            from: characterName(step.fromCharacterId),
            character: characterName(step.characterId),
            amount: step.amount ?? '',
        })];
    });

    const links = (goal: AccountGoalProgress, goals: readonly AccountGoalProgress[]) => {
        const parentId = goal.parentId?.toString();
        const parent = goals.find(candidate => candidate.goalId.toString() === parentId);
        const children = goals.filter(candidate => candidate.parentId?.toString() === goal.goalId.toString()).map(child => child.name);
        return [
            ...(parent ? [format.fill(text.parentGoal, { goal: parent.name })] : []),
            ...(children.length ? [format.fill(text.subGoals, { goals: children.join(', ') })] : []),
        ];
    };
    return (goal: AccountGoalProgress, goals: readonly AccountGoalProgress[], evaluatedAt?: Date): MarkdownExportEntry => {
        const id = goal.goalId.toString();
        const deadline = recordedDate(goal.deadline);
        return {
            id: `goal:${id}`,
            group: { id: `goal:${id}`, title: goal.name },
            title: text.goal,
            date: recordedDate(goal.lastEditedAt),
            details: [
                goalText.measure[GoalMeasure[goal.target.measure] as keyof typeof goalText.measure],
                ...links(goal, goals),
                ...(deadline ? [format.fill(goalText.node.deadline, { when: deadline })] : []),
                ...progressDetails(goal, evaluatedAt),
            ],
            steps: steps(goal.nextSteps),
        };
    };
};

const usePlaceEntry = () => {
    const text = useTranslation(markdownExportText);
    const { fill } = useMessageFormat();
    return ({ id, details, savedAt }: PlaceNoteRow, group: MarkdownExportEntry['group']): MarkdownExportEntry => ({
        id: `place:${id.toString()}`,
        group,
        title: fill(text.place, { zone: details.zone }),
        date: recordedDate(savedAt),
        details: [
            ...(details.x != null ? [fill(text.coordinateX, { value: details.x })] : []),
            ...(details.y != null ? [fill(text.coordinateY, { value: details.y })] : []),
        ],
        body: details.note,
    });
};

export const useMarkdownExportEntries = (workspaceId: Guid) => {
    const text = useTranslation(markdownExportText);
    const format = useMessageFormat();
    const [journal] = JournalNotesInWorkspace.use({ workspaceId });
    const [goalTree] = GoalTreeInWorkspace.use({ workspaceId });
    const [places] = PlaceNotesInWorkspace.use({ workspaceId });
    const [encounter] = EncounterPrepInWorkspace.use({ workspaceId });
    const [wanted] = WantedItemsInWorkspace.use({ workspaceId });
    const [roster] = CharactersInWorkspace.use({ workspaceId });
    const itemNames = useItemNames(workspaceId);
    const workspace = workspaceId.toString();
    const names = new Map(roster.data.filter(row => row.workspaceId.toString() === workspace).map(row => [row.id.toString(), row.name]));
    const goalEntry = useGoalEntry(names);
    const placeEntry = usePlaceEntry();
    const results = [journal, goalTree, places, encounter, wanted, roster];
    const failed = results.some(result => result.isReady && (!result.isSuccess || !result.isAuthorized));
    const loading = results.some(result => !result.isReady || result.isPerforming);
    if (failed || loading) return { entries: [], failed, loading };

    const overview = goalTree.data.find(tree => tree.workspaceId.toString() === workspace);
    const goals = overview?.goals ?? [];
    const goalEntries = goals.map(goal => goalEntry(goal, goals, overview?.evaluatedAt));
    const goalGroups = new Map(goalEntries.map(entry => [entry.group.id, entry.group]));
    const workspaceGroup = { id: 'workspace', title: text.workspaceNotes };
    const characterGroup = (id: string, name?: string) => ({ id: `character:${id}`, title: names.get(id) ?? name ?? text.unknownCharacter });
    const entries: MarkdownExportEntry[] = [
        ...goalEntries,
        ...(journal.data.find(book => book.id.toString() === workspace)?.notes ?? []).map(note => ({
            id: `journal:${note.id.toString()}`,
            group: characterGroup(note.characterId.toString()),
            title: text.journalNote,
            // Journal and encounter books are private as a whole; neither has a per-row visibility flag.
            isPrivate: true,
            date: recordedDate(note.editedAt ?? note.createdAt),
            details: note.details.tags.length ? [format.fill(text.tags, { tags: note.details.tags.join(', ') })] : [],
            body: note.details.text,
        })),
        ...(places.data.find(book => book.id.toString() === workspace)?.notes ?? []).map(note => {
            const attachment = note.details.attachment;
            const group = attachment?.kind === PlaceAttachmentKind.goal ? goalGroups.get(`goal:${attachment.key}`) : undefined;
            return placeEntry(note, group ?? workspaceGroup);
        }),
        ...encounter.data.filter(row => row.workspaceId.toString() === workspace).map(({ id, note }) => ({
            id: `encounter:${id}`,
            group: workspaceGroup,
            title: format.fill(text.encounter, { instance: note.key.instance, boss: note.key.boss, build: note.key.build }),
            isPrivate: true,
            body: note.text,
        })),
        ...wanted.data.filter(row => row.workspaceId.toString() === workspace).map(({ id, wanted, ownerName }) => ({
            id: `wanted:${id}`,
            group: characterGroup(wanted.ownerId.toString(), ownerName),
            title: format.fill(text.wanted, { item: itemNames.get(wanted.itemId)?.name ?? `#${wanted.itemId}` }),
            details: wanted.targetCopper == null ? [] : [format.fill(text.priceTarget, { amount: formatCopper(wanted.targetCopper, format.locale) })],
            body: wanted.note,
        })),
    ];
    return { entries, failed, loading };
};
