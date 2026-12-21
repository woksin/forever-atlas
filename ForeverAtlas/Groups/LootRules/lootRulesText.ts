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
    raidImpact: 'Raid impact', bis: 'BiS rank / horizon', upgrade: 'Upgrade size', attendance: 'Attendance', recentWins: 'Recent wins',
    ms: 'Main-spec', os: 'Off-spec', reserve: 'Reserve', tieRoll: 'Tie roll', priority: 'Priority',
}, {});
