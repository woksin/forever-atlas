// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Typography } from '@mui/material';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { formatRange } from '../../../Design/evidence';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { ExportedHearth } from '../../../Accounts/Import/ExportedHearth';
import { HearthForCharacter } from './Hearth';
import { hearthText } from './hearthText';

const cooldownLabel = (reading: ExportedHearth, age: number, text: ReturnType<typeof hearthText.forLocale>, format: ReturnType<typeof useMessageFormat>) => {
    const seconds = reading.remainingSeconds;
    if (seconds == null) return text.unknownCooldown;
    if (age < 60 && seconds === 0) return text.ready;
    if (age < 60 && seconds > age) return format.fill(text.minutes, { minutes: Math.ceil((seconds - age) / 60) });

    // With an older reading allow one minute of display uncertainty, increasing with the reading's age.
    const tolerance = Math.max(60, age / 20);
    const high = Math.ceil((seconds - age + tolerance) / 60);
    if (high <= 0) return text.elapsed;
    const low = Math.max(0, Math.floor((seconds - age - tolerance) / 60));
    return format.fill(text.range, { range: formatRange(format.number(low), format.number(high), format.locale) });
};

export const useHearthLabel = () => {
    const text = useTranslation(hearthText);
    const format = useMessageFormat();
    return (reading: ExportedHearth, now = new Date()) => {
        const age = Math.max(0, (now.getTime() - new Date(reading.observedAt).getTime()) / 1000);
        return [
            reading.bindLocation ? format.fill(text.bind, { location: reading.bindLocation }) : text.unknownBind,
            cooldownLabel(reading, age, text, format),
            format.fill(text.reading, { age: formatRelative(reading.observedAt, now, format.locale) }),
        ].join(' · ');
    };
};

export const HearthPanel = ({ characterId, workspaceId }: { characterId: Guid; workspaceId: Guid }) => {
    const text = useTranslation(hearthText);
    const label = useHearthLabel();
    const [query] = HearthForCharacter.use({ characterId, workspaceId });
    const reading = query.data?.[0]?.reading;
    return (
        <Panel title={text.title}>
            <QueryState isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}
                isEmpty={!reading} emptyMessage={text.noReading}>
                {reading && <Typography variant='body2' sx={{ overflowWrap: 'anywhere' }}>{label(reading)}</Typography>}
            </QueryState>
        </Panel>
    );
};
