import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Typography } from '@mui/material';
import { DemoChip, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CharacterProfessionLine, ProfessionLinesInWorkspace } from './SkillLines';
import { skillLinesText } from './skillLinesText';

interface ProfessionSkillLinesPanelProps {
    workspaceId: Guid;
    characterId?: Guid;
    includeCatalog?: boolean;
}

const groupBy = (lines: CharacterProfessionLine[], key: (line: CharacterProfessionLine) => string) => {
    const groups = new Map<string, CharacterProfessionLine[]>();
    for (const line of lines) {
        const id = key(line);
        const group = groups.get(id);
        if (group) group.push(line);
        else groups.set(id, [line]);
    }
    return [...groups.entries()];
};

export const ProfessionSkillLinesPanel = ({ workspaceId, characterId, includeCatalog = false }: ProfessionSkillLinesPanelProps) => {
    const text = useTranslation(skillLinesText);
    const format = useMessageFormat();
    const [query] = ProfessionLinesInWorkspace.use({ workspaceId, characterId, includeCatalog });
    return (
        <Panel title={text.title}>
            <QueryState isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}
                isEmpty={query.data.length === 0} emptyMessage={text.empty}>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2 }}>
                    {groupBy(query.data, line => line.characterId.toString()).map(([id, group]) => (
                        <Box key={id}>
                            {!characterId && <Typography variant='subtitle2'>{group[0].characterName} {group[0].isDemo && <DemoChip />}</Typography>}
                            {groupBy(group, line => line.header ?? '').map(([header, lines]) => (
                                <Box key={header}>
                                    {header && <Typography variant='caption' color='text.secondary'>{header}</Typography>}
                                    <Box component='ul' sx={{ my: 0, pl: 2.5 }}>
                                        {lines.map(line => (
                                            <Typography component='li' variant='body2' key={line.name}>
                                                {format.fill(line.maxSkill == null ? text.rankWithoutMax : text.rank, {
                                                    name: line.name, skill: format.number(line.skill), max: line.maxSkill == null ? '' : format.number(line.maxSkill),
                                                })}
                                                {includeCatalog && !line.hasRecipeCatalog && <> · {text.noCatalog}</>}
                                            </Typography>
                                        ))}
                                    </Box>
                                </Box>
                            ))}
                        </Box>
                    ))}
                </Box>
            </QueryState>
        </Panel>
    );
};
