import { useTranslation } from '@cratis/arc.react';
import { Column, DataTableCore, DataTableStatus } from '@cratis/components/DataTables';
import type { Guid } from '@cratis/fundamentals';
import { LevelingTargetSummary, type TargetClock } from './LevelingTargetSummary';
import { levelingTargetText } from './levelingTargetText';
import { useTargetOutlooks, type LevelingTargetOutlook } from './useTargetOutlooks';
import '../../../Agenda/agenda.css';

export const LevelingTargetsTable = ({ workspaceId, clock }: { workspaceId: Guid; clock: TargetClock }) => {
    const text = useTranslation(levelingTargetText);
    const targets = useTargetOutlooks(workspaceId);
    return <section><h3 className='agenda-heading agenda-heading--sub'>{text.title}</h3><p>{text.capacityNote}</p>
        <DataTableCore data={targets.data} emptyMessage={text.empty} status={targets.isPerforming ? DataTableStatus.Loading :
            !targets.isAuthorized ? DataTableStatus.Unauthorized : !targets.isSuccess ? DataTableStatus.Failed : DataTableStatus.Ready}>
            <Column<LevelingTargetOutlook> header={text.title} body={row => <><strong>{String(row.character.name)}</strong>
                <LevelingTargetSummary target={row} clock={clock} /></>} />
        </DataTableCore>
    </section>;
};
