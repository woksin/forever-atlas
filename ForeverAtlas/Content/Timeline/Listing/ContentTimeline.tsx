// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextInput } from '@cratis/components/Common';
import { Column, DataTableCore, DataTableRowProcessing } from '@cratis/components/DataTables';
import { Dropdown } from '@cratis/components/Dropdown';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { AllAnnouncements, ContentAnnouncement, ContentTimelineEntry, Timeline } from './Listing';
import { ContentFactStatus } from '../../ContentFactStatus';
import { FactStatusChip, FixtureChip } from '../../FactStatusChip';
import { factKindLabels, factStatusLabels, formatInstant } from '../../labels';
import { contentText } from '../../contentText';
import { QueryState } from '../../../Design/QueryState';
import './ContentTimeline.css';

export interface ContentTimelineProps {
    onOpenFact: (factId: string) => void;
}

const all = '__all';

/** The instant a fact is placed at: effective, else proposed, else when its source was published. */
const placedAt = (fact: ContentTimelineEntry, source?: ContentAnnouncement): number =>
    new Date(fact.effectiveAt ?? fact.proposedEffectiveAt ?? source?.publishedAt ?? source?.observedAt ?? 0).getTime();

/** A source link is shown as a link only when it is a real web address; fixture links are plain text. */
export const SourceLink = ({ source }: { source?: ContentAnnouncement }) => {
    const { timeline } = useTranslation(contentText);
    if (!source) return <>{timeline.unknownSource}</>;
    return source.isFixture
        ? <span title={source.sourceUrl}>{source.headlineKey}</span>
        : <a className='content-timeline__source-link' href={source.sourceUrl} target='_blank' rel='noopener noreferrer'>{source.headlineKey}</a>;
};

