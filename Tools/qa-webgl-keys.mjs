// Checks real mouse and keyboard events in the WebGL build (the automated player bypasses the keyboard).
// Usage: node Tools/qa-webgl-keys.mjs [url]   Screenshots go to TestResults/webgl-keys.
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';

const url = process.argv[2] || 'http://localhost:8080';
const exe = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(p => fs.existsSync(p));
const out = 'TestResults/webgl-keys';
fs.mkdirSync(out, { recursive: true });
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'cosplayrescue-qa-'));
const sleep = ms => new Promise(r => setTimeout(r, ms));
const proc = spawn(exe, ['--headless=new', '--remote-debugging-port=0', `--user-data-dir=${profile}`, '--window-size=1280,720', '--mute-audio', '--no-first-run', '--force_high_performance_gpu', 'about:blank'], { stdio: 'ignore' });
const pf = path.join(profile, 'DevToolsActivePort');
while (!fs.existsSync(pf)) await sleep(100);
await sleep(200);
const page = (await (await fetch(`http://127.0.0.1:${fs.readFileSync(pf, 'utf8').split('\n')[0]}/json`)).json()).find(t => t.type === 'page');
const ws = new WebSocket(page.webSocketDebuggerUrl);
await new Promise(r => ws.onopen = r);
let id = 0; const wait = new Map(); const errors = [];
ws.onmessage = m => { const d = JSON.parse(m.data); if (d.id) { wait.get(d.id)(d.result); wait.delete(d.id); } else if (d.method === 'Runtime.exceptionThrown' || (d.method === 'Runtime.consoleAPICalled' && d.params.type === 'error')) errors.push(JSON.stringify(d.params).slice(0, 300)); };
const send = (method, params = {}) => new Promise(r => { wait.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
await send('Runtime.enable'); await send('Page.enable');
await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 720, deviceScaleFactor: 1, mobile: false });
await send('Page.navigate', { url });
const click = async (x, y) => { for (const type of ['mouseMoved', 'mousePressed', 'mouseReleased']) { await send('Input.dispatchMouseEvent', { type, x, y, button: type === 'mouseMoved' ? 'none' : 'left', clickCount: 1 }); await sleep(80); } };
const codes = { KeyD: ['d', 68], KeyW: ['w', 87], KeyE: ['e', 69], Tab: ['Tab', 9], Escape: ['Escape', 27], Space: [' ', 32], ShiftLeft: ['Shift', 16] };
const key = (type, code) => send('Input.dispatchKeyEvent', { type, code, key: codes[code][0], windowsVirtualKeyCode: codes[code][1] });
const tap = async c => { await key('rawKeyDown', c); await sleep(90); await key('keyUp', c); };
let n = 0;
const shot = async name => { const r = await send('Page.captureScreenshot', { format: 'png' }); fs.writeFileSync(path.join(out, `${n++}_${name}.png`), Buffer.from(r.data, 'base64')); };
await sleep(9000);
await click(255, 313); await sleep(2500); await shot('after_play_click');
await click(640, 645); await sleep(4000); await shot('tutorial');
await key('rawKeyDown', 'KeyD'); await sleep(900); await key('rawKeyDown', 'ShiftLeft'); await sleep(500); await tap('Space'); await sleep(250); await shot('after_D_shift_space'); await key('keyUp', 'KeyD'); await key('keyUp', 'ShiftLeft');
await tap('Tab'); await sleep(700); await shot('map_tab');
await tap('Escape'); await sleep(500); await tap('Escape'); await sleep(700); await shot('pause_escape');
console.log(errors.length ? 'Errors:\n' + errors.join('\n') : 'Console errors: none');
send('Browser.close'); await sleep(1500); proc.kill();
try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 300 }); } catch { console.log('Temporary profile left at ' + profile); }
process.exit(errors.length ? 1 : 0);
