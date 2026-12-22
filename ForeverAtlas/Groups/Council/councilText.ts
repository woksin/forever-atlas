import { defineTranslations } from '@cratis/arc/localization';

export const councilText = defineTranslations('en', {
    title: 'Loot council', workspace: 'Choose a real workspace to open the council board.',
    local: 'Import only files the members chose to share. Profiles stay on this device. Council inputs are not saved.',
    member: 'Group member', choose: 'Choose…', file: 'Shared loot profile file (JSON, up to 256 KiB)', import: 'Import profile',
    profiles: 'Imported profiles', forget: 'Forget profile', forgetAll: 'Forget all profiles', confirmForget: 'Remove the selected profile data from this device?',
    cancel: 'Cancel', failed: 'The profile change could not be completed.', invalidFile: 'Choose a valid UTF-8 loot profile file of at most 256 KiB.',
    pickItem: 'Item ID or Wowhead link', show: 'Show candidates', invalidItem: 'Enter an item ID or paste a Wowhead item link.',
    empty: 'No candidates listed the item or reported equipment for its slot.', expired: 'Expired — not ranked',
    reported: 'Self-reported', age: '{days} d since import', evidenceAge: '{days} d since capture', until: 'Valid until', assumed: 'assumed, not stated',
    label: 'Candidate', bis: 'BiS rank', upgrade: 'Upgrade size', equipped: 'Equipped', wins: 'Recent wins (4 weeks)', attendance: 'Attendance weeks', attendanceSummary: 'Raid observed in {observed} of {total} weeks',
    longevity: 'Longevity', replaced: 'Replaced soon by', notListed: 'Not on list', unknown: 'Unknown', none: 'None reported',
    final: 'Final', next: 'Until next tier', stopgap: 'Stopgap', observed: 'Raid observed', capture: 'Capture only', ago: '{days} d ago',
    written: 'Decision log', templates: ['No agreed rules', 'Loot council', 'MS+1', 'Soft reserve', 'Priority list'],
    input: 'Council inputs', tied: 'Tied', missing: 'Tied: missing {criterion} input.', sort: 'Sort order:',
    replacementsHint: '“Replaced soon by” shows higher-ranked items for the slot, not predicted drops.',
    mainSpec: 'Main/off-spec', ms: 'Main-spec', os: 'Off-spec', reserved: 'Reserve status', yes: 'Reserved', no: 'Not reserved',
    priority: 'Priority seat/role', seat: 'Seat (0 if none)', role: 'Role', tank: 'Tank', healer: 'Healer', damage: 'Damage', noRole: 'No role',
    impact: 'Raid impact (higher first)', plusOne: 'MS+1 counter', raid: 'Raid for MS+1', latest: 'Latest raid',
    record: 'Record decision', tooMany: 'The decision editor accepts up to 40 candidates. Uncheck candidates to narrow the decision.', include: 'Include in decision',
}, {});
