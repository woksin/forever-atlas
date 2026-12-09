import { useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { RunBlizzardProbe } from './Probing/Probing';
import { BlizzardSettingsViewModel } from './BlizzardSettingsViewModel';
import { Check } from './Profile/profileApi';
import { blizzardText } from './blizzardText';
import './BlizzardSettings.css';

export const BlizzardSettings = withViewModel<BlizzardSettingsViewModel, { workspace?: string }>(BlizzardSettingsViewModel, ({ viewModel: blizzard, props: { workspace } }) => {
    const text = useTranslation(blizzardText);
    const format = useMessageFormat();
    const [runProbe] = RunBlizzardProbe.use();
    const [confirm] = useConfirmationDialog();
    const { status, reading, busy, failure } = blizzard;
    const callbackFailed = new URLSearchParams(window.location.search).get('blizzard') === 'failed';
    useEffect(() => blizzard.watch(workspace), [blizzard, workspace]);

    const start = () => blizzard.start(workspace, async () => await confirm(text.link, text.consent, DialogButtons.YesNo) === DialogResult.Yes);
    const result = ({ statusClass, answered, checkedAt }: Check) => [
        answered === null ? text.notChecked : answered ? text.answered : text.noAnswer,
        checkedAt ? (statusClass ? `HTTP ${statusClass}xx` : text.noResponse) : null,
        checkedAt ? format.instant(checkedAt) : null,
    ].filter(Boolean).join(' · ');

    const secondary = 'blizzard-settings__text blizzard-settings__text--secondary';
    const rows = <T,>(items: T[], key: (item: T) => string, primary: (item: T) => string, detail: (item: T) => string) =>
        <ul className='blizzard-settings__list'>
            {items.map(item => <li key={key(item)}>
                <span>{primary(item)}</span>
                <span className='blizzard-settings__detail'>{detail(item)}</span>
            </li>)}
        </ul>;

    return <div className='blizzard-settings' aria-busy={busy}>
        {failure && <div role='alert'>
            <Message severity='warn' live={false}>
                <span className='blizzard-settings__alert'>
                    {text.failed}
                    <Button variant='ghost' disabled={busy} onClick={() => void blizzard.reload(workspace)}>{text.retry}</Button>
                </span>
            </Message>
        </div>}
        {callbackFailed && <div role='alert'><Message severity='info' text={text.linkFailed} live={false} /></div>}
        {!status && busy && <p className='blizzard-settings__text' role='status'>{text.loading}</p>}
        {status && <>
            <h3 className='blizzard-settings__heading'>{text.probe}</h3>
            <p className={secondary}>{text.probeDetails}</p>
            {status.probeEnabled ? <>
                {!status.probe.length ? <p className='blizzard-settings__text'>{text.unverified}</p> : rows(status.probe,
                    row => `${row.endpoint}:${row.namespace ?? ''}`, row => [row.endpoint, row.namespace].filter(Boolean).join(' · '), result)}
                <Button variant='outline' disabled={busy} onClick={() => void blizzard.probe(workspace, runProbe)}>{text.run}</Button>
            </> : <p className='blizzard-settings__text'>{text.off} {text.unverified}</p>}
            {!workspace && status.probeEnabled && <p className='blizzard-settings__text'>{text.selectWorkspace}</p>}
            {workspace && (status.probeEnabled || status.hasLink) && <>
                <h3 className='blizzard-settings__heading'>{text.profile}</h3>
                <p className='blizzard-settings__text'>{status.canReadProfile ? text.linked : status.hasLink ? text.expired : text.unlinked}</p>
                {status.profileEnabled
                    ? <Button variant='outline' disabled={busy} onClick={() => void start()}>{text.link}</Button>
                    : <p className={secondary}>{text.profileUnavailable}</p>}
                {status.hasLink && <Button variant='ghost' disabled={busy} onClick={() => void blizzard.unlink(workspace)}>{text.unlink}</Button>}
                {status.canReadProfile && <Button variant='ghost' disabled={busy} onClick={() => void blizzard.readProfile(workspace)}>{text.read}</Button>}
                {!reading && <p className={secondary}>{text.scopeDetails}</p>}
                {reading && <div className='blizzard-settings__reading' role='status'>
                    <p className='blizzard-settings__text'>{reading.namespace} · {reading.scope} · {result(reading)}</p>
                    {reading.answered && (reading.suggestions.length ? <>
                        <p className={secondary}>{text.suggestionDetails}</p>
                        {rows(reading.suggestions, item => item.characterId.toString(), item => item.name,
                            item => `${format.fill(text.level, { level: item.level })} · ${item.source} · ${format.instant(item.observedAt)}`)}
                    </> : <p className='blizzard-settings__text'>{text.noSuggestions}</p>)}
                </div>}
            </>}
        </>}
    </div>;
});
