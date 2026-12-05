// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { collectionsText } from '../../collectionsText';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { MountJournalsInWorkspace } from './Evidence';

export const MountEvidence = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = MountJournalsInWorkspace.use({ workspaceId });
    const { mounts } = useTranslation(collectionsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    return <section aria-labelledby='mount-evidence'>
        <Typography component='h2' variant='h2' id='mount-evidence'>{mounts.title}</Typography>
        <Typography>{mounts.notice}</Typography>
        <QueryState {...result} isEmpty={!result.data.length} emptyReason='needsAddon' emptySection='mounts' emptyMessage={mounts.empty}>
            {result.data.map(journal => <details key={journal.characterId.toString()}>
                <summary>{journal.isDemo && mounts.fixture}{fillTemplate(mounts.summary, { name: journal.name, alias: journal.accountAlias ?? mounts.unknown, count: journal.journalIds.length })}</summary>
                <Typography>{fillTemplate(mounts.observer, { key: journal.sourceCharacterKey ?? mounts.unknown, time: journal.observedAt ? new Date(journal.observedAt).toLocaleString(locale) : mounts.timeUnknown })}</Typography>
                <Typography>{fillTemplate(mounts.ids, { ids: journal.journalIds.join(', ') })}</Typography>
            </details>)}
        </QueryState>
    </section>;
};
