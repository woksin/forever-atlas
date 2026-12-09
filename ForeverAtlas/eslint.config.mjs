import cratis from '@cratis/eslint-config';
import arc from '@cratis/eslint-plugin-arc';
import components from '@cratis/eslint-plugin-components';

export default [
    // Global ignore (a config object holding only `ignores`): generated AI tooling is not application source.
    { ignores: ['.cratis/**'] },
    ...cratis.configs.consumer,
    ...arc.configs.recommended,
    ...components.configs.recommended,
    // D8: Cratis Components renders the UI; MUI is the theme/adapter bootstrap only.
    {
        files: ['**/*.{ts,tsx}'],
        rules: {
            'no-restricted-imports': ['error', {
                patterns: [{
                    group: ['@mui/*', '@mui/*/**'],
                    message: 'Use Cratis Components (or Design/AtlasLink, Design/useMediaQuery, Design/useUndoToast). MUI is allowed only in the theme/adapter bootstrap.',
                }],
            }],
        },
    },
    {
        files: ['Design/AtlasThemeProvider.tsx', 'Design/theme.ts', '.frontend/main.tsx'],
        rules: { 'no-restricted-imports': 'off' },
    },
];
