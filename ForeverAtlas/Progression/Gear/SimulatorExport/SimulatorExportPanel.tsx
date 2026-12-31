import { ExportAudience } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Checkbox } from '@cratis/components/Common';
import { useNow } from '../../../Agenda/useNow';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DemoChip } from '../../progressionShared';
import { FoldedSection } from '../../../Design/FoldedSection';
import { gearTargetText } from '../Targets/gearTargetText';
import { SimulatorEquipmentForCharacter } from './SimulatorExport';
import { simulatorExportText } from './simulatorExportText';
import '../Gear.css';

// WoWSims EquipmentSpec order; cosmetic slots and ammo are not part of that format.
const simulatorSlots = [1, 2, 3, 15, 5, 9, 10, 6, 7, 8, 11, 12, 13, 14, 16, 17, 18];

export const SimulatorExportPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const [result] = SimulatorEquipmentForCharacter.use({ workspaceId, characterId });
    const now = useNow();
    const [withTargets, setWithTargets] = useState(false);
    const [choice, setChoice] = useState<boolean>();
    const text = useTranslation(simulatorExportText);
    const { slots } = useTranslation(gearTargetText);
    const format = useMessageFormat();
    const evidence = result.data[0];
    const loadout = withTargets && evidence?.withTargets ? evidence.withTargets : evidence?.equipped;
    const slotNames = (ids: number[]) => ids.map(id => id === 0 ? text.ammo : slots[id as keyof typeof slots] ?? String(id)).join(', ');
    const bySlot = new Map(loadout?.items.map(row => [row.slot, row]));
    const items = simulatorSlots.flatMap(slot => {
        const row = bySlot.get(slot);
        return row ? [{ id: row.itemId, enchant: row.enchantId ?? undefined }] : [];
    });
    const simText = items.length ? JSON.stringify({ player: { equipment: { items } } }, null, 2) : '';
    const ids = loadout?.items.map(row => row.itemId).join('\n') ?? '';

    const failed = result.isReady && (!result.isSuccess || !result.isAuthorized);
    const needsAttention = failed || !!loadout?.conflictingTargets.length;

    return <FoldedSection title={text.title} level='h2' choice={choice} onChoose={setChoice} sign={needsAttention ? 'problem' : undefined}
        className='progression-panel' summaryClassName='gear-fold__summary' titleClassName='progression-panel__title gear-fold__title' bodyClassName='gear-stack'>
        <QueryState {...result} hasData={result.hasData} isEmpty={!evidence} emptyMessage={text.empty}>
            {evidence && loadout && <div className='gear-stack atlas-no-print'>
                <DemoChip isDemo={evidence.isDemo} />
                <p className='gear-text'>{text.intro}</p>
                <p className='gear-text gear-muted'>{evidence.observedAt
                    ? format.fill(text.observed, { age: formatRelative(evidence.observedAt, now, format.locale) }) : text.unknownAge}</p>
                {evidence.withTargets && <Checkbox label={text.withTargets} checked={withTargets} onChange={setWithTargets} />}
                {withTargets && evidence.withTargets && <p className='gear-text'>{text.targetNote}</p>}
                {loadout.missingSlots.length > 0 && <p className='gear-text'>{format.fill(text.missing, { slots: slotNames(loadout.missingSlots) })}</p>}
                {loadout.conflictingTargets.length > 0 && <p className='gear-text'>{format.fill(text.conflicts, { slots: slotNames(loadout.conflictingTargets) })}</p>}
                <p className='gear-text gear-muted'>{text.details}</p>
                {!ids && <p role='status' className='gear-text'>{text.noItems}</p>}
                <div className='gear-row gear-row--wide gear-row--split'>
                    <div role='group' aria-label={text.wowsims} className='gear-stack'><h3 className='gear-heading'>{text.wowsims}</h3><PrintActions audience={ExportAudience.Shareable} key={simText} text={simText} print={false} /></div>
                    <div role='group' aria-label={text.ids} className='gear-stack'><h3 className='gear-heading'>{text.ids}</h3><PrintActions audience={ExportAudience.Shareable} key={ids} text={ids} print={false} /></div>
                </div>
            </div>}
        </QueryState>
    </FoldedSection>;
};
