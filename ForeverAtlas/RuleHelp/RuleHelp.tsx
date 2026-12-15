// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Menu } from '@cratis/components/Menu';
import { AtlasLink } from '../Design/AtlasLink';
import { Timeline } from '../Content/Timeline/Listing/Listing';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { type RuleId } from './ruleCatalog';
import { resolveRuleHelp } from './resolveRuleHelp';
import { ruleHelpText } from './ruleHelpText';
import './RuleHelp.css';

/** A small "?" button that opens a card with what Atlas assumes about a game rule and whether a verified fact backs it. */
export const RuleHelp = ({ rule }: { rule: RuleId }) => {
    const text = useTranslation(ruleHelpText);
    const format = useMessageFormat();
    const [facts] = Timeline.use();
    const entry = text.rules[rule];
    const status = resolveRuleHelp(rule, facts.data);
    return (
        <Menu
            role='dialog'
            label={entry.name}
            trigger={(props, open) => (
                <Button
                    {...props}
                    variant='outline'
                    size='small'
                    className='rule-help__trigger'
                    aria-label={text.helpLabel.replace('{rule}', entry.name)}
                    aria-expanded={open}
                    onClick={event => { event.stopPropagation(); props.onClick(event); }}
                    label='?'
                />
            )}
        >
            {close => (
                <div className='rule-help__panel'>
                    <h3 className='rule-help__name'>{entry.name}</h3>
                    <p className='rule-help__text'>{entry.assumes}</p>
                    {status.verified
                        ? <p className='rule-help__status'>{text.checked.replace('{date}', format.instant(status.checkedAt))} {text.build}</p>
                        : <p className='rule-help__status'>{text.unverified}</p>}
                    <AtlasLink to='/content' onClick={() => close(false)}>{text.openFacts}</AtlasLink>
                </div>
            )}
        </Menu>
    );
};
