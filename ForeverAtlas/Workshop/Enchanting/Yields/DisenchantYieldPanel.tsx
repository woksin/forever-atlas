import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DisenchantYieldsInWorkspace } from './DisenchantYieldQuery';
import { disenchantYieldText } from './disenchantYieldText';

export const DisenchantYieldPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = DisenchantYieldsInWorkspace.use({ workspaceId });
    const text = useTranslation(disenchantYieldText);
    const format = useMessageFormat();
    const item = (id: number) => format.fill(text.item, { id });
    return (
        <Panel title={text.title}>
            <QueryState {...query} isEmpty={query.data.length === 0} emptyMessage={text.empty}>
                <Typography color='text.secondary'>{text.evidence}</Typography>
                <TableContainer>
                    <Table size='small' aria-label={text.title}>
                        <TableHead><TableRow>
                            {[text.character, text.source, text.count, text.materials, text.last].map(label => <TableCell key={label}>{label}</TableCell>)}
                        </TableRow></TableHead>
                        <TableBody>
                            {query.data.map(row => (
                                <TableRow key={`${row.characterId}:${row.itemId}`}>
                                    <TableCell>{row.characterName}</TableCell>
                                    <TableCell>{item(row.itemId)}</TableCell>
                                    <TableCell>{format.number(row.observations)}</TableCell>
                                    <TableCell>{row.materials.map(material => format.fill(text.quantity, { item: item(material.itemId), quantity: material.quantity })).join(', ')}</TableCell>
                                    <TableCell>{format.instant(row.lastObservedAt)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            </QueryState>
        </Panel>
    );
};
