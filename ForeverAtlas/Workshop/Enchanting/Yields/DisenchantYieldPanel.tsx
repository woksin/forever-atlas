import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DisenchantYieldsInWorkspace } from './Yields';
import { disenchantYieldText } from './disenchantYieldText';
import '../../workshop.css';

export const DisenchantYieldPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = DisenchantYieldsInWorkspace.use({ workspaceId });
    const text = useTranslation(disenchantYieldText);
    const format = useMessageFormat();
    const item = (id: number) => format.fill(text.item, { id });
    return (
        <Panel title={text.title}>
            <QueryState {...query} hasData={query.hasData} isEmpty={query.data.length === 0} emptyMessage={text.empty}>
                <p className='workshop-text workshop-text--secondary'>{text.evidence}</p>
                <div className='workshop-table-scroll' role='region' tabIndex={0} aria-label={text.title}>
                    <table className='workshop-table' aria-label={text.title}>
                        <thead><tr>
                            {[text.character, text.source, text.count, text.materials, text.last].map(label => <th key={label} scope='col'>{label}</th>)}
                        </tr></thead>
                        <tbody>
                            {query.data.map(row => (
                                <tr key={`${row.characterId}:${row.itemId}`}>
                                    <td>{row.characterName}</td>
                                    <td>{item(row.itemId)}</td>
                                    <td>{format.number(row.observations)}</td>
                                    <td>{row.materials.map(material => format.fill(text.quantity, { item: item(material.itemId), quantity: material.quantity })).join(', ')}</td>
                                    <td>{format.instant(row.lastObservedAt)}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            </QueryState>
        </Panel>
    );
};
