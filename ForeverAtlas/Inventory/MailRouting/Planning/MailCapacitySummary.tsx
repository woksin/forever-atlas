// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { inventoryText } from '../../inventoryText';
import { MailCapacityStatus } from './MailCapacityStatus';
import type { MailPlan } from './Planning';
import '../../inventory.css';

type DestinationCapacity = MailPlan['destinationCapacity'][number];

/** Shows the shared recipient estimate and the independent observations behind it. */
export const MailCapacitySummary = ({ destinations }: { destinations: DestinationCapacity[] }) => {
    const { mail: { plan: { capacity: text, ageObserved, ageNoDate, ageStale } } } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const slotsLabel = (space: DestinationCapacity['bags']) => {
        if (space.freeSlots != null) return format.fill(text.free, { slots: space.freeSlots });
        if (space.mainBankFreeSlots != null) return format.fill(text.mainBankOnly, { slots: space.mainBankFreeSlots });
        return undefined;
    };
    const spaceLabel = (space: DestinationCapacity['bags']) => {
        const slots = slotsLabel(space);
        if (!space.observedAt) return slots ? `${slots} (${ageNoDate})` : text.unknown;
        const age = format.fill(ageObserved, { when: formatRelative(space.observedAt, undefined, format.locale) });
        return `${slots ?? text.unknown} (${age}${space.knowledge === 'stale' ? ageStale : ''})`;
    };

    return (
        <section className='inventory-grid'>
            <h3 className='inventory-subtitle'>{text.title}</h3>
            <p className='inventory-body inventory-secondary'>{text.note}</p>
            {destinations.map(destination => {
                const status = Number(destination.status);
                const state = text.states[status] ?? text.states[MailCapacityStatus.unknown];
                const demand = destination.estimatedSlots != null
                    ? format.fill(text.demand, { slots: destination.estimatedSlots }) : text.demandUnknown;
                const storage = format.fill(text.storage, { bags: spaceLabel(destination.bags), bank: spaceLabel(destination.bank) });
                return <div key={destination.destinationId.toString()} role='alert'>
                    <Message severity={status === MailCapacityStatus.fitsBags ? 'info' : 'warn'} live={false} text={<>
                        <p className='inventory-body inventory-strong'>
                            {format.fill(text.recipientState, { name: destination.destinationName, state })}
                        </p>
                        <p className='inventory-body'>{demand} {storage}</p>
                    </>} />
                </div>;
            })}
        </section>
    );
};
