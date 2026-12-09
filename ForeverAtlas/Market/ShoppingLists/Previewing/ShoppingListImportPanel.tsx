import { useId, useRef } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, Surface, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { MarketOption } from '../../MarketOption';
import { PreviewShoppingLists } from './Previewing';
import { ShoppingListImportPanelViewModel } from './ShoppingListImportPanelViewModel';
import { ShoppingListReview } from './ShoppingListReview';
import { shoppingListsText } from './shoppingListsText';
import '../ShoppingLists.css';

interface Props { workspaceId: Guid; markets: readonly MarketOption[] }

export const ShoppingListImportPanel = withViewModel<ShoppingListImportPanelViewModel, Props>(ShoppingListImportPanelViewModel, ({ viewModel, props: { workspaceId, markets } }) => {
    const text = useTranslation(shoppingListsText);
    const title = useId();
    const pasteId = useId();
    const fileInput = useRef<HTMLInputElement>(null);
    const [command] = PreviewShoppingLists.use();
    const { pasted, preview } = viewModel;
    const previewInput = (input: File | string) => viewModel.previewInput(command, workspaceId, input, text.readFailed);

    return <Surface as='section' aria-labelledby={title} className='shopping-lists__panel'>
        <div className='shopping-lists__stack'>
            <h2 id={title} className='shopping-lists__title'>{text.title}</h2>
            <p className='shopping-lists__secondary'>{text.help}</p>
            <div className='shopping-lists__field'>
                <label htmlFor={pasteId}>{text.paste}</label>
                <TextArea id={pasteId} className='shopping-lists__textarea' rows={4} value={pasted} disabled={viewModel.busy}
                    onChange={value => viewModel.paste(value)} />
            </div>
            <div className='shopping-lists__actions'>
                <Button variant='outline' disabled={viewModel.busy || !pasted.trim()} onClick={() => void previewInput(pasted)}>{text.preview}</Button>
                <Button variant='outline' disabled={viewModel.busy} onClick={() => fileInput.current?.click()}>{text.chooseFile}</Button>
                <input ref={fileInput} type='file' accept='.lua' hidden disabled={viewModel.busy} onChange={event => {
                    const file = event.currentTarget.files?.[0];
                    event.currentTarget.value = '';
                    if (file) void previewInput(file);
                }} />
            </div>
            {viewModel.failed && <Message severity='error' text={text.readFailed} />}
            {preview && <ShoppingListReview workspaceId={workspaceId} markets={markets} lists={preview.lists} />}
        </div>
    </Surface>;
});
