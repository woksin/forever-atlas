// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { formatRange } from '../../../Design/evidence';
import { QueryState } from '../../../Design/QueryState';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { FoldedPanel } from '../../../Design/Planning';
import { DemoChip } from '../../progressionShared';
import { RestedXpAlt, RestedXpInWorkspace } from './RestedXp';
import { restedXpText } from './restedXpText';

const marked = (rows: RestedXpAlt[], mark: 'likelyFull' | 'wasting', locale?: string) =>
    new Intl.ListFormat(locale).format(rows.filter(row => row.forecast?.[mark]).map(row => String(row.name)));

const RestedXpTable = ({ rows }: { rows: RestedXpAlt[] }) => {
    const text = useTranslation(restedXpText);
    const { fill, instant, locale } = useMessageFormat();
    const count = (value: number) => Number(value).toLocaleString(locale);
    return <NativeCardTable aria-label={text.title} layout='scroll'>
        <thead>
            <tr>
                <th scope='col'>{text.character}</th>
                <th scope='col'>{text.logout}</th>
                <th scope='col'>{text.observed}</th>
                <th scope='col'>{text.estimate}</th>
                <th scope='col'>{text.samples}</th>
            </tr>
        </thead>
        <tbody>
            {rows.map(row => <tr key={row.id.toString()}>
                <th scope='row'>{String(row.name)} <DemoChip isDemo={row.isDemo} /></th>
                <td>
                    {row.logoutAt ? instant(row.logoutAt) : text.unknown}
                    {row.logoutAt && <div className='progression-caption'>
                        {row.wasResting == null ? text.restingUnknown : row.wasResting ? text.resting : text.notResting}
                    </div>}
                </td>
                <td>
                    {row.restedXpAtLogout == null ? text.unknown : fill(text.xp, { xp: count(row.restedXpAtLogout) })}
                    {row.xpMaxAtLogout != null && <div className='progression-caption'>
                        {fill(text.xpMax, { xp: count(row.xpMaxAtLogout) })}
                    </div>}
                </td>
                <td>{row.forecast ? fill(text.xp, {
                    xp: formatRange(count(row.forecast.low), count(row.forecast.high), locale),
                }) : text.unknown}</td>
                <td>{count(row.pairs)}</td>
            </tr>)}
        </tbody>
    </NativeCardTable>;
};

export const RestedXpPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(restedXpText);
    const { fill, locale } = useMessageFormat();
    const [result] = RestedXpInWorkspace.use({ workspaceId });
    const rows = result.data?.alts ?? [];
    const suggested = rows.find(row => row.id.toString() === result.data?.suggestedAltId?.toString());
    const reason = suggested?.forecast?.wasting ? text.reasonWasting : suggested?.forecast?.likelyFull ? text.reasonFull : text.reasonBank;
    return <FoldedPanel title={text.title}>
        <p className='progression-text'>{text.intro}</p>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={rows.length === 0} emptyMessage={text.empty}>
            <p className='progression-text'><strong>{text.nextHour}:</strong> {suggested ? <>
                {String(suggested.name)} <DemoChip isDemo={suggested.isDemo} />. {reason}
            </> : text.noPick}</p>
            <p className='progression-text'><strong>{text.likelyFull}:</strong> {marked(rows, 'likelyFull', locale) || text.noneFlagged}</p>
            <p className='progression-text'><strong>{text.wasting}:</strong> {marked(rows, 'wasting', locale) || text.noneFlagged}</p>
            <RestedXpTable rows={rows} />
            {result.data && <span className='progression-caption progression-caption--block'>{fill(text.method, { count: result.data.minimumPairs })}</span>}
        </QueryState>
        <span className='progression-caption progression-caption--block'>{text.limits}</span>
    </FoldedPanel>;
};
