// Build: node build.mjs [--no-tests]   → tests, program and installer in dist\
import {execFileSync} from 'node:child_process'; import fs from 'node:fs'; import path from 'node:path';
const root = import.meta.dirname, env = {...process.env, MAXAPCOFF_DRYRUN: '1'};
const run = (c, a) => execFileSync(c, a, {cwd: root, stdio: 'inherit', env});
const version = fs.readFileSync(path.join(root, 'Directory.Build.props'), 'utf8').match(/<Version>(.*?)</)[1];
const dist = path.join(root, 'dist', 'MaxaPC-Off-' + version);
if (!process.argv.includes('--no-tests')) run('dotnet', ['test', 'tests/MaxaPCOff.Tests', '-v', 'q', '--nologo']);
fs.rmSync(dist, {recursive: true, force: true});
run('dotnet', ['publish', 'src/MaxaPCOff.App', '-c', 'Release', '-r', 'win-x64', '--self-contained', 'false', '-o', dist, '-v', 'q', '--nologo', '-p:DebugType=none']);
const iscc = [process.env.LOCALAPPDATA + '\\Programs\\Inno Setup 6\\ISCC.exe', process.env['ProgramFiles(x86)'] + '\\Inno Setup 6\\ISCC.exe'].find(f => fs.existsSync(f));
if (!iscc) throw new Error('Inno Setup 6 is missing');
run(iscc, ['/Q', '/DAppVersion=' + version, '/DDistDir=' + dist, '/O' + path.join(root, 'dist'), 'installer\\MaxaPC-Off.iss']);
const setup = path.join(root, 'dist', `MaxaPC-Off-Setup-${version}.exe`); console.log(setup, fs.statSync(setup).size);
