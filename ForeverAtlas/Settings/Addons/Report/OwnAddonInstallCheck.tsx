// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { defineTranslations } from '@cratis/arc/localization';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { AddonCompatibilityForWorkspace } from './Report';
import './OwnAddonInstallCheck.css';

const installText = defineTranslations('en', {
    title: 'Forever Atlas addon install check',
    noReport: 'Approve the Forever game folder in addonsInstall, then run Connector addons --send. To check locally without sending a report, run Connector doctor.',
    noIssues: 'No install problems found within the approved scan. This does not confirm the addon ran in the game.',
    age: 'Last checked: {time}. Run the scan again after making changes.',
}, {
    nb: {
        title: 'Kontroll av Forever Atlas-addon',
        noReport: 'Godkjenn Forever-spillmappen i addonsInstall og kjør Connector addons --send. For å sjekke lokalt uten å sende en rapport, kjør Connector doctor.',
        noIssues: 'Fant ingen installasjonsproblemer i de godkjente mappene. Dette bekrefter ikke at addonet kjørte i spillet.',
        age: 'Sist sjekket: {time}. Kjør sjekken på nytt etter endringer.',
    },
});

export const OwnAddonInstallCheck = ({ workspace }: { workspace?: Guid }) => {
    const text = useTranslation(installText);
    const format = useMessageFormat();
    const nb = /^(nb|no)(-|$)/i.test(format.locale ?? '');
    const [result] = AddonCompatibilityForWorkspace.when(!!workspace).use(workspace ? { workspaceId: workspace } : undefined);
    const report = result.data?.[0];
    const issues = report?.ownInstallIssues;
    if (!workspace) return null;
    return (
        <section className='own-addon-install-check'>
            <h2 className='own-addon-install-check__title'>{text.title}</h2>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={issues == null} emptyMessage={text.noReport}>
                {report && issues && <>
                    <p className='own-addon-install-check__text own-addon-install-check__text--secondary'>{format.fill(text.age, { time: format.dateTime(report.scannedAt) })}</p>
                    {issues.length === 0 ? <p className='own-addon-install-check__text'>{text.noIssues}</p> :
                        <div role='alert'>
                            <Message severity='warn' live={false}>
                                <ul className='own-addon-install-check__issues'>
                                    {issues.map(issue => <li key={issue.code}>{nb ? issue.nb : issue.en}</li>)}
                                </ul>
                            </Message>
                        </div>}
                </>}
            </QueryState>
        </section>
    );
};
