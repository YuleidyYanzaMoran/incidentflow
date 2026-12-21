// Esqueleto temporal del frontend (sin dependencias): responde en el puerto 3000.
const http = require("http");
const port = process.env.PORT || 3000;
http.createServer((req, res) => {
  res.writeHead(200, { "Content-Type": "text/html; charset=utf-8" });
  res.end("<h1>IncidentFlow</h1><p>Frontend esqueleto. Prueba <a href=\"/api/ping\">/api/ping</a> y <a href=\"/health\">/health</a>.</p>");
}).listen(port, "0.0.0.0", () => console.log("skeleton frontend en :" + port));
