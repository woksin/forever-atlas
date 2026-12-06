import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { CommandDialog } from '@cratis/components/CommandDialog';
import { NumberField } from '@cratis/components/CommandForm';
import { Button, DatePickerInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { ClearLevelingTarget } from '../TargetClearing/TargetClearing';
import { SetLevelingTarget } from '../TargetSetting/TargetSetting';
import { LevelingTargetSummary, type TargetClock } from './LevelingTargetSummary';
import { TargetEditorViewModel } from './TargetEditorViewModel';
import { levelingTargetText } from './levelingTargetText';
import type { LevelingTargetOutlook } from './useTargetOutlooks';

interface Props { workspaceId: Guid; characterId: Guid; maximumLevel: number; target?: LevelingTargetOutlook; clock: TargetClock }

export const LevelingTargetEditor = withViewModel<TargetEditorViewModel, Props>(TargetEditorViewModel, ({ viewModel: editor, props }) => {
    const { workspaceId, characterId, maximumLevel, target, clock } = props;
    const text = useTranslation(levelingTargetText);
    const [confirm] = useConfirmationDialog(text.clear, text.confirmClear, DialogButtons.YesNo);
    const [set, setValues] = SetLevelingTarget.use();
    const [clear, clearValues] = ClearLevelingTarget.use();
    const previous = target?.target;
    const remove = async () => { clearValues({ workspaceId, characterId }); return (await clear.execute()).isSuccess; };
    const restore = !previous ? remove : editor.canRestore(previous.date, clock.now) ? async () => {
        setValues({ workspaceId, characterId, level: previous.level, date: previous.date });
        return (await set.execute()).isSuccess;
    } : undefined;
    return <section>
        {target && <LevelingTargetSummary target={target} clock={clock} />}
        <Button label={previous ? text.edit : text.add} disabled={editor.busy} onClick={() => editor.open(previous?.date)} />
        {previous && <Button label={text.clear} disabled={editor.busy} onClick={async () => {
            if (await confirm() === DialogResult.Yes) await editor.run(remove, restore);
        }} />}
        {editor.inverse && <Button label={text.undo} disabled={editor.busy} onClick={() => editor.inverse && void editor.run(editor.inverse)} />}
        {editor.failed && <Message severity='error' text={text.failed} />}
        {editor.editing && <CommandDialog<SetLevelingTarget> command={SetLevelingTarget} title={previous ? text.edit : text.add}
            initialValues={{ workspaceId, characterId, level: previous?.level }} currentValues={{ date: editor.date }}
            confirmBeforeExecute={() => !!editor.date} okLabel={text.save} cancelLabel={text.cancel}
            onSuccess={() => editor.succeeded(restore)} onCancel={() => editor.close()}>
            <NumberField<SetLevelingTarget> title={text.level} value={command => command.level} min={1} max={maximumLevel} />
            <label>{text.date}<DatePickerInput aria-label={text.date} value={editor.date?.toDate() ?? null} onChange={date => editor.selectDate(date)} /></label>
        </CommandDialog>}
    </section>;
});
