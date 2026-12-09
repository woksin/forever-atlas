import assert from 'node:assert/strict';
import test from 'node:test';
import { CharacterRoleFormViewModel } from '../CharacterRoleFormViewModel.ts';

const character = { workspaceId: 'w', id: 'c', roles: [1] };
const rolesCommand = execute => {
    const values = [];
    return [{ execute }, value => values.push(value), values];
};

test('a saved draft becomes the stored roles and clears', async () => {
    const form = new CharacterRoleFormViewModel();
    const [command, setValues, values] = rolesCommand(async () => ({ isSuccess: true }));
    form.toggle(character.roles, 2, true);

    await form.save(character, [command, setValues], 'failed');

    assert.deepEqual(values[0].assignedRoles, [1, 2]);
    assert.equal(form.succeeded, true);
    assert.equal(form.draft, undefined);
    assert.equal(form.busy, false);
});

for (const [name, execute, expected] of [
    ['server messages', async () => ({ isSuccess: false, validationResults: [{ message: 'No tank' }] }), ['No tank']],
    ['no messages', async () => ({ isSuccess: false, validationResults: [] }), ['failed']],
    ['a thrown failure', async () => { throw new Error('offline'); }, ['failed']],
]) {
    test(`a refused save keeps the draft and shows ${name}`, async () => {
        const form = new CharacterRoleFormViewModel();
        const [command, setValues] = rolesCommand(execute);
        form.toggle(character.roles, 2, true);

        await form.save(character, [command, setValues], 'failed');

        assert.deepEqual(form.errors, expected);
        assert.deepEqual(form.draft, [1, 2]);
        assert.equal(form.busy, false);
    });
}
