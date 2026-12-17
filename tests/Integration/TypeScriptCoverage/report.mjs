import { readdir, readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { transform } from 'esbuild';
import { MCR } from 'monocart-coverage-reports';

const sourceDirectories = ['Core.Scripts', 'Core', 'Charts.Scripts', 'Charts'];
const ignoredDirectories = new Set(['node_modules', 'bin', 'obj', 'dist']);
const normalize = (filename) => filename.split(path.sep).join('/');

async function findSources(directory) {
    const sources = [];
    for (const entry of await readdir(directory, { withFileTypes: true })) {
        const filename = path.join(directory, entry.name);
        if (entry.isDirectory() && !ignoredDirectories.has(entry.name)) {
            sources.push(...await findSources(filename));
        } else if (entry.isFile() && entry.name.endsWith('.ts') &&
            !entry.name.endsWith('.d.ts') && entry.name !== 'BuildConstants.ts') {
            sources.push(filename);
        }
    }
    return sources;
}

async function compileSource(filename) {
    const compiled = await transform(await readFile(filename, 'utf8'), {
        loader: 'ts',
        sourcefile: filename,
        sourcemap: 'external',
        sourcesContent: true,
        format: 'esm',
        target: 'es2022'
    });
    return {
        code: compiled.code,
        sourceMap: { ...JSON.parse(compiled.map), sources: [pathToFileURL(filename).href] }
    };
}

async function attachSourceMap(entry, rootDirectory, sources) {
    const pathname = decodeURIComponent(new URL(entry.url).pathname);
    const packageName = pathname.includes('/Microsoft.FluentUI.AspNetCore.Components.Charts/')
        ? 'Charts' : 'Core';
    const asset = pathname.split(`/_content/Microsoft.FluentUI.AspNetCore.Components${packageName === 'Charts' ? '.Charts' : ''}/`)[1];
    if (!asset) {
        throw new Error(`Unexpected script URL: ${entry.url}`);
    }

    const references = [...entry.source.matchAll(/\/\/[#@]\s*sourceMappingURL=(\S+)/g)];
    const reference = references.at(-1)?.[1];
    if (!reference || !reference.endsWith('.map')) {
        throw new Error(`Missing external source map for ${entry.url}. Run the coverage script to rebuild with source maps.`);
    }

    const scriptDirectory = reference.endsWith('.lib.module.js.map')
        ? path.join(rootDirectory, 'src', `${packageName}.Scripts`, 'dist')
        : path.dirname(path.join(rootDirectory, 'src', packageName,
            asset.startsWith('Components/') ? '' : 'wwwroot', asset));
    const mapFilename = path.resolve(scriptDirectory, reference);
    const sourceMap = JSON.parse(await readFile(mapFilename, 'utf8'));
    const sourceRoot = sourceMap.sourceRoot ?? '';
    sourceMap.sourcesContent ??= [];
    for (let index = 0; index < sourceMap.sources.length; index++) {
        const filename = path.resolve(path.dirname(mapFilename), sourceRoot, sourceMap.sources[index]);
        sourceMap.sources[index] = pathToFileURL(filename).href;
        if (sourceMap.sourcesContent[index] == null) {
            sourceMap.sourcesContent[index] = sources.has(normalize(path.relative(rootDirectory, filename)))
                ? await readFile(filename, 'utf8') : '';
        }
    }
    delete sourceMap.sourceRoot;
    entry.url = pathToFileURL(path.join(scriptDirectory, path.basename(asset))).href;
    entry.sourceMap = sourceMap;
}

export async function generateReport(rootDirectory, resultsDirectory) {
    const directories = sourceDirectories.map((name) =>
        path.join(rootDirectory, 'src', name, name.endsWith('.Scripts') ? 'src' : ''));
    const sources = new Map();
    for (const directory of directories) {
        for (const filename of await findSources(directory)) {
            const compiled = await compileSource(filename);
            if (compiled.code.trim()) {
                sources.set(normalize(path.relative(rootDirectory, filename)), compiled);
            }
        }
    }

    const report = MCR({
        name: 'Fluent UI Blazor - TypeScript coverage',
        outputDir: path.join(resultsDirectory, 'Report'),
        reports: ['v8', 'v8-json', 'cobertura', 'lcovonly', 'console-summary'],
        sourcePath: (filename, info) => info.url?.startsWith('file:')
            ? normalize(path.relative(rootDirectory, fileURLToPath(info.url))) : filename,
        sourceFilter: (filename) => sources.has(filename),
        all: {
            dir: directories,
            filter: (filename) => sources.has(normalize(path.relative(rootDirectory, filename))),
            transformer: (entry) => {
                const compiled = sources.get(normalize(path.relative(rootDirectory, fileURLToPath(entry.url))));
                entry.source = compiled.code;
                entry.sourceMap = compiled.sourceMap;
            }
        }
    });

    const rawDirectory = path.join(resultsDirectory, 'raw');
    const coverageFiles = (await readdir(rawDirectory)).filter((filename) => filename.endsWith('.json'));
    let entryCount = 0;
    for (const filename of coverageFiles) {
        const entries = JSON.parse(await readFile(path.join(rawDirectory, filename), 'utf8'));
        for (const entry of entries) {
            await attachSourceMap(entry, rootDirectory, sources);
        }
        if (entries.length > 0) {
            await report.add(entries);
            entryCount += entries.length;
        }
    }
    if (entryCount === 0) {
        throw new Error('No Chromium coverage was collected. Check the test filter and FLUENTUI_TS_COVERAGE_DIRECTORY.');
    }

    const results = await report.generate();
    if (!results) {
        throw new Error('No TypeScript coverage report was generated.');
    }
    const reportedSources = new Set(results.files.map((file) => file.sourcePath));
    const missingSources = [...sources.keys()].filter((filename) => !reportedSources.has(filename));
    if (missingSources.length > 0) {
        throw new Error(`The coverage report is missing TypeScript files:\n${missingSources.join('\n')}`);
    }
    console.log(`TypeScript coverage: ${sources.size} executable source files.`);
    return results;
}

if (process.argv[1] && import.meta.url === pathToFileURL(path.resolve(process.argv[1])).href) {
    if (!process.argv[2]) {
        throw new Error('Usage: node report.mjs <results-directory>');
    }
    const rootDirectory = fileURLToPath(new URL('../../../', import.meta.url));
    await generateReport(rootDirectory, path.resolve(process.argv[2]));
}
