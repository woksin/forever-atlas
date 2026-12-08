// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { AtlasLink } from '../../../Design/AtlasLink';
import { DemoChip } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { storageText } from '../Advising/storageText';
import { StorageSignalForWorkspace } from './TodaySignal';
import '../../inventory.css';

export const StorageTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const { today: text } = useTranslation(storageText);
    const format = useMessageFormat();
    const [result] = StorageSignalForWorkspace.use({ workspaceId });
    const data = result.data[0];
    if (!data) return null;
    const { vendorCandidates, partialStackItems, surplusItems } = data.counts;
    const nearFull = data.nearFullBags.length > 0;
    const hasAdvice = vendorCandidates + partialStackItems > 0;
    if (!nearFull && !hasAdvice) return null;

    return (
        <div role='alert'>
            <Message severity={nearFull ? 'warn' : 'info'} live={false} text={<>
                <div className='inventory-row'>
                    <span className='inventory-strong'>{text.title}</span>
                    {data.isDemo && <DemoChip />}
                </div>
                {nearFull && <>
                    <p className='inventory-body'>{text.nearFull}</p>
                    <ul className='inventory-evidence inventory-body'>
                        {data.nearFullBags.map(bag => (
                            <li key={bag.characterId.toString()}>{format.fill(text.slots, { name: bag.name, free: bag.freeSlots, total: bag.totalSlots })}</li>
                        ))}
                    </ul>
                </>}
                <p className='inventory-body'>
                    {format.fill(text.counts, { vendor: vendorCandidates, stacks: partialStackItems, surplus: surplusItems })}{' '}
                    <AtlasLink to={`/inventory/storage?workspace=${workspaceId}`}>{text.open}</AtlasLink>
                </p>
            </>} />
        </div>
    );
};
