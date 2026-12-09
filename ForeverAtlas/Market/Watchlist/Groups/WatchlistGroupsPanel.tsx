import { useId, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { QueryState } from '../../../Design/QueryState';
import { itemName, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { WatchlistGroupSummariesInMarket } from '../GroupOverview/GroupOverview';
import { WatchlistGroupEvidence } from '../GroupOverview/WatchlistGroupEvidence';
import { WatchlistSuggestions } from '../GroupSuggestions/WatchlistSuggestions';
import { WatchlistInMarket } from '../Listing/Listing';
import { OrganizeWatchlistItem } from '../OrganizingItem/OrganizingItem';
import { OrganizeWatchlistItemForm } from '../OrganizingItem/OrganizeWatchlistItemForm';
import { SetWatchlistGroup } from '../SettingGroup/SettingGroup';
import { groupsText } from './groupsText';
import { WatchlistGroupsPanelViewModel } from './WatchlistGroupsPanelViewModel';
import '../Watchlist.css';

interface Scope { workspaceId: Guid; marketKey: string }

export const WatchlistGroupsPanel = withViewModel<WatchlistGroupsPanelViewModel, Scope>(WatchlistGroupsPanelViewModel, ({ viewModel, props: scope }) => {
    const { workspaceId } = scope;
    const text = useTranslation(groupsText);
    const format = useMessageFormat();
    const title = useId();
    const names = useItemNames(workspaceId);
    const [summary] = WatchlistGroupSummariesInMarket.use(scope);
    const [watched] = WatchlistInMarket.use(scope);
    const [confirm] = useConfirmationDialog();
    const [setGroup, groupValues] = SetWatchlistGroup.use();
    const [organize, itemValues] = OrganizeWatchlistItem.use();
    const commands = { setGroup, groupValues, organize, itemValues };
    const { groupId, itemId, busy } = viewModel;
    const result = viewModel.feedback;
    const group = summary.data.find(row => row.id.toString() === groupId);
    const item = watched.data.find(row => row.itemId.toString() === itemId);
    const name = viewModel.draft ?? group?.name ?? '';
    const members = group ? watched.data.filter(row => row.organization?.groupIds.some(id => id.toString() === groupId)) : [];
    const canSave = !busy && !!name.trim() && name.trim() !== group?.name && (!!group || summary.data.length < 32);

    const saveGroup = (event: FormEvent) => {
        event.preventDefault();
        if (!canSave) return;
        return viewModel.saveGroup(workspaceId, group?.id, name.trim(), commands, text.failed);
    };

    const deleteGroup = () => group && viewModel.deleteGroup(workspaceId, group.id,
        async () => await confirm(text.remove, format.fill(text.deleteQuestion, { name: group.name }), DialogButtons.YesNo) === DialogResult.Yes,
        commands, text.failed);

    const organizeItem = (id: number, groupIds: Guid[], tags: string[], confirmSuggestion: boolean) =>
        viewModel.organizeItem(scope, id, groupIds, tags, confirmSuggestion, commands, text.failed);

    const memberOptions = members.map(row => ({ value: row.itemId.toString(), label: [itemName(row.itemId, names), ...(row.organization?.tags ?? [])].join(' · ') }));
    const watchedOptions = watched.data.map(row => ({ value: row.itemId.toString(), label: itemName(row.itemId, names) }));

    return <section aria-labelledby={title} className='watchlist-panel-box'>
        <h2 id={title} className='watchlist-title'>{text.title}</h2>
        <p className='watchlist-note'>{text.explanation}</p>
        {!!result.errors.length && <div role='alert'><Message severity='error' text={text.failed} live={false} /></div>}
        {result.succeeded && <div role='alert'><Message severity='success' text={text.saved} live={false} /></div>}
        <QueryState {...summary} hasData={summary.hasData}>
            <form className='watchlist-form__fields watchlist-form__fields--wrap' onSubmit={saveGroup}>
                <LabeledDropdown label={text.chooseGroup} value={group?.id.toString() ?? ''} disabled={busy} width='200px'
                    onChange={value => viewModel.selectGroup(value)}
                    options={[{ value: '', label: text.create }, ...summary.data.map(row => ({ value: row.id.toString(), label: row.name }))]} />
                <LabeledTextInput label={text.groupName} value={name} disabled={busy} onChange={value => viewModel.setDraft(value)} help={text.groupLimits} maxLength={48} />
                <Button type='submit' disabled={!canSave}>{group ? text.rename : text.create}</Button>
                {group && <Button variant='outline' tone='critical' onClick={() => void deleteGroup()} disabled={busy}>{text.remove}</Button>}
            </form>
            {group && <WatchlistGroupEvidence group={group} />}
            <QueryState {...watched} hasData={watched.hasData}>
                {group && members.length > 0 && <LabeledDropdown label={format.fill(text.members, { group: group.name })}
                    value={members.some(row => row.itemId.toString() === itemId) ? itemId : ''} disabled={busy}
                    onChange={value => viewModel.selectItem(value)} options={[{ value: '', label: text.watchedItem, disabled: true }, ...memberOptions]} />}
                {watched.data.length > 0 && <div className='watchlist-stack'>
                    <h3 className='watchlist-subtitle'>{text.organize}</h3>
                    <LabeledDropdown label={text.watchedItem} value={item?.itemId.toString() ?? ''} disabled={busy}
                        onChange={value => viewModel.selectItem(value)} options={[{ value: '', label: text.watchedItem, disabled: true }, ...watchedOptions]} />
                    {item && <OrganizeWatchlistItemForm key={`${item.itemId}:${JSON.stringify(item.organization)}`} item={item}
                        groups={summary.data} busy={busy} onSave={(ids, tags) => organizeItem(item.itemId, ids, tags, false)} />}
                </div>}
                {group && <WatchlistSuggestions key={group.id.toString()} scope={scope} group={group} watched={watched.data} names={names}
                    busy={busy} onAdd={id => organizeItem(id, [group.id], [], true)} />}
            </QueryState>
        </QueryState>
    </section>;
});
