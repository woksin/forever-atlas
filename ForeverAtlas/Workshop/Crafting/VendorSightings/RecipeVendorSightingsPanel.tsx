import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { formatCopper, formatRelative } from '../../../Design/format';
import { FoldedSection } from '../../../Design/FoldedSection';
import { DemoChip } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useNow } from '../../../Agenda/useNow';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RecipeVendorsInWorkspace } from './VendorSightings';
import { vendorSightingsText } from './vendorSightingsText';
import '../../workshop.css';

const pageSize = 20;

export const RecipeVendorSightingsPanel = ({ workspaceId, search, recipeName }: { workspaceId: Guid; search: string; recipeName?: string }) => {
    const text = useTranslation(vendorSightingsText);
    const format = useMessageFormat();
    const now = useNow();
    const [query] = RecipeVendorsInWorkspace.use({ workspaceId });
    const [choice, setChoice] = useState<boolean>();
    const [limit, setLimit] = useState(pageSize);
    const candidates = search ? query.data.filter(({ item }) =>
        item.name?.toLocaleLowerCase().includes(search) || String(item.itemId) === search) : query.data;
    const recipeHint = recipeName?.toLocaleLowerCase();
    const related = recipeHint && !search ? candidates.filter(({ item }) => item.name?.toLocaleLowerCase().includes(recipeHint)) : [];
    const matches = related.length > 0 ? related : candidates;
    if (query.isAuthorized && query.isSuccess && !query.isPerforming && matches.length === 0) return null;

    return (
        <FoldedSection title={`${text.title} (${format.number(matches.length)})`} titleId='workshop-recipe-vendors'
            level='h2' choice={choice} onChoose={setChoice}>
            <QueryState isReady={query.isReady} isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}>
                <p className='workshop-text workshop-text--secondary'>{text.note}</p>
                <ul className='workshop-list workshop-list--bulleted'>
                    {matches.slice(0, limit).map(({ characterId, characterName, isDemo, vendor, zone, at, item }) => {
                        const price = formatCopper(item.priceCopper, format.locale);
                        return (
                            <li key={JSON.stringify([characterId.toString(), vendor, zone, item.itemId])}>
                                <p className='workshop-text'>
                                    <strong>{item.name ?? format.fill(text.item, { id: item.itemId })}</strong> · {characterName} {isDemo && <DemoChip />}
                                </p>
                                <p className='workshop-text workshop-text--secondary'>
                                    {format.fill(text.listing, {
                                        vendor, zone, price: item.hasExtendedCost ? format.fill(text.extraCost, { price }) : price,
                                        age: formatRelative(at, now, format.locale),
                                    })}
                                    {item.stock != null && <> · {format.fill(text.stock, { count: format.number(item.stock) })}</>}
                                </p>
                            </li>
                        );
                    })}
                </ul>
                {matches.length > limit && <Button variant='ghost' size='small' type='button' onClick={() => setLimit(limit + pageSize)}>{text.more}</Button>}
            </QueryState>
        </FoldedSection>
    );
};
