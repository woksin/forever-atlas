// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Button, Paper, Typography } from '@mui/material';
import { latestPinned, useJournalNotes } from '../../Characters/Journal/Listing/journalView';
import { PinnedJournalNotePreview } from '../../Characters/Journal/Listing/PinnedJournalNote';
import { panelPadding } from '../../Design/responsive';
import { fillTemplate } from '../../Localization/fillTemplate';
import { EntityCardTrigger } from '../../Layout/Cards/EntityCard';
import { digestText } from './digestText';
import { useDigestBlocks, type DigestBlock } from './useDigestBlocks';
import { useVisitDigest, type VisitDigest } from './visitContext';

const DigestSection = ({ block }: { block: DigestBlock }) => (
    <Box>
        <Typography component='h3' variant='subtitle1'>{block.title}</Typography>
        {block.source && <Typography variant='body2' color='text.secondary'>{block.source}</Typography>}
        {block.summary && <Typography variant='body2'>{block.summary}</Typography>}
        <Box component='ul' sx={{ m: 0, pl: 3 }}>
            {block.rows?.map((row, index) => <Typography key={index} component='li' variant='body2'>{row}{block.entities?.[index] && <EntityCardTrigger entity={block.entities[index]!.entity} name={block.entities[index]!.name} />}</Typography>)}
        </Box>
        {block.note && <Typography variant='body2' color='text.secondary'>{block.note}</Typography>}
    </Box>
);

const DigestCard = ({ workspaceId, visit }: { workspaceId: Guid; visit: VisitDigest }) => {
    const heading = useId();
    const text = useTranslation(digestText);
    const { blocks, formatAt } = useDigestBlocks(workspaceId, visit, text);
    const { book } = useJournalNotes(workspaceId);
    const pinned = latestPinned(book?.notes);
    const visible = blocks.filter(block => !block.status && block.rows?.length);
    const loading = blocks.some(block => block.status === 'loading');
    const unavailable = blocks.some(block => block.status === 'unavailable');
    const settledAndEmpty = !visible.length && !loading && !unavailable;
    if (!pinned && settledAndEmpty && visit.visibility !== 'opened') return null;

    return (
        <Paper variant='outlined' component='section' aria-labelledby={heading} sx={{ p: panelPadding, display: 'grid', gap: 1.5, overflowWrap: 'anywhere' }}>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 1 }}>
                <Typography id={heading} component='h2' variant='h2'>{text.title}</Typography>
                <Button size='small' onClick={visit.dismiss}>{text.dismiss}</Button>
            </Box>
            <Typography variant='body2' color='text.secondary'>{fillTemplate(text.introduction, { at: formatAt(visit.previous) })}</Typography>
            {visible.map(block => <DigestSection key={block.title} block={block} />)}
            {pinned && <PinnedJournalNotePreview workspaceId={workspaceId} note={pinned} />}
            {loading && <Typography role='status' color='text.secondary'>{text.loading}</Typography>}
            {unavailable && <Typography color='text.secondary'>{text.unavailable}</Typography>}
            {settledAndEmpty && <Typography color='text.secondary'>{text.empty}</Typography>}
        </Paper>
    );
};

export const SinceLastVisitCard = ({ workspaceId }: { workspaceId: Guid }) => {
    const visit = useVisitDigest();
    if (visit?.workspaceId !== workspaceId.toString()) return null;
    if (visit.visibility === 'dismissed') return null;
    return <DigestCard key={visit.workspaceId} workspaceId={workspaceId} visit={visit} />;
};
