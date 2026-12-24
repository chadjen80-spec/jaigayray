// Plays the WebGL build with real multi-touch events on an emulated phone screen (not a real phone).
// Usage: node Tools/qa-webgl-touch.mjs [--url http://localhost:8080] [--size 844x390] [--dpr 3] [--cpu 1] [--auto incident|new] [--shots dir]
// --cpu 4 slows the processor four times. --auto lets the automated player finish a mission through the touch controls and prints its frame rate.
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';

const opt = (n, d) => { const i = process.argv.indexOf('--' + n); return i > 0 ? process.argv[i + 1] : d; };
const url = opt('url', 'http://localhost:8080'), auto = opt('auto'), out = opt('shots', 'TestResults/webgl-touch');
const [w, h] = opt('size', '844x390').split('x').map(Number), dpr = Number(opt('dpr', 3)), cpu = Number(opt('cpu', 1));
const exe = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(p => fs.existsSync(p));
fs.mkdirSync(out, { recursive: true });
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'cosplayrescue-qa-'));
const sleep = ms => new Promise(r => setTimeout(r, ms));
const proc = spawn(exe, ['--headless=new', '--remote-debugging-port=0', `--user-data-dir=${profile}`, `--window-size=${w},${h}`, '--mute-audio', '--no-first-run', opt('gpu') === 'low' ? '--force_low_power_gpu' : '--force_high_performance_gpu', 'about:blank'], { stdio: 'ignore' });
const pf = path.join(profile, 'DevToolsActivePort');
while (!fs.existsSync(pf)) await sleep(100);
await sleep(200);
const page = (await (await fetch(`http://127.0.0.1:${fs.readFileSync(pf, 'utf8').split('\n')[0]}/json`)).json()).find(t => t.type === 'page');
const ws = new WebSocket(page.webSocketDebuggerUrl);
await new Promise(r => ws.onopen = r);
setTimeout(() => { console.log('Stopped: the whole check took too long'); proc.kill(); process.exit(3); }, Number(opt('timeout', auto ? 200 : 70)) * 1000);
let id = 0; const wait = new Map(), errors = [], qa = [];
ws.onmessage = m => {
  const d = JSON.parse(m.data);
  if (d.id) { wait.get(d.id)?.(d.result); wait.delete(d.id); return; }
  if (d.method === 'Runtime.consoleAPICalled') {
    const text = d.params.args.map(a => a.value ?? a.description ?? '').join(' ').trim();
    if (text.startsWith('[QA]')) { qa.push(text); if (/start|result|perf|taps|done/.test(text)) console.log(text.split('\n')[0]); }
    if (d.params.type === 'error') errors.push(text.slice(0, 300));
  } else if (d.method === 'Runtime.exceptionThrown') errors.push(JSON.stringify(d.params).slice(0, 300));
};
const send = (method, params = {}) => new Promise(r => { wait.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
const evaluate = async e => (await send('Runtime.evaluate', { expression: e, returnByValue: true })).result?.value;
let n = 0;
const shot = async name => { const r = await send('Page.captureScreenshot', { format: 'jpeg', quality: 88 }); fs.writeFileSync(path.join(out, `${String(n++).padStart(2, '0')}_${name}.jpg`), Buffer.from(r.data, 'base64')); };
const size = (a, b) => send('Emulation.setDeviceMetricsOverride', { width: a, height: b, deviceScaleFactor: dpr, mobile: true, screenOrientation: a > b ? { type: 'landscapePrimary', angle: 90 } : { type: 'portraitPrimary', angle: 0 } });
const fingers = new Map();
const touch = async (type, finger, x, y) => {
  if (type === 'touchEnd') fingers.delete(finger); else fingers.set(finger, { x, y, id: finger });
  // "touchEnd" lifts every finger; lifting one of two is a move without that point.
  // Chrome answers a touch only after the page handled it, and sometimes not at all, so do not wait for long.
  await Promise.race([send('Input.dispatchTouchEvent', { type: type === 'touchEnd' && fingers.size ? 'touchMove' : type, touchPoints: [...fingers.values()] }), sleep(150)]);
};
const tap = async (x, y, finger = 1) => { await touch('touchStart', finger, x, y); await sleep(90); await touch('touchEnd', finger); };

await send('Runtime.enable'); await send('Page.enable');
await send('Emulation.setUserAgentOverride', { userAgent: 'Mozilla/5.0 (Linux; Android 14; Phone) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36', platform: 'Android', userAgentMetadata: { platform: 'Android', platformVersion: '14', architecture: '', model: 'Phone', mobile: true } });
await send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 5 });
await size(w, h);
if (cpu > 1) await send('Emulation.setCPUThrottlingRate', { rate: cpu });
const t0 = Date.now();
await send('Page.navigate', { url: url + (auto ? '/?autopilot=1&touch=1&missions=1' + (auto === 'new' ? '' : '&incident=' + auto) : '') });
let ready = false;
while (Date.now() - t0 < 90000 && !(ready = await evaluate("document.getElementById('loading')?.classList.contains('done')"))) await sleep(200);
if (!ready) errors.push('The game did not load in 90 s');
console.log(`loaded in ${((Date.now() - t0) / 1000).toFixed(1)}s at ${w}x${h} dpr ${dpr} cpu 1/${cpu}, canvas ${await evaluate("document.getElementById('unity-canvas').width+'x'+document.getElementById('unity-canvas').height")}`);

if (auto) {
  const end = Date.now() + 170000; let seen = 0;
  while (Date.now() < end && !qa.some(l => l.startsWith('[QA] done'))) { await sleep(300); if (qa.length !== seen) { seen = qa.length; const p = /\[QA\] phase (\w+)/.exec(qa.at(-1)); if (p) { await sleep(900); await shot(p[1]); } } }
  if (!qa.some(l => l.startsWith('[QA] result') && l.includes('resolved=True'))) errors.push('Mission was not completed');
} else {
  // Menu positions follow the 1920x1080 layout, which scales by the smaller ratio.
  const s = Math.min(w / 1920, h / 1080);
  await sleep(2500);
  await size(h, w); await sleep(900); await shot('portrait_notice'); await size(w, h); await sleep(900);
  await shot('menu');
  await tap(370 * s, 464 * s); await sleep(2600); await shot('character');
  await tap(w / 2, 967 * h / 1080); await sleep(4200); await shot('tutorial');
  // Left thumb pushes the stick all the way while the right thumb dashes.
  const k = Math.min(w / 1560, h / 860), x = 230 * k, y = h - 215 * k;
  await touch('touchStart', 1, x, y); await sleep(60);
  for (let i = 1; i <= 6; i++) { await touch('touchMove', 1, x, y - i * 33 * k); await sleep(30); }
  await sleep(100);
  await tap(w - 327 * k, h - 109 * k, 2); await sleep(120); await shot('stick_and_dash');
  await touch('touchEnd', 1); await sleep(250); await shot('released');
  await tap(w - 140 * k, h - 136 * k); await sleep(1200); await shot('interact');
  await tap(w - 308 * k, 192 * k); await sleep(900); await shot('phone_button');
}
console.log(errors.length ? 'Errors:\n' + errors.join('\n') : 'Console errors: none');
send('Browser.close'); await sleep(1500); proc.kill();
try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 300 }); } catch { console.log('Temporary profile left at ' + profile); }
process.exit(errors.length ? 1 : 0);
