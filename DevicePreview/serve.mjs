import http from 'node:http';
import fs from 'node:fs';

const html = fs.readFileSync('dist/index.html');
http.createServer((req, res) => {
  res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
  res.end(html);
}).listen(8123, () => console.log('Serving dist/index.html at http://localhost:8123'));
