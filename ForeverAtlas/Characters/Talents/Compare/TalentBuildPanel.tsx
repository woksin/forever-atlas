import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { TalentBuildsInWorkspace } from './Compare';
import { talentBuildText } from './talentBuildText';
import './talentBuild.css';

export const TalentBuildPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = TalentBuildsInWorkspace.use({ workspaceId });
    const text = useTranslation(talentBuildText);
    const format = useMessageFormat();
    const heading = useId();
    return (
        <QueryState {...query} hasData={query.hasData} isEmpty={query.data.length === 0} emptyMessage={text.empty}>
            <p id={heading} className='talent-build__text'>{text.evidence}</p>
            <div className='talent-build__scroll' role='region' aria-labelledby={heading} tabIndex={0}>
                <table className='talent-build__table' aria-labelledby={heading}>
                    <thead><tr>
                        {[text.character, text.className, text.build, text.points, text.observed, text.change].map(label => <th key={label} scope='col'>{label}</th>)}
                    </tr></thead>
                    <tbody>
                        {query.data.map(({ characterId, characterName, className, snapshot, previousBuildAt }) => (
                            <tr key={String(characterId)}>
                                <th scope='row'>{characterName}</th>
                                <td>{className ?? text.unknown}</td>
                                <td>{snapshot?.name ?? text.unknown}</td>
                                <td>{snapshot?.pointsByTree.map(tree => tree.points == null ? '?' : format.number(tree.points)).join(' / ') || text.unknown}</td>
                                <td>{snapshot ? format.instant(snapshot.observedAt) : text.unknown}</td>
                                <td>{previousBuildAt ? format.fill(text.changed, { time: format.instant(previousBuildAt) }) : text.noComparison}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        </QueryState>
    );
};
