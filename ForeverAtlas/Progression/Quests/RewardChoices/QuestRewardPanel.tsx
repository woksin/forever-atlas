import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { QuestRewardValuesInWorkspace } from './QuestRewardValues';
import { questRewardText } from './questRewardText';
import './QuestRewardPanel.css';

export const QuestRewardPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = QuestRewardValuesInWorkspace.use({ workspaceId });
    const text = useTranslation(questRewardText);
    const format = useMessageFormat();
    const money = (value: number) => formatCopper(value, format.locale);
    const age = (at: Date) => formatRelative(at, undefined, format.locale);
    const dated = (value: number, at: Date) => format.fill(text.priceAge, { value: money(value), age: age(at) });
    return <section>
        <h6 className='quest-reward__title'>{text.title}</h6>
        <p className='quest-reward__text'>{text.caveat}</p>
        <QueryState {...query} hasData={query.hasData} isEmpty={!query.data.length} emptyMessage={text.empty}>
            {query.data.map(alt => <details key={alt.characterId.toString()} className='quest-reward__alt'>
                <summary>{alt.characterName}</summary>
                <div className='quest-reward__alt-body'>
                    {alt.offers.map(offer => <div key={offer.id}>
                        <h6 className='quest-reward__offer-title'>{format.fill(text.offer, { quest: offer.questTitle, age: age(offer.at) })}</h6>
                        <ul className='quest-reward__choices'>
                            {offer.choices.map(({ choice, vendorCopper, market, disenchant }) => <li key={choice.index} className='quest-reward__choice'>
                                <div>{format.fill(text.choice, {
                                    index: choice.index,
                                    item: choice.itemId == null ? text.unknownItem : format.fill(text.item, { id: choice.itemId }),
                                    count: choice.quantity ?? text.unknown,
                                })}</div>
                                <div className='quest-reward__choice-detail'>{[
                                    format.fill(text.vendor, { value: vendorCopper == null ? text.unknown : dated(vendorCopper, offer.at) }),
                                    format.fill(text.market, { value: market ? dated(market.copper, market.evidenceAt) : text.unknown }),
                                    format.fill(text.disenchant, { value: disenchant?.receiptAt ? format.fill(text.disenchantAge, {
                                        value: money(disenchant.copper), receipt: age(disenchant.receiptAt), price: age(disenchant.evidenceAt),
                                    }) : text.unknown }),
                                ].join(' · ')}</div>
                            </li>)}
                        </ul>
                    </div>)}
                </div>
            </details>)}
        </QueryState>
    </section>;
};
