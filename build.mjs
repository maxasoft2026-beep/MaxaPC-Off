// Build: node build.mjs [--no-tests] [--sign script.ps1]   → tests, program and installer in dist\
import {execFileSync} from 'node:child_process'; import fs from 'node:fs'; import path from 'node:path';
const root = import.meta.dirname, env = {...process.env, MAXAPCOFF_DRYRUN: '1'};
const run = (c, a) => execFileSync(c, a, {cwd: root, stdio: 'inherit', env});
const version = fs.readFileSync(path.join(root, 'Directory.Build.props'), 'utf8').match(/<Version>(.*?)</)[1];
const dist = path.join(root, 'dist', 'MaxaPC-Off-' + version);
if (!process.argv.includes('--no-tests')) run('dotnet', ['test', 'tests/MaxaPCOff.Tests', '-v', 'q', '--nologo']);
fs.rmSync(dist, {recursive: true, force: true});
run('dotnet', ['publish', 'src/MaxaPCOff.App', '-c', 'Release', '-r', 'win-x64', '--self-contained', 'false', '-o', dist, '-v', 'q', '--nologo', '-p:DebugType=none']);
const script = process.argv.includes('--sign') ? process.argv[process.argv.indexOf('--sign') + 1] : null;
const sign = (...f) => script && run('powershell', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', script, ...f]);
sign(...['MaxaPC-Off.exe', 'MaxaPC-Off.dll', 'MaxaPCOff.Core.dll'].map(f => path.join(dist, f)));
const iscc = [process.env.LOCALAPPDATA + '\\Programs\\Inno Setup 6\\ISCC.exe', process.env['ProgramFiles(x86)'] + '\\Inno Setup 6\\ISCC.exe'].find(f => fs.existsSync(f));
if (!iscc) throw new Error('Inno Setup 6 is missing');
run(iscc, ['/Q', '/DAppVersion=' + version, '/DDistDir=' + dist, '/O' + path.join(root, 'dist'), 'installer\\MaxaPC-Off.iss']);
const setup = path.join(root, 'dist', `MaxaPC-Off-Setup-${version}.exe`); sign(setup); console.log(setup, fs.statSync(setup).size);
