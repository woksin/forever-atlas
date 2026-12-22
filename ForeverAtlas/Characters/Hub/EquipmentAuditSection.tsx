// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { QueryState } from '../../Design/QueryState';
import type { EquippedItem as EquippedSlot } from '../../Accounts/Import/AccountExport';
import type { ExportedRepairQuote as RepairQuote } from '../../Accounts/Import/ExportedRepairQuote';
import { EquipmentInWorkspace, type EquipmentSection } from '../Roster/Detail/Detail';
import { formatDurability, lowestDurability, observedDurability } from '../Equipment/Audit/equipmentAudit';
import { useEquipmentWarnings } from '../../Settings/EquipmentWarnings/useEquipmentWarnings';
import { workspaceSettingsText } from '../../Settings/workspaceSettingsText';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText, type CharactersText } from '../charactersText';
import { HubProps, HubRows, HubSection } from './HubSection';
import { freshnessOf } from './freshness';
import { repairQuoteLabel } from '../Equipment/Audit/repairQuote';

type AuditText = CharactersText['hub']['equipment'];
type Format = ReturnType<typeof useMessageFormat>;

const auditSlots = (slots: readonly number[], text: AuditText, format: Format): string =>
    slots.map(slot => format.fill(text.slot, { slot })).join(', ');

const DurabilityAudit = ({ slots, threshold }: { slots: readonly EquippedSlot[]; threshold: number }) => {
    const { hub: { equipment: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const durability = observedDurability(slots);
    const lowest = lowestDurability(durability);
    const below = durability.filter(slot => slot.percent < threshold);
    const belowLabels = below.map(slot => format.fill(text.slotDurability, { slot: slot.slot, percent: formatDurability(slot.percent, format.locale) }));
    return <>
        <p className='hub-section__text'>{format.fill(text.lowestDurability, { value: lowest === undefined ? text.unknown : formatDurability(lowest, format.locale) })}</p>
        <p className='hub-section__text'>{format.fill(text.belowThreshold, { threshold, slots: belowLabels.join(', ') || text.noneObserved })}</p>
    </>;
};

const EnchantAudit = ({ slots, selected }: { slots: readonly EquippedSlot[]; selected: readonly number[] }) => {
    const { hub: { equipment: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    if (selected.length === 0) return <p className='hub-section__text'>{text.noSlotsSelected}</p>;
    const checks = slots.filter(slot => selected.includes(slot.slot));
    const missing = checks.filter(slot => slot.enchantId === 0).map(slot => slot.slot);
    const unknown = checks.filter(slot => slot.enchantId == null).map(slot => slot.slot);
    return <>
        <p className='hub-section__text'>{format.fill(text.missingEnchants, { slots: auditSlots(missing, text, format) || text.noneConfirmed })}</p>
        {unknown.length > 0 && <span className='hub-section__caption'>{format.fill(text.enchantNotObserved, { slots: auditSlots(unknown, text, format) })}</span>}
    </>;
};

const ObservedEquipment = ({ slots }: { slots: readonly EquippedSlot[] }) => {
    const { hub: { equipment: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    return (
        <details>
            <summary className='hub-section__text'>{text.observedSlots}</summary>
            <HubRows label={text.observedSlots}>
                {slots.map(({ slot, itemId, itemLevel, enchantId, durabilityCurrent, durabilityMaximum }) => <li className='hub-rows__item' key={slot}>
                    {format.fill(text.slotLine, { slot, item: itemId })}{itemLevel != null && format.fill(text.itemLevel, { level: itemLevel })}{enchantId != null && enchantId > 0 && format.fill(text.enchantId, { id: enchantId })}
                    {durabilityCurrent != null && durabilityMaximum != null && format.fill(text.durabilityPoints, { current: durabilityCurrent, maximum: durabilityMaximum })}
                </li>)}
            </HubRows>
        </details>
    );
};

const EquipmentAudit = ({ workspaceId, equipment, repairQuote }: { workspaceId: string; equipment?: EquipmentSection; repairQuote?: RepairQuote }) => {
    const { hub: { equipment: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const { equipment: settings } = useTranslation(workspaceSettingsText);
    const { policy: preferences } = useEquipmentWarnings(Guid.parse(workspaceId));
    const slots = equipment?.slots ?? [];
    const empty = equipment?.emptySlots;
    return (
        <HubSection title={text.title} freshness={freshnessOf(equipment?.observedAt, equipment?.completeness)}
            observedAt={equipment?.observedAt} howToImport={text.howToImport}
            footer={<>
                <p className='hub-section__text'>{repairQuoteLabel(repairQuote, new Date(), format.locale)}</p>
                <AtlasLinkButton size='small' to='/settings#group-run-equipment-warnings' variant='ghost' style={{ alignSelf: 'flex-start' }}>{settings.title}</AtlasLinkButton>
            </>}>
            {equipment?.completeness === SectionCompleteness.partial && <span className='hub-section__caption'>{text.partial}</span>}
            <DurabilityAudit slots={slots} threshold={preferences.repairThreshold} />
            <p className='hub-section__text'>{format.fill(text.emptySlots, { slots: empty == null ? text.unknown : auditSlots(empty, text, format) || text.noneObserved })}</p>
            <EnchantAudit slots={slots} selected={preferences.enchantSlots} />
            {slots.length > 0 && <ObservedEquipment slots={slots} />}
        </HubSection>
    );
};

export const EquipmentAuditSection = ({ characterId, workspaceId }: HubProps) => {
    const [result] = EquipmentInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const character = result.data.find(row => row.id.toString() === characterId);
    return <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
        <EquipmentAudit key={workspaceId} workspaceId={workspaceId} equipment={character?.equipment} repairQuote={character?.repairQuote} />
    </QueryState>;
};
