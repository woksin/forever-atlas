// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { glossaryTermKeys } from '../../../Glossary/glossaryTerms';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CatalogCoverageForWorkspace, type CatalogCoverageArea, type CatalogCoverageGaps } from './Report';
import { catalogCoverageText } from './catalogCoverageText';
import './CatalogCoveragePage.css';

const MissingEntries = ({ gaps, label }: { gaps?: CatalogCoverageGaps; label: string }) => {
    const text = useTranslation(catalogCoverageText);
    const { number } = useMessageFormat();
    if (gaps == null) return <>{text.notChecked}</>;
    return <>
        {number(gaps.count)}
        {gaps.sample.length > 0 && <details>
            <summary aria-label={`${label}: ${text.missingIds}`}>{text.missingIds}</summary>
            <p className='catalog-coverage__sample'>{gaps.sample.join(', ')}</p>
        </details>}
    </>;
};

const DataVersion = ({ area }: { area: CatalogCoverageArea }) => {
    const text = useTranslation(catalogCoverageText);
    const { fill } = useMessageFormat();
    return <div className='catalog-coverage__version'>
        {area.version && <span>{fill(text.versionValue, { version: area.version })}</span>}
        {area.build && <span>{fill(text.buildValue, { build: area.build })}</span>}
        <span>{area.freshness === 'fixture' ? text.fixture : text.unknownFreshness}</span>
        {area.mismatchedVersionReferences != null &&
            <span>{fill(text.mismatches, { count: area.mismatchedVersionReferences })}</span>}
    </div>;
};

const CoverageTable = ({ areas }: { areas: CatalogCoverageArea[] }) => {
    const text = useTranslation(catalogCoverageText);
    const { number } = useMessageFormat();
    return <NativeCardTable aria-label={text.title} className='catalog-coverage__table'>
        <thead><tr>
            <th scope='col'>{text.area}</th>
            <th scope='col'>{text.entries}</th>
            <th scope='col'>{text.verified}</th>
            <th scope='col'>{text.unverified}</th>
            <th scope='col'>{text.foreverUnknown}</th>
            <th scope='col'>{text.gaps}</th>
            <th scope='col'>{text.version}</th>
        </tr></thead>
        <tbody>
            {areas.map(area => {
                const label = text.areas[area.key as keyof typeof text.areas] ?? area.key;
                return <tr key={area.key}>
                    <th scope='row'>{label}</th>
                    <td>{number(area.entries)}</td>
                    <td>{number(area.verified)}</td>
                    <td>{number(area.unverified)}</td>
                    <td>{number(area.foreverUnknown)}</td>
                    <td><MissingEntries gaps={area.gaps} label={label} /></td>
                    <td><DataVersion area={area} /></td>
                </tr>;
            })}
            <tr>
                <th scope='row'>{text.areas.glossary}</th>
                <td>{number(glossaryTermKeys.length)}</td>
                <td>{text.notApplicable}</td>
                <td>{text.notApplicable}</td>
                <td>{text.notApplicable}</td>
                <td>{text.notApplicable}</td>
                <td>{text.notApplicable}</td>
            </tr>
        </tbody>
    </NativeCardTable>;
};

const WorkspaceReport = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(catalogCoverageText);
    const { fill } = useMessageFormat();
    const [result, refresh] = CatalogCoverageForWorkspace.use({ workspaceId });
    const report = result.isReady && result.hasData ? result.data : undefined;
    const areas = report?.areas ?? [];
    return <div>
        <Button variant='outline' disabled={result.isPerforming} onClick={() => refresh({ workspaceId })}>{text.refresh}</Button>
        <QueryState {...result} hasData={result.hasData} isEmpty={areas.length === 0} emptyMessage={text.unavailable}>
            {areas.length > 0 && <div className='catalog-coverage__report'>
                <p className='catalog-coverage__text'>{report?.observedBuild ? fill(text.observedBuild, { build: report.observedBuild }) : text.noObservedBuild}</p>
                <CoverageTable areas={areas} />
            </div>}
        </QueryState>
    </div>;
};

export const catalogCoveragePath = '/settings/catalog-coverage';

export const CatalogCoveragePage = () => {
    const text = useTranslation(catalogCoverageText);
    const { selected } = useSelectedWorkspace();
    return <div className='catalog-coverage'>
        <h1 className='catalog-coverage__title'>{text.title}</h1>
        <p className='catalog-coverage__text catalog-coverage__text--secondary'>{text.intro}</p>
        <p className='catalog-coverage__text catalog-coverage__text--secondary'>{text.scope}</p>
        <p className='catalog-coverage__text catalog-coverage__text--secondary'>{text.verification}</p>
        <p className='catalog-coverage__text catalog-coverage__text--secondary'>{text.missing}</p>
        {selected ? <WorkspaceReport key={selected.id.toString()} workspaceId={selected.id} /> :
            <p className='catalog-coverage__text' role='status'>{text.noWorkspace}</p>}
    </div>;
};
