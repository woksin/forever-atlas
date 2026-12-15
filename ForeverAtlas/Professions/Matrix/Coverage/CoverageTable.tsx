// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ProfessionsTable } from '../../ProfessionsTable';
import { coverageText } from './coverageText';
import type { Coverage } from './Coverage';
import type { CoverageCell } from './CoverageCell';
import { CoverageSpecialization } from './CoverageSpecialization';

const SkillCell = ({ workspaceId, characterId, cell, now }: { workspaceId: Guid; characterId: string; cell?: CoverageCell; now: Date }) => {
    const text = useTranslation(coverageText);
    const format = useMessageFormat();
    if (!cell) return <td className='professions-text--secondary'>{text.notListed}</td>;
    const skill = cell.skill === undefined ? text.unobserved : format.number(cell.skill);
    const age = cell.skill === undefined || !cell.recordedAt ? undefined : formatRelative(cell.recordedAt, now, format.locale);
    return (
        <td>
            <span className='professions-text--block'>{format.fill(text.skill, { skill })}</span>
            {cell.skill !== undefined && <span className='professions-text--block professions-text--secondary'>
                {age ? format.fill(cell.source === 'manual' ? text.enteredAge : text.importedAge, { age }) : text.unknownAge}
            </span>}
            <span className='professions-text--block'>{format.fill(text.recipes, { count: cell.listedRecipes })}</span>
            <CoverageSpecialization workspaceId={workspaceId} characterId={characterId} professionKey={cell.reportedKey} />
        </td>
    );
};

export const CoverageTable = ({ workspaceId, coverage, now }: { workspaceId: Guid; coverage: Coverage; now: Date }) => {
    const text = useTranslation(coverageText);
    return (
        <ProfessionsTable label={text.title}>
            <thead>
                <tr>
                    <th scope='col'>{text.character}</th>
                    {coverage.columns.map(column => (
                        <th key={column.key} scope='col'>
                            <span className='professions-table-cell--capitalize'>{column.name}</span>
                            {column.isSecondary && <span className='professions-text--block professions-text--secondary'>{text.secondary}</span>}
                        </th>
                    ))}
                </tr>
            </thead>
            <tbody>
                {coverage.rows.map(row => (
                    <tr key={row.id}>
                        <th scope='row'>{row.name}</th>
                        {coverage.columns.map(column => (
                            <SkillCell key={column.key} workspaceId={workspaceId} characterId={row.id} cell={row.cells.get(column.key)} now={now} />
                        ))}
                    </tr>
                ))}
            </tbody>
        </ProfessionsTable>
    );
};
