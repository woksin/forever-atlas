// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Chip, Stack, Typography } from '@mui/material';
import { charactersText } from '../../../Characters/charactersText';
import { QueryState } from '../../../Design/QueryState';
import { CharacterNames, useCharacterNames } from '../../../Farming/useCharacterNames';
import { ItemNames, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { changesText } from '../changesText';
import { RecentChangeKind } from '../RecentChangeKind';
import { UndoAvailability } from '../UndoAvailability';
import { useUndoChange } from '../useUndoChange';
import { RecentChangeRow, RecentChangesInWorkspace } from './Listing';

// Mirror RecentChangeRow.MaximumRows and RecentChanges.UndoWindow on the server.
const listLength = 100;
const windowDays = 7;
const sourceSectionKeys = ['gold', 'professions', 'bags', 'bank'] as const;

type Text = ReturnType<typeof changesText.forLocale>;

const templateOf = (kind: RecentChangeKind, kinds: Text['kinds']): string => {
    switch (kind) {
    case RecentChangeKind.goalDefined: return kinds.goalDefined;
    case RecentChangeKind.goalRenamed: return kinds.goalRenamed;
    case RecentChangeKind.goalEdited: return kinds.goalEdited;
    case RecentChangeKind.goalDeadlineChanged: return kinds.goalDeadlineChanged;
    case RecentChangeKind.goalLinked: return kinds.goalLinked;
    case RecentChangeKind.goalMarkedDone: return kinds.goalMarkedDone;
    case RecentChangeKind.goalMarkCleared: return kinds.goalMarkCleared;
    case RecentChangeKind.goalArchived: return kinds.goalArchived;
    case RecentChangeKind.goalRestored: return kinds.goalRestored;
    case RecentChangeKind.wantedItemAdded: return kinds.wantedItemAdded;
    case RecentChangeKind.wantedItemChanged: return kinds.wantedItemChanged;
    case RecentChangeKind.reminderCreated: return kinds.reminderCreated;
    case RecentChangeKind.reminderSnoozed: return kinds.reminderSnoozed;
    case RecentChangeKind.reminderCompleted: return kinds.reminderCompleted;
    case RecentChangeKind.timerRedated: return kinds.timerRedated;
    case RecentChangeKind.timerDismissed: return kinds.timerDismissed;
    case RecentChangeKind.reminderAdvanced: return kinds.reminderAdvanced;
    case RecentChangeKind.reminderPutBack: return kinds.reminderPutBack;
    case RecentChangeKind.reminderRemoved: return kinds.reminderRemoved;
    case RecentChangeKind.weekBlockPlaced: return kinds.weekBlockPlaced;
    case RecentChangeKind.weekBlockMoved: return kinds.weekBlockMoved;
    case RecentChangeKind.weekBlockRemoved: return kinds.weekBlockRemoved;
    case RecentChangeKind.weekBlockRestored: return kinds.weekBlockRestored;
    case RecentChangeKind.mailRuleDefined: return kinds.mailRuleDefined;
    case RecentChangeKind.mailRuleUpdated: return kinds.mailRuleUpdated;
    case RecentChangeKind.mailRuleRemoved: return kinds.mailRuleRemoved;
    case RecentChangeKind.mailRuleRestored: return kinds.mailRuleRestored;
    case RecentChangeKind.itemReserveSet: return kinds.itemReserveSet;
    case RecentChangeKind.restockProfileSaved: return kinds.restockProfileSaved;
    case RecentChangeKind.restockProfilePutBack: return kinds.restockProfilePutBack;
    case RecentChangeKind.characterRolesSet: return kinds.characterRolesSet;
    case RecentChangeKind.trackedWeaponTypeChanged: return kinds.trackedWeaponTypeChanged;
    case RecentChangeKind.professionSpecializationRecorded: return kinds.professionSpecializationRecorded;
    case RecentChangeKind.professionSpecializationCleared: return kinds.professionSpecializationCleared;
    case RecentChangeKind.sectionSourcePinned: return kinds.sectionSourcePinned;
    case RecentChangeKind.sectionSourcePinCleared: return kinds.sectionSourcePinCleared;
    case RecentChangeKind.characterArchived: return kinds.characterArchived;
    case RecentChangeKind.characterRestored: return kinds.characterRestored;
    case RecentChangeKind.characterLinked: return kinds.characterLinked;
    case RecentChangeKind.characterUnlinked: return kinds.characterUnlinked;
    case RecentChangeKind.sellKeepAdded: return kinds.sellKeepAdded;
    case RecentChangeKind.sellKeepRemoved: return kinds.sellKeepRemoved;
    case RecentChangeKind.auctionBuyRuleChanged: return kinds.auctionBuyRuleChanged;
    case RecentChangeKind.auctionPostingRuleChanged: return kinds.auctionPostingRuleChanged;
    case RecentChangeKind.auctionFeeAssumptionsChanged: return kinds.auctionFeeAssumptionsChanged;
    case RecentChangeKind.gdkpCashRecorded: return kinds.gdkpCashRecorded;
    case RecentChangeKind.gdkpCashRevised: return kinds.gdkpCashRevised;
    case RecentChangeKind.gdkpCashVoided: return kinds.gdkpCashVoided;
    case RecentChangeKind.gdkpCashUnvoided: return kinds.gdkpCashUnvoided;
    case RecentChangeKind.placeNoteAdded: return kinds.placeNoteAdded;
    case RecentChangeKind.placeNoteEdited: return kinds.placeNoteEdited;
    case RecentChangeKind.placeNoteRemoved: return kinds.placeNoteRemoved;
    case RecentChangeKind.placeNoteRestored: return kinds.placeNoteRestored;
    case RecentChangeKind.journalNoteAdded: return kinds.journalNoteAdded;
    case RecentChangeKind.journalNoteEdited: return kinds.journalNoteEdited;
    case RecentChangeKind.journalNoteDeleted: return kinds.journalNoteDeleted;
    case RecentChangeKind.journalNotePinChanged: return kinds.journalNotePinChanged;
    case RecentChangeKind.journalNoteRestored: return kinds.journalNoteRestored;
    case RecentChangeKind.pvpBonusWeekNoteSet: return kinds.pvpBonusWeekNoteSet;
    case RecentChangeKind.pvpBonusWeekNoteCleared: return kinds.pvpBonusWeekNoteCleared;
    case RecentChangeKind.goldGoalChanged: return kinds.goldGoalChanged;
    case RecentChangeKind.collectionGoalChanged: return kinds.collectionGoalChanged;
    case RecentChangeKind.reputationGoalChanged: return kinds.reputationGoalChanged;
    case RecentChangeKind.gearGoalChanged: return kinds.gearGoalChanged;
    case RecentChangeKind.talentPlanChanged: return kinds.talentPlanChanged;
    case RecentChangeKind.consumableGroupSaved: return kinds.consumableGroupSaved;
    case RecentChangeKind.consumableGroupRemoved: return kinds.consumableGroupRemoved;
    case RecentChangeKind.rosterPlanSet: return kinds.rosterPlanSet;
    case RecentChangeKind.rosterPlanCleared: return kinds.rosterPlanCleared;
    case RecentChangeKind.farmRouteVersionChanged: return kinds.farmRouteVersionChanged;
    case RecentChangeKind.levelingTargetSet: return kinds.levelingTargetSet;
    case RecentChangeKind.levelingTargetCleared: return kinds.levelingTargetCleared;
    case RecentChangeKind.encounterPrepNoteSaved: return kinds.encounterPrepNoteSaved;
    case RecentChangeKind.encounterPrepNoteRemoved: return kinds.encounterPrepNoteRemoved;
    case RecentChangeKind.reputationTurnInSaved: return kinds.reputationTurnInSaved;
    case RecentChangeKind.reputationTurnInRemoved: return kinds.reputationTurnInRemoved;
    case RecentChangeKind.farmSessionRouteChanged: return kinds.farmSessionRouteChanged;
    case RecentChangeKind.reminderCharacterChanged: return kinds.reminderCharacterChanged;
    case RecentChangeKind.bulkEdit: return kinds.bulkEdit;
    case RecentChangeKind.farmSessionNoteAdded: return kinds.farmSessionNoteAdded;
    case RecentChangeKind.weeklyReflectionChanged: return kinds.weeklyReflectionChanged;
    case RecentChangeKind.farmSessionNoteRemoved: return kinds.farmSessionNoteRemoved;
    case RecentChangeKind.watchlistGroupChanged: return kinds.watchlistGroupChanged;
    case RecentChangeKind.watchlistItemOrganized: return kinds.watchlistItemOrganized;
    default: return kinds.wantedItemRemoved;
    }
};

const stateOf = (undo: UndoAvailability, states: Text['states']): string | undefined => {
    switch (undo) {
    case UndoAvailability.available: return undefined;
    case UndoAvailability.undone: return states.undone;
    case UndoAvailability.superseded: return states.superseded;
    case UndoAvailability.notSupported: return states.notSupported;
    case UndoAvailability.expired: return states.expired;
    default: return states.targetGone;
    }
};

const Changes = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(changesText);
    const { sources } = useTranslation(charactersText);
    const format = useMessageFormat();
    const characters: CharacterNames = useCharacterNames(workspaceId.toString());
    const items: ItemNames = useItemNames(workspaceId);
    const [result] = RecentChangesInWorkspace.use({ workspaceId });
    const undoing = useUndoChange(workspaceId);
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId.toString());

    const describe = (row: RecentChangeRow) => format.fill(templateOf(row.kind, text.kinds), {
        name: row.goalName ?? '',
        prior: row.priorGoalName ?? '',
        count: row.goalCount,
        owner: characters.nameOf(row.ownerId),
        other: characters.nameOf(row.otherCharacterId),
        label: row.label ?? '',
        section: row.pinnedSection == null ? '' : sources.sections[sourceSectionKeys[row.pinnedSection]],
        item: row.itemId === undefined || row.itemId === null
            ? ''
            : items.get(row.itemId)?.name ?? format.fill(text.item, { id: String(row.itemId) }),
    });

    return <>
        {undoing.error && <Alert severity='error' onClose={undoing.clear}>{undoing.error}</Alert>}
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={!rows.length} emptyMessage={format.fill(text.empty, { days: windowDays })}>
            <Box component='ul' aria-label={text.title} sx={{ m: 0, p: 0, listStyle: 'none', display: 'flex', flexDirection: 'column', gap: 1 }}>
                {rows.map(row => {
                    const change = describe(row);
                    const state = stateOf(row.undo, text.states);
                    return (
                        <Stack key={row.id} component='li' direction='row' spacing={1.5} sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
                            <Box sx={{ flex: '1 1 260px', minWidth: 0 }}>
                                <Typography>{change}</Typography>
                                <Typography variant='body2' color='text.secondary'>
                                    {format.instant(row.at)}{state ? ` · ${state}` : ''}
                                </Typography>
                            </Box>
                            {row.undoOf !== undefined && row.undoOf !== null && <Chip size='small' label={text.undoOf} />}
                            {row.undo === UndoAvailability.available && (
                                <Button variant='outlined' size='small' disabled={undoing.busy}
                                    aria-label={format.fill(text.undoLabel, { change })}
                                    onClick={() => { void undoing.undo(row.id, row.streamId); }}>{text.undo}</Button>
                            )}
                        </Stack>
                    );
                })}
            </Box>
        </QueryState>
    </>;
};

/** The workspace's recent player-entered changes, each with an Undo where the change can still be reversed. */
export const RecentChangesPanel = ({ workspaceId }: { workspaceId?: Guid }) => {
    const text = useTranslation(changesText);
    const format = useMessageFormat();
    return (
        <Stack spacing={1.5}>
            <Typography color='text.secondary'>{format.fill(text.intro, { count: listLength, days: windowDays })}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.notCovered}</Typography>
            {workspaceId
                ? <Changes key={workspaceId.toString()} workspaceId={workspaceId} />
                : <Typography color='text.secondary'>{text.selectWorkspace}</Typography>}
        </Stack>
    );
};
