// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { onboardingText } from './onboardingText';
import { AtlasLinkButton } from '../Design/AtlasLink';
import { Button, Checkbox, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { UploadImport } from '../Accounts/Import/Upload/UploadImport';
import { LoadDemoButton } from '../Accounts/Import/Demo/LoadDemoButton';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharacterMapping } from './Setup/Mapping/CharacterMapping';
import { SourceHealth } from './Setup/SourceHealth';
import { GoalSetup } from './Presets/GoalSetup';
import { OwnAddonInstallCheck } from '../Settings/Addons/Report/OwnAddonInstallCheck';
import { getWelcomeWizardControls } from './welcomeWizard';
import './WelcomePage.css';

type Source = 'atlas' | 'alts' | 'portable' | 'demo';

const ConnectorInstructions = ({ workspace }: { workspace?: string }) => {
    const { welcome: text } = useTranslation(onboardingText);
    const format = useMessageFormat();
    return <div role='alert'><Message severity='info' live={false} text={format.parts(text.connectorInstructions, {
        discover: <code>discover</code>,
        files: <code>WTF/Account</code>,
        dryRun: <code>import --dry-run 1</code>,
        sync: <code>sync</code>,
        workspace: <code>{workspace ?? text.workspaceNotSelected}</code>,
    })} /></div>;
};

export const WelcomePage = () => {
    const { welcome: text } = useTranslation(onboardingText);
    const format = useMessageFormat();
    const steps = text.steps;
    const [params] = useSearchParams();
    const [step, setStep] = useState(0);
    const [consent, setConsent] = useState(false);
    const [source, setSource] = useState<Source>(params.get('source') === 'demo' ? 'demo' : 'atlas');
    const { selected, select, workspaces } = useSelectedWorkspace();
    const navigate = useNavigate();
    const exampleWorkspace = workspaces.find(w => w.isDemo);
    const openExample = (id: string) => { select(id); navigate(`/today?workspace=${encodeURIComponent(id)}`); };
    const workspace = selected?.id.toString();
    const { back, next, withoutConsent, completed } = getWelcomeWizardControls(step, consent, source);

    const sourceId = useId();

    return (
        <section className='welcome-page'>
            <h1 className='welcome-page__title'>{text.title}</h1>
            <ol className='welcome-page__steps'>
                {steps.map((label, index) => <li key={label} className='welcome-page__step' aria-current={index === step ? 'step' : undefined}
                    data-state={index < step ? 'done' : index === step ? 'current' : 'upcoming'}>{label}</li>)}
            </ol>
            <Surface as='section' className='welcome-page__panel'>
                <div className='welcome-page__content'>
                    <h2 className='welcome-page__step-title'>{step + 1}. {steps[step]}</h2>
                    {step === 0 && <>
                        <p>{text.localWorkspace}</p>
                        <Button variant='ghost' disabled className='welcome-page__start'>{text.connectRemote}</Button>
                        <p className='welcome-page__secondary'>{text.remotePlanned}</p>
                        <div className='welcome-page__choices'>
                            <Button onClick={() => setStep(1)}>{text.connectFolder}</Button>
                            {exampleWorkspace
                                ? <Button variant='outline' onClick={() => openExample(exampleWorkspace.id.toString())}>{text.tryExample}</Button>
                                : <LoadDemoButton onLoaded={openExample} label={text.tryExample} />}
                        </div>
                        <p className='welcome-page__secondary'>{text.tryExampleHelp}</p>
                    </>}
                    {step === 1 && <>
                        <p>{text.privacy}</p>
                        <Checkbox label={text.consent} checked={consent} onChange={checked => setConsent(checked)} />
                        <p className='welcome-page__secondary'>{text.skipNote}</p>
                    </>}
                    {step === 2 && <>
                        <div className='welcome-page__field'>
                            <label id={`${sourceId}-label`} htmlFor={sourceId}>{text.chooseSource}</label>
                            <Dropdown<string | null> id={sourceId} aria-labelledby={`${sourceId}-label`} placeholder='' value={source}
                                onChange={next => { if (next != null) setSource(next as Source); }}
                                options={[
                                    { value: 'atlas', label: text.sourceAtlas }, { value: 'alts', label: text.sourceAlts },
                                    { value: 'portable', label: text.sourcePortable }, { value: 'demo', label: text.sourceDemo },
                                ]} />
                        </div>
                        {source === 'atlas' && <>
                            <p>{text.atlasHelp}</p>
                            <OwnAddonInstallCheck workspace={selected?.id} />
                        </>}
                        {source === 'alts' && <p>{text.altsHelp}</p>}
                        {(source === 'atlas' || source === 'alts') && <ConnectorInstructions workspace={workspace} />}
                        {source === 'portable' && <p>{text.portableHelp}</p>}
                        {source === 'demo' && <p>{text.demoHelp}</p>}
                    </>}
                    {step === 3 && <>
                        {source === 'demo' ? <div className='welcome-page__start'><LoadDemoButton onLoaded={select} /></div> : <>
                            <UploadImport key={`${workspace}:${source}`} workspaceId={workspace} source={source} />
                            <h3 className='welcome-page__subtitle'>{text.unknownContext}</h3>
                            <p className='welcome-page__secondary'>{text.unknownContextHelp}</p>
                            <CharacterMapping key={workspace} workspace={selected?.id} />
                        </>}
                    </>}
                    {step === 4 && <>
                        <ul className='welcome-page__summary'>
                            <li>{format.fill(text.summaryWorkspace, { name: selected?.name ?? text.workspaceNotSelected })}</li>
                            <li>{format.fill(text.summaryPrivacy, { state: consent ? text.privacyConfirmed : text.privacyNone })}</li>
                            <li>{format.fill(text.summarySource, { source: source === 'demo' ? text.summaryDemo : source === 'portable' ? text.summaryPortable : source === 'alts' ? text.summaryAlts : text.summaryAtlas })}</li>
                            <li>{text.summaryMapping}</li>
                        </ul>
                        <SourceHealth workspace={selected?.id} />
                        <GoalSetup workspace={selected} onboarding />
                        <div role='alert'><Message severity='info' live={false} text={text.partial} /></div>
                    </>}
                </div>
            </Surface>
            <div className='welcome-page__actions'>
                <Button variant='ghost' disabled={back.disabled} onClick={() => setStep(back.to)}>{text.back}</Button>
                {next && <Button disabled={next.disabled} onClick={() => setStep(next.to)}>{next.opensChecklist ? text.viewChecklist : text.next}</Button>}
                {withoutConsent && <>
                    <Button variant='ghost' onClick={() => { setSource(withoutConsent.demo.source); setStep(withoutConsent.demo.to); }}>{text.useDemo}</Button>
                    <Button variant='ghost' onClick={() => setStep(withoutConsent.skipTo)}>{text.skipImports}</Button>
                </>}
                {/* The Components Button has no router-link root in v4.82.0; navigation stays an anchor. */}
                {completed && <AtlasLinkButton to='/today'>{text.goToToday}</AtlasLinkButton>}
                <AtlasLinkButton variant='ghost' to='/settings'>{text.settings}</AtlasLinkButton>
            </div>
        </section>
    );
};
