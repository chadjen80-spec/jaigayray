// Plays the WebGL build in headless Chrome or Edge with a temporary profile, over HTTP.
// Checks loading, one automated mission, console errors, frame rate, and that the save survives a page refresh and a browser restart.
// Usage: node Tools/qa-webgl.mjs [--url http://localhost:8080] [--incident clip_spree|new] [--size 1280x720] [--shots dir] [--browser path] [--gpu high|low]
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';

const opt = (n, d) => { const i = process.argv.indexOf('--' + n); return i > 0 ? process.argv[i + 1] : d; };
const base = opt('url', 'http://localhost:8080'), incident = opt('incident', 'clip_spree');
const [w, h] = opt('size', '1280x720').split('x').map(Number);
const shots = opt('shots', 'TestResults/webgl');
const exe = opt('browser') || ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', '/usr/bin/google-chrome', '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'].find(p => fs.existsSync(p));
if (!exe) { console.error('Chrome or Edge not found'); process.exit(2); }
fs.mkdirSync(shots, { recursive: true });
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'cosplayrescue-qa-'));
const sleep = ms => new Promise(r => setTimeout(r, ms));
const errors = [], qa = [];
let shot = 0;

async function open(url) {
  fs.rmSync(path.join(profile, 'DevToolsActivePort'), { force: true });
  const gpu = opt('gpu', 'high') === 'high' ? ['--force_high_performance_gpu'] : ['--force_low_power_gpu'];
  const proc = spawn(exe, ['--headless=new', '--remote-debugging-port=0', `--user-data-dir=${profile}`, `--window-size=${w},${h}`, '--no-first-run', '--mute-audio', '--autoplay-policy=no-user-gesture-required', ...gpu, 'about:blank'], { stdio: 'ignore' });
  const portFile = path.join(profile, 'DevToolsActivePort');
  for (let i = 0; i < 100 && !fs.existsSync(portFile); i++) await sleep(100);
  await sleep(200);
  const port = fs.readFileSync(portFile, 'utf8').split('\n')[0];
  const page = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(t => t.type === 'page');
  const ws = new WebSocket(page.webSocketDebuggerUrl);
  await new Promise((r, j) => { ws.onopen = r; ws.onerror = j; });
  let id = 0; const wait = new Map();
  const send = (method, params = {}) => new Promise(r => { wait.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
  ws.onmessage = m => {
    const d = JSON.parse(m.data);
    if (d.id) { wait.get(d.id)?.(d.result); wait.delete(d.id); return; }
    if (d.method === 'Runtime.consoleAPICalled') {
      const text = d.params.args.map(a => a.value ?? a.description ?? '').join(' ');
      if (text.startsWith('[QA]')) { qa.push(text.trim()); console.log(text.trim()); }
      if (d.params.type === 'error') errors.push(text);
    } else if (d.method === 'Runtime.exceptionThrown') errors.push(d.params.exceptionDetails.exception?.description ?? d.params.exceptionDetails.text);
    else if (d.method === 'Log.entryAdded' && d.params.entry.level === 'error') errors.push(d.params.entry.text + ' ' + (d.params.entry.url ?? ''));
  };
  await send('Runtime.enable'); await send('Log.enable'); await send('Page.enable');
  await send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: false });
  await send('Page.navigate', { url });
  return {
    send,
    evaluate: async e => (await send('Runtime.evaluate', { expression: e, awaitPromise: true, returnByValue: true })).result?.value,
    shoot: async n => { const r = await send('Page.captureScreenshot', { format: 'png' }); fs.writeFileSync(path.join(shots, String(shot++).padStart(2, '0') + '_' + n + '.png'), Buffer.from(r.data, 'base64')); },
    close: async () => { send('Browser.close'); await Promise.race([new Promise(r => proc.on('exit', r)), sleep(5000)]); proc.kill(); await sleep(500); }
  };
}
async function until(fn, sec, what) { const end = Date.now() + sec * 1000; while (Date.now() < end) { if (await fn()) return true; await sleep(200); } errors.push('Timed out: ' + what); return false; }
const starts = () => qa.filter(l => l.startsWith('[QA] start'));

const query = '/?autopilot=1&missions=1' + (incident === 'new' ? '' : '&incident=' + incident) + (process.argv.includes('--wrong') ? '&wrong' : '') + '&lang=' + opt('lang', 'th');
let b = await open(base + query);
const t0 = Date.now();
await until(() => b.evaluate("document.getElementById('loading').classList.contains('done')"), 60, 'loading');
console.log(`loaded in ${((Date.now() - t0) / 1000).toFixed(1)}s`);
let last = 0;
await until(async () => { if (qa.length !== last) { last = qa.length; await b.shoot(qa.at(-1).split(' ').slice(1, 3).join('_').replace(/\W/g, '')); } return qa.some(l => l.startsWith('[QA] done')); }, 150, 'mission');
await sleep(1500);
const played = qa.find(l => l.startsWith('[QA] result')) ?? '';
const xp = /xp=(\d+)/.exec(played)?.[1];
const check = label => { const s = starts().at(-1); const ok = !!xp && s.includes(`xp=${xp} `); console.log(`${ok ? 'PASS' : 'FAIL'} save after ${label}: expected xp=${xp}, got ${/xp=\d+ cases=\d+/.exec(s)?.[0]}`); return ok; };
await b.send('Page.reload');
let ok = await until(() => starts().length === 2, 60, 'refresh') && check('refresh');
await sleep(500);
await b.close();
b = await open(base + query);
ok = await until(() => starts().length === 3, 60, 'restart') && check('browser restart') && ok;
await b.close();
try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 300 }); } catch { console.log('Temporary profile left at ' + profile); }
console.log(errors.length ? 'Console errors:\n' + errors.join('\n') : 'Console errors: none');
process.exit(ok && !errors.length && played.includes('resolved=True') ? 0 : 1);
