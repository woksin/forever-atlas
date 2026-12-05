import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Button, Typography } from '@mui/material';
import { formatCopper, formatRelative } from '../../../Design/format';
import { DemoChip, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useNow } from '../../../Agenda/useNow';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RecipeVendorsInWorkspace } from './VendorSightings';
import { vendorSightingsText } from './vendorSightingsText';

const pageSize = 20;

export const RecipeVendorSightingsPanel = ({ workspaceId, search, recipeName }: { workspaceId: Guid; search: string; recipeName?: string }) => {
    const text = useTranslation(vendorSightingsText);
    const format = useMessageFormat();
    const now = useNow();
    const [query] = RecipeVendorsInWorkspace.use({ workspaceId });
    const [limit, setLimit] = useState(pageSize);
    const candidates = search ? query.data.filter(({ item }) =>
        item.name?.toLocaleLowerCase().includes(search) || String(item.itemId) === search) : query.data;
    const recipeHint = recipeName?.toLocaleLowerCase();
    const related = recipeHint && !search ? candidates.filter(({ item }) => item.name?.toLocaleLowerCase().includes(recipeHint)) : [];
    const matches = related.length > 0 ? related : candidates;
    if (query.isAuthorized && query.isSuccess && !query.isPerforming && matches.length === 0) return null;

    return (
        <Panel title={text.title}>
            <QueryState isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}>
                <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
                <Box component='ul' sx={{ my: 0, pl: 2.5 }}>
                    {matches.slice(0, limit).map(({ characterId, characterName, isDemo, vendor, zone, at, item }) => {
                        const price = formatCopper(item.priceCopper, format.locale);
                        return (
                            <Box component='li' key={JSON.stringify([characterId.toString(), vendor, zone, item.itemId])}>
                                <Typography variant='body2'>
                                    <strong>{item.name ?? format.fill(text.item, { id: item.itemId })}</strong> · {characterName} {isDemo && <DemoChip />}
                                </Typography>
                                <Typography variant='body2' color='text.secondary'>
                                    {format.fill(text.listing, {
                                        vendor, zone, price: item.hasExtendedCost ? format.fill(text.extraCost, { price }) : price,
                                        age: formatRelative(at, now, format.locale),
                                    })}
                                    {item.stock != null && <> · {format.fill(text.stock, { count: format.number(item.stock) })}</>}
                                </Typography>
                            </Box>
                        );
                    })}
                </Box>
                {matches.length > limit && <Button size='small' onClick={() => setLimit(limit + pageSize)}>{text.more}</Button>}
            </QueryState>
        </Panel>
    );
};
