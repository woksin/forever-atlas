// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { latestPinned, useJournalNotes } from '../../Characters/Journal/Listing/journalView';
import { PinnedJournalNotePreview } from '../../Characters/Journal/Listing/PinnedJournalNote';
import { fillTemplate } from '../../Localization/fillTemplate';
import { EntityCardTrigger } from '../../Layout/Cards/EntityCard';
import { digestText } from './digestText';
import { useDigestBlocks, type DigestBlock } from './useDigestBlocks';
import { useVisitDigest, type VisitDigest } from './visitContext';
import './SinceLastVisitCard.css';

const DigestSection = ({ block }: { block: DigestBlock }) => (
    <div>
        <h3 className='since-last-visit__section-title'>{block.title}</h3>
        {block.source && <p className='since-last-visit__muted'>{block.source}</p>}
        {block.summary && <p className='since-last-visit__text'>{block.summary}</p>}
        <ul className='since-last-visit__rows'>
            {block.rows?.map((row, index) => <li key={index}>{row}{block.entities?.[index] && <EntityCardTrigger entity={block.entities[index]!.entity} name={block.entities[index]!.name} />}</li>)}
        </ul>
        {block.note && <p className='since-last-visit__muted'>{block.note}</p>}
    </div>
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
        <Surface as='section' aria-labelledby={heading} className='since-last-visit'>
            <div className='since-last-visit__header'>
                <h2 id={heading} className='since-last-visit__title'>{text.title}</h2>
                <Button size='small' onClick={visit.dismiss} label={text.dismiss} />
            </div>
            <p className='since-last-visit__muted'>{fillTemplate(text.introduction, { at: formatAt(visit.previous) })}</p>
            {visible.map(block => <DigestSection key={block.title} block={block} />)}
            {pinned && <PinnedJournalNotePreview workspaceId={workspaceId} note={pinned} />}
            {loading && <p role='status' className='since-last-visit__muted'>{text.loading}</p>}
            {unavailable && <p className='since-last-visit__muted'>{text.unavailable}</p>}
            {settledAndEmpty && <p className='since-last-visit__muted'>{text.empty}</p>}
        </Surface>
    );
};

export const SinceLastVisitCard = ({ workspaceId }: { workspaceId: Guid }) => {
    const visit = useVisitDigest();
    if (visit?.workspaceId !== workspaceId.toString()) return null;
    if (visit.visibility === 'dismissed') return null;
    return <DigestCard key={visit.workspaceId} workspaceId={workspaceId} visit={visit} />;
};
