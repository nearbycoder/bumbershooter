#!/usr/bin/env node
// Plays the web build in a real browser on the real GPU, without a window: photographs, presses keys, measures frames.
//   node tools/web.mjs OUTDIR "wait=4;shot=title;stage=place=2,up=1,fire=9;wait=6;shot=gale;measure=gale" [--size 1280x720] [--dir Builds/Web] [--url extra&query] [--browser chromium|chrome|firefox|webkit] [--phone] [--etc] [--keep profiledir] [--boot]
// --phone: a touch screen. --etc: the data file for phones, whatever this browser asked for (slow where ETC2 has to be unpacked).
// --boot: a CPU profile of the start, see profile.
// Commands: wait=sec  shot=name  measure=name[,sec]  key=Code[,ms]  down=Code  up=Code  click[=x,y]  press[=ms]  move=dx,dy  size=WxH  hide=sec  reload  eval=js
//   stage=a=1,b=2   anything Dev/Capture.cs understands, commas for semicolons (write ~ for a comma inside a value)
//   sound=name[,sec]  how loud it is (-120 dB: silent) and whether the browser lets it play
//   profile=name[,sec]  who spends the CPU time, by C# and engine function (build with BS_SYMBOLS=1), also written to OUTDIR/name.cpuprofile for DevTools
//   draws=name[,1]  every draw call of 12 frames timed on its own: which shader in which pass costs what (the sum is more than a frame really takes); with ,1 mesh by mesh
// chromium cannot play AAC, so it stays silent: for sound use --browser chrome, the installed Google Chrome.
// measure: CPU ms of Unity's frame callback, GPU ms from a timer query, real frame interval, longest frame. "thread": ms per frame the game's thread really ran, without
// the time it stood in the queue behind other programs (Linux only): the number to compare on a busy machine. Needs Playwright: PLAYWRIGHT=/path/to/node_modules/playwright
import { createRequire } from 'module'; import http from 'http'; import fs from 'fs'; import path from 'path'; import zlib from 'zlib'; import { fileURLToPath } from 'url';
const root = path.join(path.dirname(fileURLToPath(import.meta.url)), '..'), argv = process.argv.slice(2), opt = (n, d) => { const i = argv.indexOf('--' + n); return i < 0 ? d : argv[i + 1]; };
const pw = createRequire(import.meta.url)(process.env.PLAYWRIGHT || 'playwright'), out = argv[0], script = argv[1] || 'wait=5;shot=web'; fs.mkdirSync(out, { recursive: true });
const dir = path.resolve(root, opt('dir', 'Builds/Web')), [w, h] = opt('size', '1280x720').split('x').map(Number), want = opt('browser', 'chromium'), kind = want === 'chrome' ? 'chromium' : want, phone = argv.includes('--phone');

const types = { '.html': 'text/html', '.js': 'text/javascript', '.wasm': 'application/wasm', '.png': 'image/png', '.svg': 'image/svg+xml' }; let sent = 0;
const srv = http.createServer((q, r) => { let f = path.join(dir, decodeURIComponent(q.url.split('?')[0])); if (f.endsWith('/')) f += 'index.html'; if (argv.includes('--etc')) f = f.replace(/Web\.data/, 'Web.phone.data'); fs.readFile(f, (e, d) => { if (e) { r.writeHead(404); r.end(); } else { sent += d.length; r.writeHead(200, { 'content-type': types[path.extname(f)] || 'application/octet-stream', 'content-length': d.length }); r.end(d); } }); }).listen(+opt('port', 0));
const flags = kind === 'chromium' ? ['--use-angle=' + opt('angle', 'vulkan'), '--enable-features=Vulkan', '--ignore-gpu-blocklist', '--enable-gpu', '--no-sandbox', '--disable-frame-rate-limit', '--disable-gpu-vsync', '--autoplay-policy=user-gesture-required'] : [];
const ctxOpt = { viewport: { width: w, height: h }, ...(phone ? { hasTouch: true, isMobile: true, deviceScaleFactor: 2, userAgent: 'Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36' } : {}) };
const keep = opt('keep'); let browser, ctx; if (keep) ctx = await pw[kind].launchPersistentContext(keep, { headless: true, channel: want === 'chrome' ? 'chrome' : undefined, args: flags, ...ctxOpt }); else { browser = await pw[kind].launch({ headless: true, channel: want === 'chrome' ? 'chrome' : undefined, args: flags }); ctx = await browser.newContext(ctxOpt); }
const p = ctx.pages()[0] || await ctx.newPage(), seen = new Map();
p.on('console', m => { const t = `${m.type()} ${m.text().slice(0, 400)}`; const n = seen.get(t) || 0; seen.set(t, n + 1); if (!n) console.log(t); }); p.on('pageerror', e => console.log('PAGEERROR', e.message.slice(0, 600)));

