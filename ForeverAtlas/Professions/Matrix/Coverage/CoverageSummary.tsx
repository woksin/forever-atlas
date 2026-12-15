// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { formatRelative } from '../../../Design/format';
import { Panel } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ProfessionsTable } from '../../ProfessionsTable';
import { rarelyPlayedDays } from './buildCoverage';
import type { Coverage } from './Coverage';
import { coverageText } from './coverageText';

export const CoverageSummary = ({ coverage, now }: { coverage: Coverage; now: Date }) => {
    const text = useTranslation(coverageText);
    const format = useMessageFormat();
    const list = new Intl.ListFormat(format.locale);
    const rows = [
        { label: text.gap, notes: coverage.gaps.map(profession => profession.name) },
        {
            label: text.rarelyPlayed,
            notes: coverage.rarelyPlayedOnly.map(({ profession, character, lastPlayedAt }) => format.fill(text.rareEntry, {
                profession: profession.name, character: character.name, age: formatRelative(lastPlayedAt, now, format.locale),
            })),
        },
        {
            label: text.duplicatePair,
            notes: coverage.duplicatePairs.map(({ professions, characters }) => format.fill(text.pair, {
                first: professions[0].name, second: professions[1].name, characters: list.format(characters.map(character => character.name)),
            })),
        },
    ];
    return (
        <Panel title={text.summary}>
            <p className='professions-text professions-text--secondary'>{format.fill(text.altNote, { days: rarelyPlayedDays })}</p>
            <ProfessionsTable label={text.summary}>
                <tbody>
                    {rows.map(row => (
                        <tr key={row.label}>
                            <th scope='row'>{row.label}</th>
                            <td>{row.notes.length === 0 ? text.none : list.format(row.notes)}</td>
                        </tr>
                    ))}
                </tbody>
            </ProfessionsTable>
        </Panel>
    );
};
