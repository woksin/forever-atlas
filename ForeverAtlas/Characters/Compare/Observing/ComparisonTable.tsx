// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import type { EquipmentAuditPreferences } from '../../Equipment/Audit/equipmentPreferences';
import type { CharacterComparison } from './Observing';
import { CooldownEvidence, GoldEvidence, ItemLevelEvidence, LevelEvidence, LockoutEvidence, ReadinessEvidence, SkillEvidence } from './ComparisonFacts';
import { ObservationAge } from './ObservationAge';
import { characterComparisonText } from './characterComparisonText';
import './CharacterComparison.css';

interface ComparisonTableProps {
    characters: CharacterComparison[];
    policy?: EquipmentAuditPreferences;
    labelOf: (character: CharacterComparison) => string;
}

export const ComparisonTable = ({ characters, policy, labelOf }: ComparisonTableProps) => {
    const text = useTranslation(characterComparisonText);
    const rows = [
        { label: text.level, cell: (c: CharacterComparison) => <LevelEvidence character={c} /> },
        { label: text.gold, cell: (c: CharacterComparison) => <GoldEvidence gold={c.gold} /> },
        { label: text.professions, cell: (c: CharacterComparison) => <SkillEvidence skills={c.professions} /> },
        { label: text.weaponSkills, cell: (c: CharacterComparison) => <SkillEvidence skills={c.weaponSkills} /> },
        { label: text.itemLevel, cell: (c: CharacterComparison) => <ItemLevelEvidence equipment={c.equipment} /> },
        { label: text.readiness, cell: (c: CharacterComparison) => <ReadinessEvidence equipment={c.equipment} policy={policy} /> },
        { label: text.cooldowns, cell: (c: CharacterComparison) => <CooldownEvidence cooldowns={c.cooldowns} /> },
        { label: text.lockouts, cell: (c: CharacterComparison) => <LockoutEvidence lockouts={c.lockouts} /> },
        { label: text.lastSeen, cell: (c: CharacterComparison) => <ObservationAge observedAt={c.lastObservedAt} /> },
    ];

    return <div className='character-comparison-scroll' role='region' aria-label={text.title} tabIndex={0}>
        <table className='character-comparison-table' aria-label={text.title} style={{ minInlineSize: 128 + characters.length * 200 }}>
            <thead><tr>
                <th scope='col'>{text.measure}</th>
                {characters.map(character => <th key={character.id.toString()} scope='col'>
                    <Link to={`/characters/${character.id.toString()}?workspace=${character.workspaceId.toString()}`}>{labelOf(character)}</Link>
                </th>)}
            </tr></thead>
            <tbody>{rows.map(row => <tr key={row.label}>
                <th scope='row'>{row.label}</th>
                {characters.map(character => <td key={character.id.toString()}>{row.cell(character)}</td>)}
            </tr>)}</tbody>
        </table>
    </div>;
};