/** Live content timeline with filters. Tentative facts are listed but marked; they drive nothing until verified. */
export const ContentTimeline = ({ onOpenFact }: ContentTimelineProps) => {
    const { common, labels, timeline: text } = useTranslation(contentText);
    const kinds = factKindLabels(labels.factKind);
    const statuses = factStatusLabels(labels.factStatus);
    const [facts] = Timeline.use();
    const [announcements] = AllAnnouncements.use();
    const [region, setRegion] = useState(all);
    const [ruleset, setRuleset] = useState(all);
    const [status, setStatus] = useState<string>(all);
    const [search, setSearch] = useState('');
    const filterId = useId();

    const sources = useMemo(() => new Map(announcements.data.map(a => [a.id.toString(), a])), [announcements.data]);
    const regions = useMemo(() => [...new Set(announcements.data.map(a => a.region))].sort(), [announcements.data]);
    const rulesets = useMemo(() => [...new Set(announcements.data.map(a => a.ruleset))].sort(), [announcements.data]);

    const rows = useMemo(() => {
        const needle = search.trim().toLowerCase();
        return facts.data
            .map(fact => ({ fact, source: sources.get(fact.announcementId.toString()) }))
            .filter(({ fact, source }) =>
                (region === all || source?.region === region) &&
                (ruleset === all || source?.ruleset === ruleset) &&
                (status === all || fact.status === Number(status)) &&
                (!needle || fact.assertion.toLowerCase().includes(needle) || (source?.headlineKey.toLowerCase().includes(needle) ?? false) ||
                    fact.subjects.some(subject => subject.key.toLowerCase().includes(needle))))
            .sort((a, b) => placedAt(b.fact, b.source) - placedAt(a.fact, a.source));
    }, [facts.data, sources, region, ruleset, status, search]);

    return (
        <div className='content-timeline'>
            <div className='content-timeline__filters'>
                <div className='content-timeline__filter content-timeline__filter--search'>
                    <label htmlFor={`${filterId}-search`}>{text.search}</label>
                    <TextInput id={`${filterId}-search`} className='content-timeline__search' value={search} onChange={setSearch} />
                </div>
                <div className='content-timeline__filter'>
                    <label id={`${filterId}-region-label`} htmlFor={`${filterId}-region`}>{text.region}</label>
                    <Dropdown<string | null> id={`${filterId}-region`} aria-labelledby={`${filterId}-region-label`} placeholder=''
                        value={region} onChange={value => setRegion(value ?? region)}
                        options={[{ value: all, label: text.allRegions }, ...regions.map(value => ({ value, label: value }))]} />
                </div>
                <div className='content-timeline__filter'>
                    <label id={`${filterId}-ruleset-label`} htmlFor={`${filterId}-ruleset`}>{text.ruleset}</label>
                    <Dropdown<string | null> id={`${filterId}-ruleset`} aria-labelledby={`${filterId}-ruleset-label`} placeholder=''
                        value={ruleset} onChange={value => setRuleset(value ?? ruleset)}
                        options={[{ value: all, label: text.allRulesets }, ...rulesets.map(value => ({ value, label: value }))]} />
                </div>
                <div className='content-timeline__filter content-timeline__filter--status'>
                    <label id={`${filterId}-status-label`} htmlFor={`${filterId}-status`}>{text.status}</label>
                    <Dropdown<string | null> id={`${filterId}-status`} aria-labelledby={`${filterId}-status-label`} placeholder=''
                        value={status} onChange={value => setStatus(value ?? status)}
                        options={[{ value: all, label: text.allStatuses }, ...Object.entries(statuses).map(([value, label]) => ({ value, label }))]} />
                </div>
            </div>
            <QueryState
                isReady={facts.isReady} isPerforming={facts.isPerforming} hasData={facts.hasData} isAuthorized={facts.isAuthorized} isSuccess={facts.isSuccess}
                isEmpty={facts.data.length === 0}
                emptyMessage={text.empty}>
                {rows.length === 0 ? <p className='content-timeline__no-match'>{text.noMatch}</p> : (
                    <DataTableCore
                        data={rows}
                        dataKey='fact.id'
                        rowProcessing={DataTableRowProcessing.None}
                        emptyMessage={text.noMatch}
                        pt={{
                            tableContainer: { className: 'content-timeline__table-container' },
                            table: { className: 'content-timeline__table', 'aria-label': text.tableLabel },
                        }}>
                        <Column<typeof rows[number]> field='fact.effectiveAt' header={text.effectiveUtc} bodyClassName='content-timeline__date' body={({ fact }) => {
                            const tentativeDate = fact.status === ContentFactStatus.tentative && fact.proposedEffectiveAt != null;
                            return (
                                <>
                                    {tentativeDate ? fillTemplate(text.proposedDate, { date: formatInstant(fact.proposedEffectiveAt, common.unknown) }) : formatInstant(fact.effectiveAt, common.unknown)}
                                    {fact.previousEffectiveAt != null && <div className='content-timeline__previous-date'>{fillTemplate(text.was, { date: formatInstant(fact.previousEffectiveAt, common.unknown) })}</div>}
                                </>
                            );
                        }} />
                        <Column<typeof rows[number]> field='fact.status' header={text.status} body={({ fact }) => <FactStatusChip status={fact.status} />} />
                        <Column<typeof rows[number]> field='fact.kind' header={text.kind} body={({ fact }) => kinds[fact.kind] ?? common.unknown} />
                        <Column<typeof rows[number]> field='fact.assertion' header={text.assertion} body={({ fact }) => (
                            <div className='content-timeline__assertion'>
                                <Button size='small' variant='ghost' className='content-timeline__open-fact' onClick={() => onOpenFact(fact.id.toString())} label={fact.assertion} />
                                {fact.isFixture && <FixtureChip />}
                            </div>
                        )} />
                        <Column<typeof rows[number]> field='source.region' header={text.scope} body={({ source }) => source ? `${source.region} · ${source.ruleset}` : common.unknown} />
                        <Column<typeof rows[number]> field='source.headlineKey' header={text.source} body={({ source }) => <SourceLink source={source} />} />
                        <Column<typeof rows[number]> field='source.publishedAt' header={text.published} bodyClassName='content-timeline__date' body={({ source }) => formatInstant(source?.publishedAt, common.unknown)} />
                    </DataTableCore>
                )}
            </QueryState>
        </div>
    );
};
