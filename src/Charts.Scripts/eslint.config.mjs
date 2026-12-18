import parser from '@typescript-eslint/parser';
import plugin from '@typescript-eslint/eslint-plugin';

export default [
    { ignores: ['dist/**'] },
    {
        files: ['**/*.ts'],
        languageOptions: {
            parser,
            ecmaVersion: 'latest',
            sourceType: 'module',
        },
        plugins: {
            '@typescript-eslint': plugin,
        },
    },
];
