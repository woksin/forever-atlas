// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { DemoChip, Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { specializationsText } from '../specializationsText';
import { SourcesForRecipe } from './Sources';
import '../../professionsLayout.css';

const SourceList = ({ workspaceId, professionKey, recipeId }: { workspaceId: Guid; professionKey: string; recipeId: number }) => {
    const { sources: text } = useTranslation(specializationsText);
    const format = useMessageFormat();
    const [result] = SourcesForRecipe.use({ workspaceId, professionKey, recipeId });
    const findings = result.isReady && result.hasData ? result.data?.[0] : undefined;
    const status = (state?: string) => state === 'available' ? text.available
        : state === 'unavailable' ? text.unavailable : state === 'known' ? text.known : text.unknownStatus;

    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            <div className='professions-stack'>
                <p className='professions-text professions-text--body professions-text--secondary'>{text.caveat}</p>
                <h6 className='professions-subheading'>{text.trainer}</h6>
                {findings?.trainers.length ? (
                    <ul className='professions-list'>
                        {findings.trainers.map(lead => (
                            <li key={JSON.stringify([lead.trainer, lead.service.rank, lead.isDemo])}>
                                <p className='professions-text professions-text--body'>
                                    {lead.trainer} · {lead.service.name}{lead.service.rank && ` · ${lead.service.rank}`} · {status(lead.service.state)}
                                    {' · '}<Money copper={lead.service.costCopper} unknown={text.unknownPrice} /> {lead.isDemo && <DemoChip />}
                                </p>
                                <span className='professions-text professions-text--caption professions-text--secondary'>{format.fill(text.provenance, { observer: lead.observer, date: format.dateTime(lead.observedAt) })}</span>
                            </li>
                        ))}
                    </ul>
                ) : <p className='professions-text professions-text--body'>{text.noTrainer}</p>}
                <h6 className='professions-subheading'>{text.merchant}</h6>
                {findings?.merchants.length ? (
                    <ul className='professions-list'>
                        {findings.merchants.map(lead => (
                            <li key={JSON.stringify([lead.vendor, lead.zone, lead.item.itemId, lead.isDemo])}>
                                <p className='professions-text professions-text--body'>
                                    {lead.vendor} · {lead.zone} · {lead.item.name ?? format.fill(text.item, { id: lead.item.itemId })}
                                    {' · '}{lead.item.hasExtendedCost ? text.extendedCost : <Money copper={lead.item.priceCopper} />}
                                    {' · '}{lead.item.bundleQuantity ? format.fill(text.bundle, { count: lead.item.bundleQuantity }) : text.unknownBundle}
                                    {' · '}{lead.item.stock != null ? format.fill(text.stock, { count: lead.item.stock }) : text.unknownStock} {lead.isDemo && <DemoChip />}
                                </p>
                                <span className='professions-text professions-text--caption professions-text--secondary'>{format.fill(text.provenance, { observer: lead.observer, date: format.dateTime(lead.observedAt) })}</span>
                            </li>
                        ))}
                    </ul>
                ) : <p className='professions-text professions-text--body'>{text.noMerchant}</p>}
            </div>
        </QueryState>
    );
};

export const RecipeSources = ({ workspaceId, professionKey, recipeId, observed }: { workspaceId: Guid; professionKey: string; recipeId: number; observed: boolean }) => {
    const { sources: text } = useTranslation(specializationsText);
    return observed ? <SourceList workspaceId={workspaceId} professionKey={professionKey} recipeId={recipeId} />
        : <p className='professions-text professions-text--body'>{text.noTrainer} {text.noMerchant}</p>;
};
