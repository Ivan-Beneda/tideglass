import http from 'node:http';
import { readFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';

const mime = new Map([
  ['index.html', 'text/html;charset=utf-8'],
  ['Browser.loader.js', 'text/javascript;charset=utf-8'],
  ['Browser.wasm.unityweb', 'application/octet-stream'],
  ['Browser.framework.js.unityweb', 'application/octet-stream'],
  ['Browser.data.unityweb', 'application/octet-stream'],
]);

export function serve(port = 0) {
  const server = http.createServer(async (req, res) => {
    if (!['GET', 'HEAD'].includes(req.method)) {
      res.writeHead(405, { Allow: 'GET, HEAD' });
      return res.end();
    }
    const file = req.url.split('?')[0].slice(1) || 'index.html';
    if (!mime.has(file)) {
      res.writeHead(404);
      return res.end();
    }
    try {
      const bytes = await readFile(new URL('../dist/' + file, import.meta.url));
      res.writeHead(200, {
        'Content-Type': mime.get(file),
        'Content-Length': bytes.length,
        'X-Content-Type-Options': 'nosniff',
      });
      res.end(req.method === 'HEAD' ? undefined : bytes);
    } catch {
      res.writeHead(503, { 'Content-Type': 'text/plain' });
      res.end('Publish the WebGL build with Web/Publish.ps1 first.');
    }
  });
  return new Promise((ok, fail) => {
    server.once('error', fail);
    server.listen(port, '127.0.0.1', () => ok(server));
  });
}
if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const s = await serve(Number(process.env.PORT || 4212));
  console.log('Open http://127.0.0.1:' + s.address().port + '/?lang=sk');
}
