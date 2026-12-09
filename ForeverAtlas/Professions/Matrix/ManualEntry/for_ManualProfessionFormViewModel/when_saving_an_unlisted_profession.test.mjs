import assert from 'node:assert/strict';
import test from 'node:test';
import { ManualProfessionFormViewModel } from '../ManualProfessionFormViewModel.ts';

const characterId = { toString: () => 'c1' };

const draft = (skill, maxSkill) => {
    const form = new ManualProfessionFormViewModel();
    form.handleProps({ characters: [{ characterId, characterName: 'Aria' }] });
    form.characterId = 'c1';
    form.professionKey = '  Not-In-The-List ';
    form.skill = skill;
    form.maxSkill = maxSkill;
    return form;
};

test('a profession that is not in the list is recorded, trimmed and lower-cased', async () => {
    const command = { execute: async () => ({ isSuccess: true }) };
    const form = draft('150', '');

    assert.equal(form.isValid, true);
    await form.save(command, 'failed');

    assert.equal(command.professionKey, 'not-in-the-list');
    assert.equal(command.skill, 150);
});

for (const [name, skill, maxSkill] of [['a skill typed but not yet committed is valid at once', '75', ''], ['a maximum below the skill is invalid', '75', '50']]) {
    test(name, () => assert.equal(draft(skill, maxSkill).isValid, maxSkill === ''));
}
