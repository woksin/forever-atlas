// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Money, observedLabel, Panel } from '../../../Design/Planning';
import { useInventoryLabels } from '../../useInventoryLabels';
import type { StorageCharacter, StorageVendorItem } from './Advising';
import { storageText } from './storageText';
import '../../inventory.css';

const CharacterVendorItems = ({ character }: { character: StorageCharacter }) => {
    const { vendor: text, item: itemLabel, unknown } = useTranslation(storageText);
    const { format, qty } = useInventoryLabels();
    const evidence = (item: StorageVendorItem) => item.isCandidate ? text.poor
        : item.quality == null && item.unitCopper == null ? text.bothUnknown
            : item.quality == null ? text.qualityUnknown : text.priceUnknown;

    return (
        <section className='inventory-section'>
            <h3 className='inventory-heading'>{character.name}</h3>
            <div className='inventory-body inventory-vendor-total'>
                {format.parts(text.total, { value: <Money copper={character.vendorTotalCopper} /> })}
            </div>
            {character.vendorItems.length === 0 ? <p className='inventory-body inventory-secondary'>{text.empty}</p> : (
                <div className='inventory-scroll' tabIndex={0} role='region' aria-label={character.name}>
                    <table className='inventory-table' aria-label={character.name}>
                        <thead>
                            <tr>
                                {[text.item, text.quantity, text.evidence, text.price, text.value].map(heading => <th key={heading} scope='col'>{heading}</th>)}
                            </tr>
                        </thead>
                        <tbody>
                            {character.vendorItems.map(item => (
                                <tr key={item.itemId}>
                                    <th scope='row'>{item.itemName ?? format.fill(itemLabel, { id: item.itemId })}</th>
                                    <td>{qty(item.quantity)}</td>
                                    <td>
                                        <p className='inventory-body'>{evidence(item)}</p>
                                        {item.catalogObservedAt && <span className='inventory-caption'>{observedLabel(item.catalogObservedAt, format.locale)}</span>}
                                    </td>
                                    <td><Money copper={item.unitCopper} /></td>
                                    <td>{item.isCandidate ? <Money copper={item.valueCopper} /> : unknown}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
};

export const StorageVendorPanel = ({ characters }: { characters: readonly StorageCharacter[] }) => {
    const { vendor: text } = useTranslation(storageText);
    return (
        <Panel title={text.title}>
            <p className='inventory-body inventory-secondary'>{text.note}</p>
            <p className='inventory-body inventory-secondary'>{text.caveat}</p>
            {characters.map(character => <CharacterVendorItems key={character.characterId.toString()} character={character} />)}
        </Panel>
    );
};
