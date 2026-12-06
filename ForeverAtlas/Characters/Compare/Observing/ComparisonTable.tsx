// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Link, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from '@mui/material';
import type { EquipmentAuditPreferences } from '../../Equipment/Audit/equipmentPreferences';
import type { CharacterComparison } from './Observing';
import { CooldownEvidence, GoldEvidence, ItemLevelEvidence, LevelEvidence, LockoutEvidence, ReadinessEvidence, SkillEvidence } from './ComparisonFacts';
import { ObservationAge } from './ObservationAge';
import { characterComparisonText } from './characterComparisonText';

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

    return <TableContainer component={Paper} variant='outlined' role='region' aria-label={text.title} tabIndex={0} sx={{ maxWidth: '100%' }}>
        <Table size='small' aria-label={text.title} sx={{
            tableLayout: 'fixed', minWidth: 128 + characters.length * 200,
            '& th, & td': { verticalAlign: 'top', overflowWrap: 'anywhere' },
            '& tr > th:first-of-type': { width: 128, position: 'sticky', left: 0, zIndex: 1, bgcolor: 'background.paper' },
        }}>
            <TableHead><TableRow>
                <TableCell scope='col'>{text.measure}</TableCell>
                {characters.map(character => <TableCell key={character.id.toString()} scope='col'>
                    <Link component={RouterLink} to={`/characters/${character.id.toString()}?workspace=${character.workspaceId.toString()}`}>{labelOf(character)}</Link>
                </TableCell>)}
            </TableRow></TableHead>
            <TableBody>{rows.map(row => <TableRow key={row.label}>
                <TableCell component='th' scope='row'>{row.label}</TableCell>
                {characters.map(character => <TableCell key={character.id.toString()}>{row.cell(character)}</TableCell>)}
            </TableRow>)}</TableBody>
        </Table>
    </TableContainer>;
};
