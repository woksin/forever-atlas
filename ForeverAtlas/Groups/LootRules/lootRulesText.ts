import { defineTranslations } from '@cratis/arc/localization';

export const lootRulesText = defineTranslations('en', {
    title: 'Loot rules', workspace: 'Choose a real workspace to agree rules and record awards.',
    card: 'Rules card', inactive: 'No rules are in force.', versions: 'Agreed versions',
    agreed: 'Agreed on', by: 'by', retired: 'Retired', forget: 'Forgotten member',
    edit: 'Agree a new version', agree: 'Agree rules', retire: 'Retire version', cancel: 'Cancel',
    template: 'Template', council: 'Loot council', plusOne: 'MS+1', softReserve: 'Soft reserve', priorityList: 'Priority list',
    criteria: 'Criteria order', addCriterion: 'Add criterion', moveUp: 'Move up', remove: 'Remove', reset: 'Reset',
    weekly: 'Weekly (Monday 00:00 UTC)', perRaid: 'Each raid', reserves: 'Reserves per person', ties: 'Ties are decided by roll.',
    unreserved: 'Unreserved drops', msBeforeOs: 'Main-spec before off-spec', openRoll: 'Open roll',
    priorities: 'Item priorities', prioritiesHelp: 'One item per line: item ID, colon, then seats or roles in order. Example: 19019: tank, 2, damage',
    agreement: 'Members who agreed', copy: 'Copy rules', copied: 'Rules copied.', copyFailed: 'Could not copy. Select the text in the preview to copy it.',
    decisions: 'Decision log', empty: 'No awards recorded for this view.', newAward: 'Record award', revise: 'Revise award', void: 'Void award',
    itemId: 'Item ID', raid: 'Raid', raidLabel: 'Raid label', raidHelp: 'Use the same raid for awards that share an MS+1 counter.',
    newRaid: 'New raid', privateLabel: 'Private label not available',
    date: 'Award date and time', candidates: 'Candidates', winner: 'Winner', choose: 'Choose…', clause: 'Clause applied',
    reason: 'Private reason (optional)', reasonHelp: 'Do not write names. The reason and raid label stay on this device; neither is in backups or exports.',
    traded: 'Traded after award', rulesVersion: 'Rules version agreed on', wins: 'Wins in the last 4 weeks', counter: 'MS+1 counter',
    itemFilter: 'Filter history by item ID', failed: 'Loot rules could not be updated. Try again.',
    awardImport: 'Import award history', awardAddon: 'Loot addon', awardFile: 'Choose a SavedVariables file',
    awardImportHelp: 'Choose a file from your own addon install. Only awards that match your private group members by Name-Realm are added.',
    awardFileTooLarge: 'Choose a SavedVariables file up to 12 MiB.', awardFileUnreadable: 'The file could not be read as UTF-8.',
    awardImportFailed: 'Award history could not be imported.', awardImportConfirm: 'Confirm import', importedFrom: 'Imported from {addon}',
    noAgreedRules: 'No agreed rules', unknownInstance: 'Unknown instance',
    raidImpact: 'Raid impact', bis: 'BiS rank / horizon', upgrade: 'Upgrade size', attendance: 'Attendance', recentWins: 'Recent wins',
    ms: 'Main-spec', os: 'Off-spec', reserve: 'Reserve', tieRoll: 'Tie roll', priority: 'Priority',
}, {});

export const awardImportSummaryText = defineTranslations('en', {
    preview: '{awards} new awards · {duplicates} already imported · {unmatched} awards with unmatched winners · {future} future-dated awards skipped',
    done: '{awards} awards added · {duplicates} already imported · {unmatched} awards with unmatched winners · {future} future-dated awards skipped',
}, {
    nb: {
        preview: '{awards} nye tildelinger · {duplicates} allerede importert · {unmatched} tildelinger uten matchende vinner · {future} fremtidige tildelinger hoppet over',
        done: '{awards} tildelinger lagt til · {duplicates} allerede importert · {unmatched} tildelinger uten matchende vinner · {future} fremtidige tildelinger hoppet over',
    },
});
