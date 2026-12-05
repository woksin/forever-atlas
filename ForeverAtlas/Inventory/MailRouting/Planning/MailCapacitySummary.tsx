// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { inventoryText } from '../../inventoryText';
import { MailCapacityStatus } from './MailCapacityStatus';
import type { MailPlan } from './Planning';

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
        <Box component='section' sx={{ display: 'grid', gap: 1 }}>
            <Typography variant='subtitle1' component='h3'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            {destinations.map(destination => {
                const status = Number(destination.status);
                const state = text.states[status] ?? text.states[MailCapacityStatus.unknown];
                const demand = destination.estimatedSlots != null
                    ? format.fill(text.demand, { slots: destination.estimatedSlots }) : text.demandUnknown;
                const storage = format.fill(text.storage, { bags: spaceLabel(destination.bags), bank: spaceLabel(destination.bank) });
                return <Alert key={destination.destinationId.toString()} variant='outlined'
                    severity={status === MailCapacityStatus.fitsBags ? 'info' : 'warning'}>
                    <Typography variant='body2' sx={{ fontWeight: 600 }}>
                        {format.fill(text.recipientState, { name: destination.destinationName, state })}
                    </Typography>
                    <Typography variant='body2'>{demand} {storage}</Typography>
                </Alert>;
            })}
        </Box>
    );
};
