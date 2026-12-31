// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../../Design/QueryState';
import { formatRelative } from '../../../../Design/format';
import { DemoChip } from '../../../progressionShared';
import { FoldedSection } from '../../../../Design/FoldedSection';
import { fillTemplate } from '../../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { gearText, GearText } from '../../gearText';
import { gearTargetText } from '../../Targets/gearTargetText';
import { GearSetsForCharacter } from './Listing';
import { GearSetsImport } from './GearSetsImport';
import { gearSetAddons, notFoundPlace, placeLabel } from './gearSetLabels';
import '../../Gear.css';

type Overview = ReturnType<typeof GearSetsForCharacter.use>[0]['data'][number];
type SetView = Overview['sets'][number];
type SlotView = SetView['slots'][number];

const itemText = (slot: SlotView, text: GearText['sets']): string => slot.itemId == null ? '—' : slot.itemName ?? fillTemplate(text.itemFallback, { id: slot.itemId });

const GearSetCard = ({ set }: { set: SetView }) => {
    const { locale } = useMessageFormat();
    const { common, sets: text } = useTranslation(gearText);
    const { slots } = useTranslation(gearTargetText);
    return (
    <section aria-label={fillTemplate(text.gearSet, { name: set.name })} className='gear-stack gear-stack--tight'>
        <div className='gear-row'>
            <h3 className='gear-heading'>{set.name}</h3>
            <Tag value={gearSetAddons[Number(set.source)] ?? text.unknownAddon} severity='secondary' />
            {set.notFound > 0 && <Tag value={fillTemplate(text.notFound, { count: set.notFound })} severity='warn' />}
        </div>
        <span className='gear-muted gear-caption'>
            {fillTemplate(text.saved, { when: set.observedAt ? formatRelative(set.observedAt, undefined, locale) : text.timeUnknown, imported: formatRelative(set.importedAt, undefined, locale) })}
        </span>
        <div className='gear-scroll'>
            <table className='gear-table' aria-label={fillTemplate(text.slotsOf, { name: set.name })}>
                <thead>
                    <tr>
                        <th scope='col'>{text.slot}</th>
                        <th scope='col'>{text.item}</th>
                        <th scope='col'>{text.lastObserved}</th>
                    </tr>
                </thead>
                <tbody>
                    {set.slots.map(slot => (
                        <tr key={slot.slot}>
                            <th scope='row'>{slots[slot.slot as keyof typeof slots] ?? slot.slotName}</th>
                            <td>{itemText(slot, text)}</td>
                            <td>
                                {Number(slot.place) === notFoundPlace
                                    ? <span className='gear-warning'>{placeLabel(text.places, slot.place, common.unknown)}</span>
                                    : placeLabel(text.places, slot.place, common.unknown)}
                            </td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </div>
    </section>
    );
};

/** Read-only list of a character's imported ItemRack and Outfitter gear sets, with the import below it. */
export const GearSetsPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const { sets: text } = useTranslation(gearText);
    const [query] = GearSetsForCharacter.use({ workspaceId, characterId });
    const [choice, setChoice] = useState<boolean>();
    const overview = query.data[0];
    const unobserved = overview
        ? [!overview.equipmentObserved && text.equipment, !overview.bagsObserved && text.bags, !overview.bankObserved && text.bank].filter(Boolean)
        : [];
    return (
        <QueryState {...query} hasData={query.hasData} isEmpty={!overview} emptyMessage={text.empty}>
            {overview && (
                <FoldedSection title={`${text.title} (${overview.sets.length})`} level='h2' choice={choice} onChoose={setChoice}
                    sign={overview.sets.some(set => set.notFound > 0) ? 'problem' : undefined} className='progression-panel'
                    summaryClassName='gear-fold__summary' titleClassName='progression-panel__title gear-fold__title' bodyClassName='gear-stack gear-stack--loose'>
                    <DemoChip isDemo={overview.isDemo} />
                    <p className='gear-text gear-muted'>
                        {text.intro}
                    </p>
                    {overview.sets.length > 0 && unobserved.length > 0 && (
                        <div role='alert'><Message severity='info' text={fillTemplate(text.unobservedNote, { list: unobserved.join(', ') })} live={false} /></div>
                    )}
                    {overview.sets.length === 0
                        ? <p className='gear-text gear-muted'>{text.none}</p>
                        : overview.sets.map((set, index) => <GearSetCard key={`${set.source}-${set.name}-${index}`} set={set} />)}
                    <GearSetsImport workspaceId={workspaceId} characterId={characterId} isDemo={overview.isDemo} />
                </FoldedSection>
            )}
        </QueryState>
    );
};
