import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { DemoChip, FoldedPanel, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CharacterProfessionLine, ProfessionLinesInWorkspace } from './SkillLines';
import { skillLinesText } from './skillLinesText';
import './ProfessionSkillLinesPanel.css';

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
    // Across all characters this is background to look up; on one character's page it is the content.
    const Frame = characterId ? Panel : FoldedPanel;
    return (
        <Frame title={text.title}>
            <QueryState isReady={query.isReady} isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}
                isEmpty={query.data.length === 0} emptyMessage={text.empty}>
                <div className='profession-skill-lines'>
                    {groupBy(query.data, line => line.characterId.toString()).map(([id, group]) => (
                        <div key={id}>
                            {!characterId && <h3 className='profession-skill-lines__character'>{group[0].characterName} {group[0].isDemo && <DemoChip />}</h3>}
                            {groupBy(group, line => line.header ?? '').map(([header, lines]) => (
                                <div key={header}>
                                    {header && <p className='profession-skill-lines__header'>{header}</p>}
                                    <ul className='profession-skill-lines__list'>
                                        {lines.map(line => (
                                            <li className='profession-skill-lines__line' key={line.name}>
                                                {format.fill(line.maxSkill == null ? text.rankWithoutMax : text.rank, {
                                                    name: line.name, skill: format.number(line.skill), max: line.maxSkill == null ? '' : format.number(line.maxSkill),
                                                })}
                                                {includeCatalog && !line.hasRecipeCatalog && <> · {text.noCatalog}</>}
                                            </li>
                                        ))}
                                    </ul>
                                </div>
                            ))}
                        </div>
                    ))}
                </div>
            </QueryState>
        </Frame>
    );
};
