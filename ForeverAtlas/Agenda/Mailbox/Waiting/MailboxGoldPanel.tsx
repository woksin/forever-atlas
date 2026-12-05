// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Typography } from '@mui/material';
import { formatCopper, formatRelative } from '../../../Design/format';
import { Panel } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { Guid } from '@cratis/fundamentals';
import { GoldForCharacter } from './Waiting';
import { mailboxGoldText } from './mailboxGoldText';

export const useMailboxGoldLabel = () => {
    const text = useTranslation(mailboxGoldText);
    const format = useMessageFormat();
    return (gold: { copper: number; partial: boolean; soonestExpiry?: Date | null }) => {
        const amount = format.fill(gold.partial ? text.partialAmount : text.amount, { amount: formatCopper(gold.copper, format.locale) });
        const expiry = gold.soonestExpiry ? format.fill(text.expiry, { time: format.instant(gold.soonestExpiry) }) : text.unknownExpiry;
        return [amount, gold.copper > 0 ? text.claimable : null, gold.copper > 0 ? expiry : null, text.unverified].filter(Boolean).join(' · ');
    };
};

export const MailboxGoldPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(mailboxGoldText);
    const format = useMessageFormat();
    const label = useMailboxGoldLabel();
    const [result] = GoldForCharacter.use({ workspaceId, characterId });
    const gold = result.data?.[0];
    return (
        <Panel title={text.title}>
            {gold && <Typography variant='body2'>{label(gold)}</Typography>}
            {gold && <Typography variant='caption' color='text.secondary'>
                {format.fill(text.observed, { age: formatRelative(gold.observedAt, undefined, format.locale) })}
            </Typography>}
            {!gold && result.isSuccess && <Typography variant='body2' color='text.secondary'>{text.unknown}</Typography>}
        </Panel>
    );
};
