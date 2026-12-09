// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useRef } from 'react';
import { useLocation } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { formatCopper, formatRelative, isStale } from '../../../Design/format';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CharactersText, charactersText } from '../../charactersText';
import { PinSectionSource, SourcesForCharacter } from './Sources';
import { SectionSourcesViewModel } from './SectionSourcesViewModel';
import './sources.css';

type Comparison = ReturnType<typeof SourcesForCharacter.use>[0]['data'][number];
type Candidate = Comparison['candidates'][number];

// The order of the server's SourcedSection: gold, professions, bags, bank.
const sectionKeys = ['gold', 'professions', 'bags', 'bank'] as const;

type SourcesText = CharactersText['sources'];
type Format = ReturnType<typeof useMessageFormat>;

const sourceName = (text: SourcesText, source: string): string => (text.names as Record<string, string>)[source] ?? source;

/** The section's value as one source observed it. Only the fields of that section are set. */
const valueOf = (candidate: Candidate, text: SourcesText, format: Format): string => {
    if (candidate.copper != null) return formatCopper(candidate.copper, format.locale);
    if (!candidate.professions) return format.fill(text.items, { distinct: candidate.distinctItems ?? 0, quantity: candidate.itemQuantity ?? 0 });
    if (candidate.professions.length === 0) return text.noProfessions;
    return candidate.professions
        .map(profession => format.fill(profession.maxSkill ? text.skillOfMax : text.skill, { profession: profession.professionKey, skill: profession.skill, max: profession.maxSkill ?? 0 }))
        .join(', ');
};

interface PinProps { busy: boolean; onPin: (section: Comparison['section'], source: string | undefined) => void }

const CandidateRow = ({ candidate, section, title, busy, onPin }: PinProps & { candidate: Candidate; section: Comparison['section']; title: string }) => {
    const { sources: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const name = sourceName(text, candidate.source);
    const age = candidate.observedAt ? formatRelative(candidate.observedAt, undefined, format.locale) : text.undated;
    return (
        <li>
            <div className='source-row'>
                <span className='source-row__text'>{format.fill(text.row, { source: name, value: valueOf(candidate, text, format), age })}</span>
                <CompletenessChip completeness={candidate.completeness} />
                {candidate.observedAt && isStale(candidate.observedAt) && <Tag severity='warn' value={text.stale} />}
                {candidate.isInUse && <Tag severity='info' value={text.inUse} />}
                {!candidate.isPinned && (
                    <Button size='small' variant='outline' disabled={busy} onClick={() => onPin(section, candidate.source)}
                        aria-label={format.fill(text.pinLabel, { source: name, section: title })} label={text.pin} />
                )}
            </div>
        </li>
    );
};

const ComparisonRows = ({ row, busy, onPin }: PinProps & { row: Comparison }) => {
    const { sources: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const title = text.sections[sectionKeys[Number(row.section)] ?? 'gold'];
    const pinned = row.pinnedSource ? sourceName(text, row.pinnedSource) : undefined;
    const pinnedHere = row.candidates.some(candidate => candidate.isPinned);
    return (
        <section aria-label={title} className='source-comparison'>
            <div className='source-comparison__header'>
                <h3 className='source-comparison__title'>{title}</h3>
                <Tag severity={row.disagrees ? 'warn' : 'secondary'} value={row.disagrees ? text.disagree : text.agree} />
                {pinned && <Tag severity='secondary' value={format.fill(text.pinnedTo, { source: pinned })} />}
                {pinned && <Button size='small' variant='ghost' disabled={busy} onClick={() => onPin(row.section, undefined)} label={text.unpin} />}
            </div>
            {pinned && !pinnedHere && <p className='source-comparison__waiting'>{format.fill(text.pinnedWaiting, { source: pinned })}</p>}
            <ul aria-label={format.fill(text.listLabel, { section: title })} className='source-comparison__list'>
                {row.candidates.map(candidate => <CandidateRow key={candidate.source} candidate={candidate} section={row.section} title={title} busy={busy} onPin={onPin} />)}
            </ul>
        </section>
    );
};

/**
 * Where import sources overlap on a section of this character: each source's value with its age, which one is in use,
 * and a pin per section (ADR 0151). Renders nothing when every section has one source.
 */
export const SectionSourcesPanel = withViewModel<SectionSourcesViewModel, { characterId: Guid; onChanged?: () => void }>(SectionSourcesViewModel, ({ viewModel: sources, props: { characterId, onChanged } }) => {
    const { sources: text } = useTranslation(charactersText);
    const heading = useId();
    const { hash } = useLocation();
    const panel = useRef<HTMLElement>(null);
    const [result] = SourcesForCharacter.use({ characterId });
    const [command] = PinSectionSource.use();
    const rows = result.isReady && result.hasData ? result.data ?? [] : [];
    const hasRows = rows.length > 0;
    useEffect(() => {
        if (hasRows && hash === '#section-sources') panel.current?.scrollIntoView();
    }, [hasRows, hash]);
    if (!hasRows) return null;

    const pin = (section: Comparison['section'], source: string | undefined) => sources.pin(command, characterId, section, source, onChanged);

    return (
        <Surface as='section' ref={panel} id='section-sources' aria-labelledby={heading} className='section-sources'>
            <h2 id={heading} className='section-sources__title'>{text.title}</h2>
            <p className='section-sources__note'>{text.note}</p>
            {sources.failed && <Message severity='error' text={text.failed} />}
            {rows.map(row => <ComparisonRows key={String(row.section)} row={row} busy={sources.busy} onPin={pin} />)}
        </Surface>
    );
});
