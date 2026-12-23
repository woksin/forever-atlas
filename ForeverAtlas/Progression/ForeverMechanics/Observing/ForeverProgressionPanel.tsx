// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { freshnessOf } from '../../../Characters/Hub/freshness';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { foreverText } from '../foreverText';
import { CharacterForeverProgression, ForeverProgressionForCharacter } from './Observing';
import './ForeverProgressionPanel.css';

type Evidence = CharacterForeverProgression['evidence'];
type Origins = CharacterForeverProgression['origins'];

interface ReadingProps {
    title: string;
    origin?: Origins[keyof Origins] | null;
    reading?: { observedAt?: Date | string | null } | null;
    children?: ReactNode;
}

const Reading = ({ title, origin, reading, children }: ReadingProps) => {
    const { locale } = useMessageFormat();
    const { reading: text } = useTranslation(foreverText);
    const observedAt = reading?.observedAt;
    return (
        <div className='forever-reading'>
            <div className='forever-reading__header'>
                <h3 className='forever-reading__title'>{title}</h3>
                {freshnessOf(observedAt) === 'stale' && <Tag value={text.stale} severity='warn' />}
            </div>
            {reading ? <>
                {children}
                <span className='forever-reading__caption'>{fillTemplate(text.line, { source: origin?.source?.toString() ?? text.unknownSource, when: observedAt ? formatRelative(observedAt, undefined, locale) : text.captureUnknown, partial: text.partial })}</span>
            </> : <p className='forever-reading__text forever-reading__muted'>{text.notObserved}</p>}
        </div>
    );
};

const ChallengeTable = ({ rows }: { rows: NonNullable<Evidence['challenges']>['rows'] }) => {
    const { challenges: text } = useTranslation(foreverText);
    return (
    <div className='forever-scroll' role='region' tabIndex={0} aria-label={text.tableLabel}>
        <table className='forever-table' aria-label={text.table}>
            <thead><tr><th scope='col'>{text.challenge}</th><th scope='col'>{text.completion}</th><th scope='col' className='forever-table__end'>{text.rewardPoints}</th></tr></thead>
            <tbody>{rows.map(row => <tr key={row.achievementId}>
                <th scope='row'>{row.title ?? fillTemplate(text.achievement, { id: row.achievementId })}</th>
                <td>{row.completed == null ? text.unknown : row.completed ? text.complete : text.notComplete}</td>
                <td className='forever-table__end'>{row.rewardPoints}</td>
            </tr>)}</tbody>
        </table>
    </div>
    );
};

const Challenges = ({ challenges, detailed }: { challenges: Evidence['challenges']; detailed: boolean }) => {
    const { challenges: text } = useTranslation(foreverText);
    return challenges && <>
        <p className='forever-reading__text'>{fillTemplate(text.summary, { records: challenges.rows.length, complete: challenges.rows.filter(row => row.completed).length })}</p>
        {detailed && <ChallengeTable rows={challenges.rows} />}
    </>;
};

const LibraryBooks = ({ books, detailed }: { books: Evidence['libraryBooks']; detailed: boolean }) => {
    const { books: text } = useTranslation(foreverText);
    return books && <>
        <p className='forever-reading__text'>{fillTemplate(text.summary, { count: books.rows.length })}</p>
        {detailed && <p className='forever-reading__text'>{fillTemplate(text.questIds, { ids: books.rows.map(row => row.questId).join(', ') })}</p>}
    </>;
};

const Readings = ({ evidence, origins, detailed, characterId }: { evidence: Evidence; origins: Origins; detailed: boolean; characterId: Guid }) => {
    const { readings: text } = useTranslation(foreverText);
    return (
    <div className={detailed ? 'forever-readings forever-readings--detailed' : 'forever-readings'}>
        <Reading title={text.legacyPoints} origin={origins.legacyPoints} reading={evidence.legacyPoints}>
            <p className='forever-reading__text'>{fillTemplate(text.pool, { pool: evidence.legacyPoints?.pool ?? text.unknown, spent: evidence.legacyPoints?.spent ?? text.unknown })}</p>
        </Reading>
        <Reading title={text.wellRested} origin={origins.wellRested} reading={evidence.wellRested}>
            <p className='forever-reading__text'>{fillTemplate(text.rank, { rank: evidence.wellRested?.rank ?? '' })}</p>
        </Reading>
        <Reading title={text.legacyChallenges} origin={origins.challenges} reading={evidence.challenges}>
            <Challenges challenges={evidence.challenges} detailed={detailed} />
        </Reading>
        <Reading title={text.libraryBooks} origin={origins.libraryBooks} reading={evidence.libraryBooks}>
            <LibraryBooks books={evidence.libraryBooks} detailed={detailed} />
        </Reading>
        {!detailed && <RouterLink className='forever-reading__text' to={`/progression?tab=forever&character=${characterId}`}>{text.viewEvidence}</RouterLink>}
    </div>
    );
};

export const ForeverProgressionPanel = ({ characterId, detailed = false }: { characterId: Guid; detailed?: boolean }) => {
    const { panel: text } = useTranslation(foreverText);
    const [result] = ForeverProgressionForCharacter.use({ characterId });
    const progress = result.data?.[0];
    return (
        <Surface as='section' className='forever-panel'>
            <h2 className='forever-panel__title'>{text.title}</h2>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!progress} emptyMessage={text.empty}>
                {progress && <Readings evidence={progress.evidence} origins={progress.origins} detailed={detailed} characterId={characterId} />}
            </QueryState>
        </Surface>
    );
};
