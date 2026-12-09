import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { CommandDialog } from '@cratis/components/CommandDialog';
import { NumberField } from '@cratis/components/CommandForm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { DateOnly, type Guid } from '@cratis/fundamentals';
import { ClearLevelingTarget } from '../TargetClearing/TargetClearing';
import { SetLevelingTarget } from '../TargetSetting/TargetSetting';
import { LevelingTargetSummary, type TargetClock } from './LevelingTargetSummary';
import { TargetDateField } from './TargetDateField';
import { levelingTargetCommands, TargetEditorViewModel } from './TargetEditorViewModel';
import { levelingTargetText } from './levelingTargetText';
import type { LevelingTargetOutlook } from './useTargetOutlooks';

interface Props { workspaceId: Guid; characterId: Guid; maximumLevel: number; target?: LevelingTargetOutlook; clock: TargetClock }

const targetSnapshot = ({ level, date }: LevelingTargetOutlook['target']) => ({ level, date: DateOnly.parse(date) });

export const LevelingTargetEditor = withViewModel<TargetEditorViewModel, Props>(TargetEditorViewModel, ({ viewModel: editor, props }) => {
    const { workspaceId, characterId, maximumLevel, target, clock } = props;
    const text = useTranslation(levelingTargetText);
    const [confirm] = useConfirmationDialog(text.clear, text.confirmClear, DialogButtons.YesNo);
    const [set] = SetLevelingTarget.use();
    const [clear] = ClearLevelingTarget.use();
    const previous = target?.target;
    const commands = levelingTargetCommands(set, clear, workspaceId, characterId);
    const opening = editor.opening;
    return <section>
        {target && <LevelingTargetSummary target={target} clock={clock} />}
        <Button label={previous ? text.edit : text.add} disabled={editor.busy} onClick={() => editor.open(previous && targetSnapshot(previous))} />
        {previous && <Button label={text.clear} disabled={editor.busy} onClick={async () => {
            if (await confirm() !== DialogResult.Yes) return;
            await editor.clearTarget(targetSnapshot(previous), commands);
            if (!editor.failed) editor.offer(text.cleared, text.undo);
        }} />}
        {editor.canUndo(clock.now) && <Button label={text.undo} disabled={editor.busy} onClick={() => void editor.undo()} />}
        {editor.failed && <Message severity='error' text={text.failed} />}
        {opening && <CommandDialog<SetLevelingTarget> command={SetLevelingTarget} title={opening.level != null ? text.edit : text.add}
            initialValues={{ workspaceId, characterId, level: opening.level ?? undefined, date: opening.date?.toString() }}
            onBeforeExecute={command => editor.prepareSave(command)} okLabel={text.save} cancelLabel={text.cancel}
            onSuccess={() => { editor.saved(commands); editor.offer(text.saved, text.undo); }} onCancel={() => editor.close()}>
            <NumberField<SetLevelingTarget> title={text.level} value={command => command.level} min={1} max={maximumLevel} />
            <TargetDateField<SetLevelingTarget> title={text.date} label={text.date} value={command => command.date} required />
        </CommandDialog>}
    </section>;
});
