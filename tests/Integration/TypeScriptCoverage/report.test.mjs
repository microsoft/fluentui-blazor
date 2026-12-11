import assert from 'node:assert/strict';
import { mkdtemp, mkdir, writeFile, rm } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { test } from 'node:test';
import { transform } from 'esbuild';
import { generateReport } from './report.mjs';

async function createFixture(context) {
    const rootDirectory = await mkdtemp(path.join(os.tmpdir(), 'fluentui-ts-coverage-'));
    context.after(() => rm(rootDirectory, { recursive: true, force: true }));
    const resultsDirectory = path.join(rootDirectory, 'results');
    await mkdir(path.join(resultsDirectory, 'raw'), { recursive: true });

    const sources = {
        'Core.Scripts/src/entry.ts': 'export const core: number = 1;',
        'Core/Components/unused.razor.ts': 'export const unusedCore: number = 2;',
        'Charts.Scripts/src/unused.ts': 'export const unusedChart: number = 3;',
        'Charts/wwwroot/js/bridge.ts': 'export const chart: number = 4;',
        'Core.Scripts/src/BuildConstants.ts': "export const BUILD_MODE = 'Debug';",
        'Core.Scripts/src/types.d.ts': 'declare const name: string;',
        'Charts.Scripts/src/types.ts': 'export interface Options { value: number; }'
    };
    for (const [filename, source] of Object.entries(sources)) {
        const absoluteFilename = path.join(rootDirectory, 'src', filename);
        await mkdir(path.dirname(absoluteFilename), { recursive: true });
        await writeFile(absoluteFilename, source);
    }

    async function createEntry(filename, asset, mapDirectory) {
        const compiled = await transform(sources[filename], {
            loader: 'ts',
            sourcefile: path.join(rootDirectory, 'src', filename),
            sourcemap: 'external',
            sourcesContent: true,
            format: 'esm'
        });
        const mapFilename = `${path.basename(asset)}.map`;
        const directory = path.join(rootDirectory, 'src', mapDirectory);
        await mkdir(directory, { recursive: true });
        const sourceMap = JSON.parse(compiled.map);
        sourceMap.sources.push(path.join(rootDirectory, 'node_modules', 'missing', 'dependency.ts'));
        sourceMap.sourcesContent.push(null);
        await writeFile(path.join(directory, mapFilename), JSON.stringify(sourceMap));
        const source = `${compiled.code}\n//# sourceMappingURL=${mapFilename}\n`;
        return {
            url: `http://127.0.0.1:1234/_content/${asset}`,
            source,
            functions: [{
                functionName: '',
                isBlockCoverage: true,
                ranges: [{ startOffset: 0, endOffset: source.length, count: 1 }]
            }]
        };
    }

    const core = await createEntry('Core.Scripts/src/entry.ts',
        'Microsoft.FluentUI.AspNetCore.Components/Microsoft.FluentUI.AspNetCore.Components.lib.module.js',
        'Core.Scripts/dist');
    const chart = await createEntry('Charts/wwwroot/js/bridge.ts',
        'Microsoft.FluentUI.AspNetCore.Components.Charts/js/bridge.js', 'Charts/wwwroot/js');
    return { rootDirectory, resultsDirectory, core, chart };
}

test('maps bundled and collocated scripts, merges runs and includes all untested sources', async (context) => {
    const fixture = await createFixture(context);
    await writeFile(path.join(fixture.resultsDirectory, 'raw', 'first.json'),
        JSON.stringify([fixture.core, fixture.chart]));
    await writeFile(path.join(fixture.resultsDirectory, 'raw', 'second.json'),
        JSON.stringify([fixture.core]));

    const results = await generateReport(fixture.rootDirectory, fixture.resultsDirectory);
    const files = new Map(results.files.map((file) => [file.sourcePath, file]));

    assert.deepEqual([...files.keys()].sort(), [
        'src/Charts.Scripts/src/unused.ts',
        'src/Charts/wwwroot/js/bridge.ts',
        'src/Core.Scripts/src/entry.ts',
        'src/Core/Components/unused.razor.ts'
    ]);
    assert.ok(files.get('src/Core.Scripts/src/entry.ts').summary.lines.covered > 0);
    assert.ok(files.get('src/Charts/wwwroot/js/bridge.ts').summary.lines.covered > 0);
    assert.equal(files.get('src/Core/Components/unused.razor.ts').summary.lines.covered, 0);
    assert.equal(files.get('src/Charts.Scripts/src/unused.ts').summary.lines.covered, 0);
});

test('rejects collected JavaScript without a source map', async (context) => {
    const fixture = await createFixture(context);
    fixture.core.source = 'console.log("missing map");';
    await writeFile(path.join(fixture.resultsDirectory, 'raw', 'first.json'), JSON.stringify([fixture.core]));

    await assert.rejects(generateReport(fixture.rootDirectory, fixture.resultsDirectory),
        /Missing external source map/);
});

test('rejects an empty collection instead of reporting successful zero coverage', async (context) => {
    const fixture = await createFixture(context);

    await assert.rejects(generateReport(fixture.rootDirectory, fixture.resultsDirectory),
        /No Chromium coverage was collected/);
});
