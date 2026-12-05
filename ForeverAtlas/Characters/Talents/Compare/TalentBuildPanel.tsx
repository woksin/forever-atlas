import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { TalentBuildsInWorkspace } from './TalentBuildQuery';
import { talentBuildText } from './talentBuildText';

export const TalentBuildPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = TalentBuildsInWorkspace.use({ workspaceId });
    const text = useTranslation(talentBuildText);
    const format = useMessageFormat();
    return (
        <QueryState {...query} isEmpty={query.data.length === 0} emptyMessage={text.empty}>
            <Typography color='text.secondary'>{text.evidence}</Typography>
            <TableContainer>
                <Table size='small'>
                    <TableHead><TableRow>
                        {[text.character, text.className, text.build, text.points, text.observed, text.change].map(label => <TableCell key={label}>{label}</TableCell>)}
                    </TableRow></TableHead>
                    <TableBody>
                        {query.data.map(({ characterId, characterName, className, snapshot, previousBuildAt }) => (
                            <TableRow key={String(characterId)}>
                                <TableCell component='th' scope='row'>{characterName}</TableCell>
                                <TableCell>{className ?? text.unknown}</TableCell>
                                <TableCell>{snapshot?.name ?? text.unknown}</TableCell>
                                <TableCell>{snapshot?.pointsByTree.map(tree => tree.points == null ? '?' : format.number(tree.points)).join(' / ') || text.unknown}</TableCell>
                                <TableCell>{snapshot ? format.instant(snapshot.observedAt) : text.unknown}</TableCell>
                                <TableCell>{previousBuildAt ? format.fill(text.changed, { time: format.instant(previousBuildAt) }) : text.noComparison}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
        </QueryState>
    );
};
