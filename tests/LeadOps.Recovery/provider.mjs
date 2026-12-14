import { createServer } from "node:http";

createServer((request, response) => {
  request.resume();
  const statuses = { "/healthz": 200, "/accepted": 202, "/busy": 429 };
  response.writeHead(statuses[request.url] ?? 404);
  response.end();
}).listen(5993, "127.0.0.1");

