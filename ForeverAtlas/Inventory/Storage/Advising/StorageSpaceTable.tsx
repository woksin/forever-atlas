// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { FoldedSection } from '../../../Design/FoldedSection';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { useTranslation } from '@cratis/arc.react';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { KnowledgeChip, observedLabel } from '../../../Design/Planning';
import { useInventoryLabels } from '../../useInventoryLabels';
import type { StorageCharacter, StorageSpace } from './Advising';
import { storageText } from './storageText';
import '../../inventory.css';

const ObservationCell = ({ snapshot, unknown, locale, source }: {
    snapshot: StorageSpace['age']; unknown: string; locale: string | undefined; source?: string | null;
}) => (
    <td>
        <div className='inventory-row inventory-row--tight'>
            <KnowledgeChip knowledge={snapshot.knowledge} />
            {snapshot.isObserved && <CompletenessChip completeness={snapshot.completeness ?? undefined} />}
        </div>
        <span className='inventory-caption inventory-caption--plain'>
            {snapshot.isObserved && snapshot.observedAt == null ? unknown : observedLabel(snapshot.observedAt ?? undefined, locale)}
        </span>
        {source && <span className='inventory-caption inventory-caption--plain inventory-caption--block'>{source}</span>}
    </td>
);

export const StorageSpaceTable = ({ characters }: { characters: readonly StorageCharacter[] }) => {
    const { space: text, unknown } = useTranslation(storageText);
    const { format, qty, locationLabel } = useInventoryLabels();
    const [choice, setChoice] = useState<boolean>();
    const freeSlots = characters.flatMap(character => [character.bags.freeSlots, character.bank.freeSlots]);
    const total = freeSlots.reduce<number | undefined>((sum, free) => sum == null || free == null ? undefined : sum + free, 0);
    const count = (value: number | undefined | null) => value == null ? unknown : qty(value);
    const sourceLabels = new Map([
        ['forever-atlas-addon', text.sourceAddon],
        ['datastore', text.sourceDataStore],
    ]);
    const families: Record<number, string> = {
        0: text.general, 1: text.quiver, 2: text.ammoPouch, 4: text.soul, 8: text.leatherworking,
        16: text.inscription, 32: text.herb, 64: text.enchanting, 128: text.engineering,
        256: text.keyring, 512: text.gem, 1024: text.mining,
    };
    const containerType = (keyring: boolean, family: number | undefined | null) => keyring ? text.keyring :
        family == null ? text.unknownFamily : families[family] ?? format.fill(text.otherFamily, { id: qty(family) });
    return (
        <FoldedSection title={`${text.title} · ${format.fill(text.freeSummary, { free: count(total) })}`}
            level='h2' choice={choice} onChoose={setChoice}>
            <p className='inventory-body inventory-secondary'>{text.note}</p>
            <NativeCardTable layout='brief' observeRows aria-label={text.title}>
                <thead>
                    <tr>
                        <th scope='col'>{text.character}</th>
                        <th scope='col'>{text.location}</th>
                        <th scope='col'>{text.capacity}</th>
                        <th scope='col'>{text.free}</th>
                        <th scope='col'>{text.families}</th>
                        <th scope='col'>{text.capacityObserved}</th>
                        <th scope='col'>{text.observed}</th>
                    </tr>
                </thead>
                <tbody>
                    {characters.flatMap(character => (['bags', 'bank'] as const).map(location => {
                        const { age, capacityAge, capacity, freeSlots, families: bagFamilies, capacitySource, mainBankFreeSlots } = character[location];
                        return (
                            <tr key={`${character.characterId}:${location}`}>
                                <th scope='row'>{character.name}</th>
                                <td>{locationLabel(location)}</td>
                                <td>{count(capacity)}</td>
                                <td>
                                    {count(freeSlots)}
                                    {mainBankFreeSlots != null && <p className='inventory-body'>{format.fill(text.mainBankFree, { free: qty(mainBankFreeSlots) })}</p>}
                                </td>
                                <td>
                                    {!bagFamilies?.length ? unknown : bagFamilies.map(bag => (
                                        <p key={bag.keyring ? 'keyring' : bag.family ?? 'unknown'} className='inventory-body'>
                                            {format.fill(text.specialSlots, {
                                                type: containerType(bag.keyring, bag.family),
                                                free: count(bag.freeSlots), total: count(bag.capacity),
                                            })}
                                        </p>
                                    ))}
                                </td>
                                <ObservationCell snapshot={capacityAge} unknown={unknown} locale={format.locale}
                                    source={sourceLabels.get(capacitySource ?? '') ?? capacitySource} />
                                <ObservationCell snapshot={age} unknown={unknown} locale={format.locale} />
                            </tr>
                        );
                    }))}
                </tbody>
            </NativeCardTable>
        </FoldedSection>
    );
};
