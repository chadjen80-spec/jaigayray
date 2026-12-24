// Small static server for testing the WebGL build: node Tools/serve-webgl.mjs [port] [folder]
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const port = Number(process.argv[2] || 8080);
const root = path.resolve(process.argv[3] || path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'Builds', 'WebGL'));
const types = { '.html': 'text/html; charset=utf-8', '.js': 'application/javascript', '.css': 'text/css', '.png': 'image/png', '.wasm': 'application/wasm', '.json': 'application/json', '.data': 'application/octet-stream' };

http.createServer((req, res) => {
  const name = decodeURIComponent(new URL(req.url, 'http://x').pathname);
  const file = path.join(root, name.endsWith('/') ? name + 'index.html' : name);
  if (!file.startsWith(root + path.sep) || !fs.existsSync(file) || !fs.statSync(file).isFile()) { res.writeHead(404); res.end('Not found'); return; }
  const headers = { 'Cache-Control': 'no-cache', 'Content-Length': fs.statSync(file).size };
  let base = file;
  // Precompressed files built without the decompression fallback need Content-Encoding.
  if (file.endsWith('.br')) { headers['Content-Encoding'] = 'br'; base = file.slice(0, -3); }
  else if (file.endsWith('.gz')) { headers['Content-Encoding'] = 'gzip'; base = file.slice(0, -3); }
  headers['Content-Type'] = types[path.extname(base)] || 'application/octet-stream';
  res.writeHead(200, headers);
  fs.createReadStream(file).pipe(res);
}).listen(port, '127.0.0.1', () => console.log(`Serving ${root} at http://localhost:${port}`));
