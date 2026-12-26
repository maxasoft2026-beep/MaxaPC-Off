// Build: node build.mjs [--no-tests] [--certum | --test-sign]   → tests, program and installer in dist\
// --certum: public release (tools/sign.ps1), only while the code is public on GitHub. --test-sign: own certificate CN=MaxaSoft.
import {execFileSync} from 'node:child_process'; import fs from 'node:fs'; import path from 'node:path';
const root = import.meta.dirname, has = n => process.argv.includes(n), env = {...process.env, MAXAPCOFF_DRYRUN: '1'};
const run = (c, a) => execFileSync(c, a, {cwd: root, stdio: 'inherit', env});
const version = fs.readFileSync(path.join(root, 'Directory.Build.props'), 'utf8').match(/<Version>(.*?)</)[1];
const out = path.join(root, 'dist'), dist = path.join(out, 'MaxaPC-Off-' + version);
const signer = has('--certum') ? path.join(root, 'tools', 'sign.ps1') : has('--test-sign') ? path.join(root, 'tools', 'sign-test.ps1') : null;
if (!has('--no-tests')) run('dotnet', ['test', 'tests/MaxaPCOff.Tests', '-v', 'q', '--nologo']);
fs.rmSync(dist, {recursive: true, force: true});
run('dotnet', ['publish', 'src/MaxaPCOff.App', '-c', 'Release', '-r', 'win-x64', '--self-contained', 'false', '-o', dist, '-v', 'q', '--nologo', '-p:DebugType=none']);
if (signer) run('powershell.exe', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', signer, ...['MaxaPC-Off.exe', 'MaxaPC-Off.dll', 'MaxaPCOff.Core.dll'].map(f => path.join(dist, f))]);
// Languages of the installer: one line and a few texts for each, from the texts of the program.
const text = l => JSON.parse(fs.readFileSync(path.join(root, 'src/MaxaPCOff.App/i18n', l + '.json'), 'utf8'));
const isl = {de: 'German', fr: 'French', es: 'Spanish', it: 'Italian', pt: 'Portuguese', pl: 'Polish', nl: 'Dutch', ru: 'Russian', tr: 'Turkish', bg: 'Bulgarian', cs: 'Czech', hu: 'Hungarian', sv: 'Swedish', 'pt-BR': 'BrazilianPortuguese', ja: 'Japanese', ko: 'Korean'};
const langs = [...fs.readFileSync(path.join(root, 'src/MaxaPCOff.Core/Languages.cs'), 'utf8').matchAll(/\("([a-zA-Z-]+)", "/g)].map(m => m[1]);
if (langs.length !== 21) throw new Error('21 languages expected, found ' + langs.length);
const id = l => l.replace('-', '_'), esc = t => t.replaceAll('%', '%%').replaceAll('\n', '%n');
const file = l => l === 'en' ? 'compiler:Default.isl' : isl[l] ? `compiler:Languages\\${isl[l]}.isl` : path.join(root, 'installer', 'lang', l + '.isl');
const langFile = path.join(out, 'languages.iss');
fs.writeFileSync(langFile, '\ufeff[Languages]\n' + langs.map(l => `Name: "${id(l)}"; MessagesFile: "${file(l)}"\n`).join('') + '\n[CustomMessages]\n' +
  langs.flatMap(l => { const t = text(l); return [['NeedDotNet', 'setup.needDotNet'], ['StartApp', 'setup.start'], ['RemoveData', 'setup.removeData'], ['Autostart', 'set.auto']].map(([m, k]) => `${id(l)}.${m}=${esc(t[k])}\n`); }).join(''));
const iscc = [process.env.LOCALAPPDATA + '\\Programs', process.env['ProgramFiles(x86)']].flatMap(d => [7, 6].map(v => `${d}\\Inno Setup ${v}\\ISCC.exe`)).find(f => fs.existsSync(f));
if (!iscc) throw new Error('Inno Setup is missing');
run(iscc, ['/Q', ...(signer ? ['/DSign', `/Ssigner=powershell.exe -NoProfile -ExecutionPolicy Bypass -File $q${signer}$q $f`] : []), '/DAppVersion=' + version, '/DDistDir=' + dist, '/DLangFile=' + langFile, '/O' + out, 'installer\\MaxaPC-Off.iss']);
const setup = path.join(out, `MaxaPC-Off-Setup-${version}.exe`);
// The folder with the private update key is outside the repository: written in tools/key.local or MAXA_UPDATE_KEY_DIR.
const local = path.join(root, 'tools', 'key.local'), keyDir = process.env.MAXA_UPDATE_KEY_DIR ?? (fs.existsSync(local) ? fs.readFileSync(local, 'utf8').trim() : null);
if (keyDir) run('dotnet', ['run', '--project', 'tools/Sign', '-c', 'Release', '--', 'podpishi', setup, version, keyDir]); else console.log('No update key: the installer has no .sig file.');
console.log(setup, fs.statSync(setup).size);
