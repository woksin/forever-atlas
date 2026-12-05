// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box } from '@mui/material';
import { EquipmentAuditSection } from './EquipmentAuditSection';
import { HoldingsSection } from './HoldingsSection';
import { InstanceEntriesSection } from './InstanceEntriesSection';
import { LedgerSection } from './LedgerSection';
import { LockoutsSection } from './LockoutsSection';
import { MailExpirySection } from './MailExpirySection';
import { ProfessionsSection } from './ProfessionsSection';
import { QuestsSection } from './QuestsSection';
import { TalentsSection } from './TalentsSection';
import { TodaySection } from './TodaySection';
import { UpgradesSection } from './UpgradesSection';

/** The per-character hub: compact sections, each linking to the page that owns its data. */
export const CharacterHubSections = ({ characterId, workspaceId, characterName }: { characterId: string; workspaceId: string; characterName: string }) => (
    <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 320px), 1fr))' }}>
        <TodaySection characterId={characterId} workspaceId={workspaceId} characterName={characterName} />
        <HoldingsSection characterId={characterId} workspaceId={workspaceId} />
        <EquipmentAuditSection characterId={characterId} workspaceId={workspaceId} />
        <UpgradesSection characterId={characterId} workspaceId={workspaceId} />
        <ProfessionsSection characterId={characterId} workspaceId={workspaceId} />
        <QuestsSection characterId={characterId} />
        <TalentsSection characterId={characterId} />
        <LockoutsSection characterId={characterId} workspaceId={workspaceId} />
        <InstanceEntriesSection characterId={characterId} workspaceId={workspaceId} />
        <MailExpirySection characterId={characterId} workspaceId={workspaceId} />
        <LedgerSection characterId={characterId} workspaceId={workspaceId} />
    </Box>
);