// Wraps requestAnimationFrame with a clock and a GPU timer query. Runs before the page's own scripts.
await p.addInitScript(() => {
  const bs = window.bs = { on: false, cpu: [], gpu: [], gap: [], last: 0, start: performance.now(), long: [] }; let gl, ext, drew = 0; const wait = [];
  const get = HTMLCanvasElement.prototype.getContext; HTMLCanvasElement.prototype.getContext = function (t, o) { const c = get.call(this, t, o); if (t === 'webgl2' && this.id === 'unity-canvas') { gl = c; ext = c.getExtension('EXT_disjoint_timer_query_webgl2'); bs.gl = c; bs.ext = !!ext; } return c; };
  // sound: an ear beside the loudspeaker
  const AC = window.AudioContext, join = AudioNode.prototype.connect; if (AC) window.AudioContext = class extends AC { constructor(...a) { super(...a); bs.audio = this; bs.ear = this.createAnalyser(); bs.ear.fftSize = 2048; } };
  AudioNode.prototype.connect = function (to, ...a) { if (to instanceof AudioDestinationNode && bs.ear) join.call(this, bs.ear); return join.call(this, to, ...a); };
  bs.listen = async sec => { const b = new Float32Array(2048), l = []; for (let i = 0; i < sec * 20; i++) { if (bs.ear) { bs.ear.getFloatTimeDomainData(b); l.push(Math.sqrt(b.reduce((x, v) => x + v * v, 0) / 2048)); } await new Promise(f => setTimeout(f, 50)); } const db = v => (20 * Math.log10(Math.max(v, 1e-6))).toFixed(0) + ' dB'; return `${bs.audio?.state || 'no sound at all'}, usually ${db(l.reduce((a, v) => a + v, 0) / (l.length || 1))}, loudest ${db(Math.max(0, ...l))}`; };
  // draws: one query round each draw call, filed under viewport and shader
  const marks = { water: '_RippleArea;', sky: '_FlashAt;', rain: '_Fall;', petals: '_Column', air: '_Turn;', brolly: '_BrollyTime;', fx: '_Ext', hero: '_Metal;', foliage: 'BFoliage', toon: '_Sway;', flap: '_Flap', wake: '_Wake', ui: '_ClipRect;', bloom: '_Bloom', lut: '_Lut', blit: '_BlitTexture;' }, names = new Map(), open = []; let prog; bs.draws = {};
  const G = WebGL2RenderingContext.prototype, use = G.useProgram; G.useProgram = function (p) { prog = p; return use.call(this, p); };
  const label = c => { if (!names.has(prog)) { const src = c.getAttachedShaders(prog).map(s => c.getShaderSource(s)).join('\n'), m = []; for (let i = 0; i < c.getProgramParameter(prog, c.ACTIVE_UNIFORMS); i++) m.push(c.getActiveUniform(prog, i).name); const t = src + m.join(';') + ';'; names.set(prog, Object.keys(marks).find(k => t.includes(marks[k])) || 'other ' + m.filter(x => !/^unity_|^_(B|Sky|Key|Amb)|hlslcc/.test(x)).slice(0, 3).join(' ')); } return names.get(prog); };
  for (const n of ['drawElements', 'drawArrays', 'drawElementsInstanced', 'drawArraysInstanced']) { const was = G[n]; G[n] = function (...a) {
    drew++; if (!bs.prof) return was.apply(this, a); const v = this.getParameter(this.VIEWPORT), q = this.createQuery(), inst = n.endsWith('Instanced') ? a[a.length - 1] : 1, count = n.startsWith('drawE') ? a[1] : a[2];
    this.beginQuery(ext.TIME_ELAPSED_EXT, q); was.apply(this, a); this.endQuery(ext.TIME_ELAPSED_EXT); open.push([q, `${v[2]}x${v[3]}`.padEnd(10) + label(this) + (bs.fine ? ` ${count / 3 | 0}${inst > 1 ? ' x' + inst : ''}` : ''), count * inst / 3]); }; }
  const raf = window.requestAnimationFrame.bind(window); window.requestAnimationFrame = f => raf(t => {
    const a = performance.now(); let q;
    if (bs.on && ext && !bs.want && wait.length < 8) { q = gl.createQuery(); gl.beginQuery(ext.TIME_ELAPSED_EXT, q); }
    bs.prof = bs.want > 0; drew = 0; f(t); bs.prof = false; if (q) { gl.endQuery(ext.TIME_ELAPSED_EXT); if (drew) wait.push(q); else gl.deleteQuery(q); } const ms = performance.now() - a, gap = a - bs.last;
    if (drew) { if (bs.want > 0) { bs.want--; bs.shot++; } bs.last = a; if (gap > 100 && gap < 1e5) bs.long.push([Math.round(a), Math.round(gap)]); if (bs.on) { bs.cpu.push(ms); bs.gap.push(gap); } }
    while (open.length && gl.getQueryParameter(open[0][0], gl.QUERY_RESULT_AVAILABLE)) { const [d, key, tris] = open.shift(), e = bs.draws[key] ||= { ms: 0, n: 0, tris: 0 }; e.ms += gl.getQueryParameter(d, gl.QUERY_RESULT) / 1e6; e.n++; e.tris += tris; gl.deleteQuery(d); }
    while (wait.length && gl.getQueryParameter(wait[0], gl.QUERY_RESULT_AVAILABLE)) { const d = wait.shift(); if (!gl.getParameter(ext.GPU_DISJOINT_EXT)) bs.gpu.push(gl.getQueryParameter(d, gl.QUERY_RESULT) / 1e6); gl.deleteQuery(d); }
  });
});
const t0 = Date.now(), at = `http://localhost:${srv.address().port}/?${opt('url', 'stage=1')}`; 
const ready = () => p.waitForFunction('window.game && document.querySelector("#load").classList.contains("gone")', null, { timeout: 240000 }), boot = async () => { await p.goto(at); await ready(); };
const cdpAll = browser && kind === 'chromium' ? await browser.newBrowserCDPSession() : null;
const spent = async () => { if (!cdpAll) return null; const all = (await cdpAll.send('SystemInfo.getProcessInfo')).processInfo, o = {}; for (const t of ['renderer', 'GPU']) { const q = all.filter(x => x.type === t).sort((a, b) => b.cpuTime - a.cpuTime)[0]; try { o[t] = fs.readFileSync(`/proc/${q.id}/task/${q.id}/schedstat`, 'utf8').split(' ').map(v => v / 1e6); } catch { return null; } } return o; };
// how much the rest of the machine slows this thread down: the same sum many times, the middle one against the quickest
const yard = `(()=>{const t=[];let x=1;for(let i=0;i<120;i++){const a=performance.now();for(let k=0;k<4e5;k++)x=(x*1103515245+12345)&0x7fffffff;t.push(performance.now()-a)}t.sort((a,b)=>a-b);window.bs.x=x;return t[60]/t[0]})()`;
const sleep = ms => p.waitForTimeout(ms), mid = [w / 2, h / 2], stat = a => { a = [...a].sort((x, y) => x - y); const q = k => a.length ? a[Math.min(a.length - 1, Math.floor(a.length * k))].toFixed(2) : '-'; return `median ${q(.5)} p10 ${q(.1)} p95 ${q(.95)} worst ${q(1)}`; };
async function profile(name, during) {
  const cdp = await ctx.newCDPSession(p); await cdp.send('Profiler.enable'); await cdp.send('Profiler.setSamplingInterval', { interval: 250 }); await cdp.send('Profiler.start'); await during();
  const { profile: f } = await cdp.send('Profiler.stop'), table = fs.readdirSync(path.join(dir, 'Build')).find(x => x.includes('symbols')), names = table ? JSON.parse(zlib.gunzipSync(fs.readFileSync(path.join(dir, 'Build', table)))) : {};
  const title = k => { const m = /^wasm-function\[(\d+)\]$/.exec(k.functionName); return (m && names[m[1]] || k.functionName || '(anonymous)').replace(/_m[0-9A-F]{40}/, '').slice(0, 110); };
  for (const x of f.nodes) x.callFrame.functionName = title(x.callFrame); fs.writeFileSync(path.join(out, name + '.cpuprofile'), JSON.stringify(f));
  const per = (f.endTime - f.startTime) / 1000 / f.nodes.reduce((a, x) => a + x.hitCount, 0); const by = new Map(f.nodes.map(x => [x.id, x])), self = {}, whole = {}; let sum = 0, idle = 0; for (const x of f.nodes) { const t = x.callFrame.functionName; if (t === '(idle)' || t === '(program)') idle += x.hitCount; else { self[t] = (self[t] || 0) + x.hitCount; sum += x.hitCount; } }
  const walk = (x, up) => { const t = x.callFrame.functionName, first = !up.has(t); if (first) up.add(t); let k = x.hitCount; for (const c of x.children || []) k += walk(by.get(c), up); if (first) { up.delete(t); whole[t] = (whole[t] || 0) + k; } return k; }; walk(f.nodes[0], new Set());
  const list = (o, k) => Object.entries(o).sort((a, b) => b[1] - a[1]).slice(0, k).map(([t, v]) => `      ${(100 * v / sum).toFixed(1).padStart(5)}% ${(v * per).toFixed(0).padStart(5)} ms  ${t}`).join('\n');
  console.log(`[web] profile ${name}: busy ${(100 * sum / (sum + idle)).toFixed(0)}%\n    by itself\n${list(self, 45)}\n    with all it calls\n${list(whole, 90)}`); await cdp.detach();
}
if (argv.includes('--boot')) await profile('boot', boot); else await boot();
console.log(`[web] playing after ${((Date.now() - t0) / 1000).toFixed(1)} s, ${(sent / 1048576).toFixed(1)} MB sent, ${await p.evaluate('(()=>{const g=window.bs.gl;if(!g)return"no webgl2 context seen";const e=g.getExtension("WEBGL_debug_renderer_info");return g.getParameter(e?e.UNMASKED_RENDERER_WEBGL:g.RENDERER)+(window.bs.ext?" +timer":"")})()')}`);
for (const raw of script.split(';').map(s => s.trim()).filter(Boolean)) {
  const e = raw.indexOf('='), c = e < 0 ? raw : raw.slice(0, e), v = e < 0 ? '' : raw.slice(e + 1), n = v.split(',');
  if (c === 'wait') await sleep(+v * 1000);
  else if (c === 'shot') await p.screenshot({ path: path.join(out, v + '.png') });
  else if (c === 'stage') await p.evaluate(s => window.game.SendMessage('Game', 'Stage', s), v.replaceAll(',', ';').replaceAll('~', ','));
  else if (c === 'key') await p.keyboard.press(n[0], { delay: +(n[1] || 100) });
  else if (c === 'down') await p.keyboard.down(v); else if (c === 'up') await p.keyboard.up(v);
  else if (c === 'click') { if (phone) await p.touchscreen.tap(+(n[0] || mid[0]), +(n[1] || mid[1])); else await p.mouse.click(+(n[0] || mid[0]), +(n[1] || mid[1]), { delay: 100 }); }
  else if (c === 'press') { await p.mouse.down(); await sleep(+v || 500); await p.mouse.up(); }
  else if (c === 'move') { for (let i = 0; i < 10; i++) { mid[0] += n[0] / 10; mid[1] += n[1] / 10; await p.mouse.move(...mid); await sleep(16); } }
  else if (c === 'size') { const [a, b] = v.split('x').map(Number); await p.setViewportSize({ width: a, height: b }); mid[0] = a / 2; mid[1] = b / 2; }
  else if (c === 'hide') { const o = await ctx.newPage(); await o.goto('about:blank'); await o.bringToFront(); await sleep(+v * 1000); await p.bringToFront(); await o.close(); }
  else if (c === 'reload') { await p.reload(); await ready(); }
  else if (c === 'eval') console.log('[web]', v, '->', JSON.stringify(await p.evaluate(v)));
  else if (c === 'sound') console.log(`[web] sound ${n[0]}:`, await p.evaluate(`window.bs.listen(${+(n[1] || 1)})`));
  else if (c === 'measure') { await p.evaluate('Object.assign(window.bs,{on:true,cpu:[],gpu:[],gap:[]})'); const y0 = await p.evaluate(yard), s0 = await spent(); await sleep(+(n[1] || 5) * 1000); const s1 = await spent(), m = await p.evaluate('(window.bs.on=false,{cpu:window.bs.cpu,gpu:window.bs.gpu,gap:window.bs.gap})'); console.log(`[web] ${n[0]}: ${m.cpu.length} frames\n      cpu ${stat(m.cpu)}\n      gpu ${stat(m.gpu)}\n      gap ${stat(m.gap)}${s1 ? `\n      thread ${((s1.renderer[0] - s0.renderer[0]) / m.cpu.length).toFixed(2)} ms ran, ${((s1.renderer[1] - s0.renderer[1]) / m.cpu.length).toFixed(2)} ms queued, browser's GPU process ${((s1.GPU[0] - s0.GPU[0]) / m.cpu.length).toFixed(2)} ms` : ''}\n      a fixed piece of work takes this core ${Math.max(y0, await p.evaluate(yard)).toFixed(2)} x as long as at its best just now`); }
  else if (c === 'profile') await profile(n[0], () => sleep(+(n[1] || 5) * 1000));
  else if (c === 'draws') {
    await p.evaluate(`Object.assign(window.bs,{draws:{},shot:0,want:12,fine:${!!n[1]}})`); await sleep(3000); const [d, k] = await p.evaluate('[window.bs.draws,window.bs.shot]'), l = Object.entries(d).sort((a, b) => b[1].ms - a[1].ms); let sum = 0; for (const [, x] of l) sum += x.ms;
    console.log(`[web] ${n[0]}: ${(sum / k).toFixed(2)} ms in ${Math.round(l.reduce((a, x) => a + x[1].n, 0) / k)} draws`); for (const [t, x] of l.slice(0, n[1] ? 90 : 26)) console.log(`      ${(x.ms / k).toFixed(3).padStart(7)} ms  ${t.padEnd(28)} ${(x.n / k).toFixed(1).padStart(6)} draws ${Math.round(x.tris / k / 1000).toString().padStart(6)}k tris`);
  }
  else console.log('[web] unknown command', raw);
}
console.log('[web] frames over 100 ms [at, ms]:', JSON.stringify(await p.evaluate('window.bs.long.slice(0,40)'))); for (const [t, n] of seen) if (n > 1) console.log(`  x${n} ${t.slice(0, 160)}`);
await ctx.close(); await browser?.close(); srv.close();
