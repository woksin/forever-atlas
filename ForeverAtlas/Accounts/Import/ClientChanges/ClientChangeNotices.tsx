// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useDataQuality } from '../../../Settings/DataQuality/DataQualityContext';
import type { ClientChangeNotice } from './ClientChanges';
import './ClientChangeNotices.css';

const clientChangeText = defineTranslations('en', {
    changed: '{observer} · Client probe no longer reports a realm name',
    unknown: '{observer} · Realm reporting unknown',
    dates: 'First affected capture: {firstAffected}. Last capture with a realm name: {lastGood}.',
    effect: 'A missing realm name does not prove a duplicate or data loss, and this notice does not change totals. Review suspected duplicates before relying on combined totals, which can count a character twice.',
    withheld: 'Comparison withheld for the observation on {latest}. The addon may be too old to tell, or capture metadata is missing or conflicting. Update the addon and import a fresh capture.',
    review: 'Review character identity',
    compatibility: 'Review addon compatibility',
}, {
    nb: {
        changed: '{observer} · Klientmålingen rapporterer ikke lenger et realmnavn',
        unknown: '{observer} · Ukjent om klienten rapporterer realmnavn',
        dates: 'Første berørte måling: {firstAffected}. Siste måling med realmnavn: {lastGood}.',
        effect: 'Et manglende realmnavn er ikke bevis på en duplikatoppføring eller tap av data, og dette varselet endrer ikke totalene. Se gjennom mulige duplikater før du bruker samlede totaler, som kan telle samme karakter to ganger.',
        withheld: 'Sammenligningen er holdt tilbake for observasjonen {latest}. Tillegget kan være for gammelt til å si noe, eller målemetadata kan mangle eller sprike. Oppdater tillegget og importer en ny måling.',
        review: 'Se gjennom karakteridentitet',
        compatibility: 'Se tilleggskompatibilitet',
    },
});

export const useClientChangeLabels = () => {
    const text = useTranslation(clientChangeText);
    const { fill, dateTime } = useMessageFormat();
    return (notice: ClientChangeNotice) => {
        const observer = notice.name;
        if (notice.firstAffectedAt && notice.lastGoodAt) {
            return {
                title: fill(text.changed, { observer }),
                description: `${fill(text.dates, { firstAffected: dateTime(notice.firstAffectedAt), lastGood: dateTime(notice.lastGoodAt) })} ${text.effect}`,
                action: text.review,
                path: '/characters#identity',
            };
        }
        return {
            title: fill(text.unknown, { observer }),
            description: fill(text.withheld, { latest: dateTime(notice.latestObservationAt) }),
            action: text.compatibility,
            path: '/settings#addons',
        };
    };
};

export const ClientChangeNotices = ({ workspaceId }: { workspaceId?: Guid | string }) => {
    const { clientChanges } = useDataQuality();
    if (!clientChanges || clientChanges.workspaceId !== workspaceId?.toString()) return null;
    return clientChanges.notices.map(notice => <div key={notice.id} role='alert'>
        <Message severity='info' live={false}>
            <div className='client-change-notice'>
                <strong>{notice.title}</strong>
                <p>{notice.description}</p>
            </div>
        </Message>
    </div>);
};
