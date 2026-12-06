// Renderiza diagramas de flujo Mermaid (.mmd) a JPEG con un título y una leyenda de símbolos.
// Uso: NODE_PATH=~/SENA/NitroRythm/Tools/node/node_modules \
//   node render_flowcharts.js <chrome> <salida.jpg> "<título>" "<objetivo>" <diagrama.mmd>
const fs = require("fs");
const path = require("path");
const { chromium } = require("playwright-core");
(async () => {
  const [exe, out, title, goal, src, mode] = process.argv.slice(2);
  const classMode = mode === "--class";
  const mermaidJs = require.resolve("mermaid/dist/mermaid.min.js");
  const code = fs.readFileSync(src, "utf8");
  const html = `<!doctype html><html><head><meta charset="utf-8"><style>
    body{margin:0;background:#fff;font-family:Arial,Helvetica,sans-serif;color:#111}
    #wrap{display:inline-block;padding:36px 48px 28px}
    h1{font-size:30px;margin:0 0 6px} p{font-size:18px;margin:0 0 18px;color:#333}
    .legend{display:flex;gap:28px;font-size:15px;margin-top:18px;color:#333}
    .legend span b{display:inline-block;width:26px;height:16px;border:2px solid #333;margin-right:6px;vertical-align:middle}
    .foot{font-size:13px;color:#555;margin-top:10px}
  </style><script src="file://${mermaidJs}"></script></head><body><div id="wrap">
    <h1>${title}</h1><p>${classMode ? "" : "<b>Objetivo:</b> "}${goal}</p>
    <pre class="mermaid">${code.replace(/</g, "&lt;")}</pre>
    <div class="legend" style="display:${classMode ? "none" : "flex"}">
      <span><b style="border-radius:10px"></b>Inicio / Fin</span>
      <span><b></b>Proceso</span>
      <span><b style="transform:skewX(-20deg)"></b>Entrada / Salida</span>
      <span><b style="transform:rotate(45deg);width:14px;height:14px"></b>Decisión</span>
    </div>
    <div class="foot">NitroRhythm - Jenifer Daniela Urbano Córdoba - Ficha 3336511 - ${classMode ? "GA6-220501088-AA3-EV01" : "GA6-220501088-AA2-EV01"} - Diagrama hecho con Mermaid (herramienta gratuita)</div>
  </div><script>
    mermaid.initialize({startOnLoad:true, theme:"base", flowchart:{curve:"linear", htmlLabels:true, wrappingWidth:300},
      themeVariables:{fontFamily:"Arial", fontSize:"17px", primaryColor:"#eef4ff", primaryBorderColor:"#1f3a68",
        primaryTextColor:"#111", lineColor:"#1f3a68", tertiaryColor:"#fff"}});
  </script></body></html>`;
  const tmp = path.join(path.dirname(out), ".render_tmp.html");
  fs.writeFileSync(tmp, html);
  const browser = await chromium.launch({ executablePath: exe, args: ["--allow-file-access-from-files"] });
  const page = await browser.newPage({ deviceScaleFactor: 2, viewport: { width: 1400, height: 1000 } });
  await page.goto("file://" + tmp);
  await page.waitForSelector(".mermaid svg", { timeout: 20000 });
  await page.waitForTimeout(500);
  let box = await (await page.$("#wrap")).boundingBox();
  // The screenshot cannot go past the viewport: grow it to the whole diagram first.
  await page.setViewportSize({ width: Math.max(1400, Math.ceil(box.x + box.width) + 4), height: Math.ceil(box.y + box.height) + 4 });
  await page.waitForTimeout(200);
  box = await (await page.$("#wrap")).boundingBox();
  await page.screenshot({ path: out, type: "jpeg", quality: 92, clip: box });
  await browser.close();
  fs.unlinkSync(tmp);
  console.log("OK", out, Math.round(box.width), "x", Math.round(box.height));
})().catch((e) => { console.error(e); process.exit(1); });
