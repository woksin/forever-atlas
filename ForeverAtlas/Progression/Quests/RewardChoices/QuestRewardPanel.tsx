import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Accordion, AccordionDetails, AccordionSummary, List, ListItem, ListItemText, Typography } from '@mui/material';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { QuestRewardValuesInWorkspace } from './QuestRewardQuery';
import { questRewardText } from './questRewardText';

export const QuestRewardPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = QuestRewardValuesInWorkspace.use({ workspaceId });
    const text = useTranslation(questRewardText);
    const format = useMessageFormat();
    const money = (value: number) => formatCopper(value, format.locale);
    const age = (at: Date) => formatRelative(at, undefined, format.locale);
    const dated = (value: number, at: Date) => format.fill(text.priceAge, { value: money(value), age: age(at) });
    return <section>
        <Typography variant='h6'>{text.title}</Typography>
        <Typography variant='body2'>{text.caveat}</Typography>
        <QueryState {...query} isEmpty={!query.data.length} emptyMessage={text.empty}>
            {query.data.map(alt => <Accordion key={alt.characterId.toString()}>
                <AccordionSummary>{alt.characterName}</AccordionSummary>
                <AccordionDetails>
                    {alt.offers.map(offer => <div key={offer.id}>
                        <Typography variant='subtitle2'>{format.fill(text.offer, { quest: offer.questTitle, age: age(offer.at) })}</Typography>
                        <List dense>
                            {offer.choices.map(({ choice, vendorCopper, market, disenchant }) => <ListItem key={choice.index}>
                                <ListItemText primary={format.fill(text.choice, {
                                    index: choice.index,
                                    item: choice.itemId == null ? text.unknownItem : format.fill(text.item, { id: choice.itemId }),
                                    count: choice.quantity ?? text.unknown,
                                })} secondary={[
                                    format.fill(text.vendor, { value: vendorCopper == null ? text.unknown : dated(vendorCopper, offer.at) }),
                                    format.fill(text.market, { value: market ? dated(market.copper, market.evidenceAt) : text.unknown }),
                                    format.fill(text.disenchant, { value: disenchant?.receiptAt ? format.fill(text.disenchantAge, {
                                        value: money(disenchant.copper), receipt: age(disenchant.receiptAt), price: age(disenchant.evidenceAt),
                                    }) : text.unknown }),
                                ].join(' · ')} />
                            </ListItem>)}
                        </List>
                    </div>)}
                </AccordionDetails>
            </Accordion>)}
        </QueryState>
    </section>;
};
