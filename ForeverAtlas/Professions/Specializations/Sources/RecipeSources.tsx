// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Stack, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { DemoChip, Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { specializationsText } from '../specializationsText';
import { SourcesForRecipe } from './Sources';

const SourceList = ({ workspaceId, professionKey, recipeId }: { workspaceId: Guid; professionKey: string; recipeId: number }) => {
    const { sources: text } = useTranslation(specializationsText);
    const format = useMessageFormat();
    const [result] = SourcesForRecipe.use({ workspaceId, professionKey, recipeId });
    const findings = result.hasData ? result.data?.[0] : undefined;
    const status = (state?: string) => state === 'available' ? text.available
        : state === 'unavailable' ? text.unavailable : state === 'known' ? text.known : text.unknownStatus;

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            <Stack spacing={1}>
                <Typography variant='body2' color='text.secondary'>{text.caveat}</Typography>
                <Typography variant='subtitle2'>{text.trainer}</Typography>
                {findings?.trainers.length ? (
                    <Box component='ul' sx={{ mt: 0, pl: 2 }}>
                        {findings.trainers.map(lead => (
                            <li key={JSON.stringify([lead.trainer, lead.service.rank, lead.isDemo])}>
                                <Typography variant='body2'>
                                    {lead.trainer} · {lead.service.name}{lead.service.rank && ` · ${lead.service.rank}`} · {status(lead.service.state)}
                                    {' · '}<Money copper={lead.service.costCopper} unknown={text.unknownPrice} /> {lead.isDemo && <DemoChip />}
                                </Typography>
                                <Typography variant='caption' color='text.secondary'>{format.fill(text.provenance, { observer: lead.observer, date: format.dateTime(lead.observedAt) })}</Typography>
                            </li>
                        ))}
                    </Box>
                ) : <Typography variant='body2'>{text.noTrainer}</Typography>}
                <Typography variant='subtitle2'>{text.merchant}</Typography>
                {findings?.merchants.length ? (
                    <Box component='ul' sx={{ mt: 0, pl: 2 }}>
                        {findings.merchants.map(lead => (
                            <li key={JSON.stringify([lead.vendor, lead.zone, lead.item.itemId, lead.isDemo])}>
                                <Typography variant='body2'>
                                    {lead.vendor} · {lead.zone} · {lead.item.name ?? format.fill(text.item, { id: lead.item.itemId })}
                                    {' · '}{lead.item.hasExtendedCost ? text.extendedCost : <Money copper={lead.item.priceCopper} />}
                                    {' · '}{lead.item.bundleQuantity ? format.fill(text.bundle, { count: lead.item.bundleQuantity }) : text.unknownBundle}
                                    {' · '}{lead.item.stock != null ? format.fill(text.stock, { count: lead.item.stock }) : text.unknownStock} {lead.isDemo && <DemoChip />}
                                </Typography>
                                <Typography variant='caption' color='text.secondary'>{format.fill(text.provenance, { observer: lead.observer, date: format.dateTime(lead.observedAt) })}</Typography>
                            </li>
                        ))}
                    </Box>
                ) : <Typography variant='body2'>{text.noMerchant}</Typography>}
            </Stack>
        </QueryState>
    );
};

export const RecipeSources = ({ workspaceId, professionKey, recipeId, observed }: { workspaceId: Guid; professionKey: string; recipeId: number; observed: boolean }) => {
    const { sources: text } = useTranslation(specializationsText);
    return observed ? <SourceList workspaceId={workspaceId} professionKey={professionKey} recipeId={recipeId} />
        : <Typography variant='body2'>{text.noTrainer} {text.noMerchant}</Typography>;
};
