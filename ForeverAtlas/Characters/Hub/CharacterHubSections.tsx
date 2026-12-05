// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Box } from '@mui/material';
import { useSelectedMarket } from '../../Market/useSelectedMarket';
import { LevelingEtaPanel } from '../../Progression/Leveling/Eta/LevelingEtaPanel';
import { AdviceForWorkspace } from '../../Today/Advice/Current/Current';
import { LoginChecklist } from '../LoginChecklist/LoginChecklist';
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
export const CharacterHubSections = ({ characterId, workspaceId, characterName }: { characterId: string; workspaceId: string; characterName: string }) => {
    const { selected: market } = useSelectedMarket();
    const workspace = Guid.parse(workspaceId);
    const [result] = AdviceForWorkspace.use({ workspaceId: workspace, marketKey: market?.key ?? 'default' });
    const advice = result.hasData ? result.data : undefined;
    const adviceLoading = !result.hasData && result.isPerforming;
    return <>
        <LoginChecklist characterId={characterId} characterName={characterName} workspaceId={workspace} advice={advice}
            adviceLoading={adviceLoading} adviceUnavailable={!result.isAuthorized || (!result.isPerforming && !result.isSuccess)} />
        <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 320px), 1fr))' }}>
            <TodaySection characterId={characterId} data={advice} isLoading={adviceLoading} />
            <HoldingsSection characterId={characterId} workspaceId={workspaceId} />
            <EquipmentAuditSection characterId={characterId} workspaceId={workspaceId} />
            <UpgradesSection characterId={characterId} workspaceId={workspaceId} />
            <ProfessionsSection characterId={characterId} workspaceId={workspaceId} />
            <QuestsSection characterId={characterId} />
            <LevelingEtaPanel key={characterId} workspaceId={workspace} characterId={Guid.parse(characterId)} />
            <TalentsSection characterId={characterId} workspaceId={workspaceId} />
            <LockoutsSection characterId={characterId} workspaceId={workspaceId} />
            <InstanceEntriesSection characterId={characterId} workspaceId={workspaceId} />
            <MailExpirySection characterId={characterId} workspaceId={workspaceId} />
            <LedgerSection characterId={characterId} workspaceId={workspaceId} />
        </Box>
    </>;
};
