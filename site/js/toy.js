// The weather. Rain falls on the page, umbrellas drift across it, boots go up, a frog tidies. Everything is drawn on one canvas that lets every click through.
// The pictures come from the game itself: img/toy/toy.webp is thirteen umbrellas in four stages of shutting, six frogs, six boots and two buttons (tools/media.py).

const CELL = 184, FROG = 320, SMALL = 130;                                  // sizes in the picture
const [SIT, CROUCH, SMILE, LEAP, FALL, GULP] = [0, 1, 2, 3, 4, 5];
const FOOT = { x: .58, y: .86 };                                            // where the frog touches the ground inside her cell
const MEET = [0, 0, 0, 5, 11, 18, 27, 38, 51, 66, 83, 102], RED = 12;    // how many must be home before a kind turns up
const FLY = 0, SHUT = 1, WET = 2, HELD = 3, TOSSED = 4;
const INK = '#1c2350', CUT = '"Bumber Cut", "Arial Black", sans-serif', HUES = ['#4aa56c', '#f9c440', '#5b84da', '#ff8746', '#c96ab8', '#43c6b4'];
const DRY = '.bill, main h2, .story, .after, .lead, .card p, .cols';             // what people are reading: umbrellas are brought up to go round it
const SOUNDS = ['fire', 'fwip', 'splash', 'tongue', 'bank', 'ribbit', 'hop', 'heart'];

const rand = (a, b) => a + Math.random() * (b - a), clamp = (v, a, b) => Math.min(b, Math.max(a, v)), pick = list => list[Math.random() * list.length | 0];
const part = (ctx, art, x, y, w, h, at, size, turn = 0, sx = 1, sy = sx) => { ctx.save(); ctx.translate(at[0], at[1]); if (turn) ctx.rotate(turn); ctx.scale(sx, sy); ctx.drawImage(art, x, y, w, h, -size / 2, -size / 2, size, size); ctx.restore(); };

export class Weather {
  /** count: how many are home already, kinds: how many of each. onHome(kind) is called for every one that is brought back, place puts the parts into the page. */
  constructor({ count = 0, kinds = [], onHome = () => {}, place }) {
    Object.assign(this, { count, kinds, onHome, place, on: false, up: 0, rise: false, t: 0, flock: [], boots: [], bits: [], words: [], rings: [], rain: [], aim: -.7, want: -.7, kick: 0, bump: 0, redAt: 30, sound: null, box: { x: 0, y: 0, w: 1, h: 1 } });
    this.frog = { x: 0, dir: -1, mode: 'home', t: 0, stack: [], pose: SIT, blink: 2, hop: 0, joy: 0 };
    this.canvas = Object.assign(document.createElement('canvas'), { className: 'weather' }); this.canvas.setAttribute('aria-hidden', 'true'); this.ctx = this.canvas.getContext('2d');
    this.gun = Object.assign(document.createElement('button'), { className: 'gun', type: 'button', innerHTML: '<img src="img/toy/wellington.webp" width="620" height="358" alt="">' }); this.gun.setAttribute('aria-label', 'Fire a boot'); this.barrel = this.gun.firstChild;
    this.stand = Object.assign(document.createElement('div'), { className: 'stand', innerHTML: '<img src="img/toy/stand.webp" width="560" height="838" alt=""><div class="flaps" aria-hidden="true"></div>' });
    this.news = Object.assign(document.createElement('p'), { className: 'sr' }); this.news.setAttribute('role', 'status');
    this.flaps = this.stand.lastChild; this.art = new Image(); this.pad = Object.assign(new Image(), { src: 'img/toy/lilypad.webp' }); this.tick = this.tick.bind(this);

    this.gun.addEventListener('click', e => { e.stopPropagation(); this.fire(); });
    addEventListener('click', e => { if (this.on && !e.defaultPrevented && !e.target.closest('a, button, video, input, summary, kbd') && !String(getSelection())) this.tap(e.clientX, e.clientY); });
    addEventListener('pointermove', e => { if (e.pointerType === 'mouse') this.look(e.clientX, e.clientY); }, { passive: true });
    addEventListener('resize', () => this.size()); addEventListener('load', () => this.read()); document.addEventListener('visibilitychange', () => this.wake());
    this.top = scrollY; addEventListener('scroll', () => { const d = scrollY - this.top; this.top = scrollY; if (scrollY > innerHeight * .45) this.rise = true; for (const u of this.flock) if (u.mode === FLY) u.y -= clamp(d * .22 * u.size, -60, 60); }, { passive: true });
  }

  async start() {
    if (!this.art.src) { this.art.src = 'img/toy/toy.webp'; this.place(this.gun, this.stand, this.canvas, this.news); await this.art.decode(); }
    this.on = true; for (const el of [this.canvas, this.stand, this.gun]) el.hidden = false;
    this.size(); this.show(); this.was = 0; this.wake();
  }
  stop() { this.on = false; for (const el of [this.canvas, this.stand, this.gun]) el.hidden = true; }
  wake() { if (this.on && !document.hidden && !this.awake) { this.awake = true; this.was = 0; requestAnimationFrame(this.tick); } }

  size() {
    const w = innerWidth, h = innerHeight, d = Math.min(devicePixelRatio || 1, w * h > 1e6 ? 1.5 : 2); this.W = w; this.H = h; this.canvas.width = w * d; this.canvas.height = h * d; this.ctx.setTransform(d, 0, 0, d, 0, 0);
    this.deep = w < 620 ? 40 : clamp(h * .08, 38, 74); this.U = clamp(w * .082, 84, 126) * (h < 500 ? .8 : 1); this.F = clamp(w * .15, 118, 216) * (h < 500 ? .75 : 1);
    this.rain = Array.from({ length: clamp(w * h / 15000, 24, 110) | 0 }, () => ({ x: rand(0, w), y: rand(-h, h), v: rand(700, 1150), l: rand(14, 34), pale: Math.random() < .5 }));
    this.box = { w: this.gun.offsetWidth, h: this.gun.offsetHeight, x: this.gun.offsetLeft, y: this.gun.offsetTop }; const s = this.stand; this.tub = { x: s.offsetLeft + s.offsetWidth * .52, y: s.offsetTop + s.offsetHeight * .63, w: s.offsetWidth }; this.home = s.offsetLeft - this.F * .2; if (this.frog.mode === 'home') this.frog.x = this.home; this.read();
  }
  /** Where the words are on the page. What is too close together to fly between counts as one. */
  read() {
    this.dry = []; for (const { x, y, width, height } of [...document.querySelectorAll(DRY)].map(e => e.getBoundingClientRect()).filter(b => b.width).sort((a, b) => a.y - b.y)) {
      const b = { x, y: y + this.top, right: x + width, end: y + this.top + height }, last = this.dry.at(-1);
      if (last && b.y - last.end < this.U) Object.assign(last, { x: Math.min(last.x, b.x), right: Math.max(last.right, b.right), end: Math.max(last.end, b.end) }); else this.dry.push(b);
    }
  }
  /** Where an umbrella would like to be: at its own height, or above or below the words that are in its way. */
  polite(u) {
    const r = this.U * .5 * u.size + 6, off = 8 + u.rest % 30; for (const b of this.dry) {
      const y = b.y - this.top, end = b.end - this.top; if (u.x < b.x - r * 3 || u.x > b.right + r || u.y < y - r || u.y > end + r) continue;
      return y > r * 1.6 && (u.y - y < end - u.y || end + r > this.sea) ? Math.max(y - r - off, r * .8) : end + r + off;
    }
    return u.rest;
  }
  get sea() { return this.H - this.deep * this.up; }
  get pivot() { return [this.box.x + this.box.w * .2, this.box.y + this.box.h * .62 + (1 - this.up) * 320]; }
  get speed() { return 1 + Math.min(this.count, 160) / 32; }
  get burst() { return 1 + Math.min(5, this.count / 18 | 0); }

  // ---------------------------------------------------------------- you
  look(x, y) { const [px, py] = this.pivot; this.want = clamp(Math.atan2(y - py, Math.max(x - px, 1)), -1.52, .12); }
  tap(x, y) {
    const f = this.frog; if (f.mode === 'home' && this.up > .9 && Math.abs(x - f.x) < this.F * .3 && y > this.sea - this.F * .6) { f.joy = 1; this.play('heart'); this.play('ribbit'); for (let i = 0; i < 4; i++) this.bits.push({ heart: true, x: f.x + rand(-26, 26), y: this.sea - this.F * .45, vx: rand(-24, 24), vy: rand(-90, -50), t: 1.3, spin: 0, turn: 0 }); return; }
    let best = this.count < 8 ? 480 : 190, to = null;                        // the first few are on the house
    for (const u of this.flock) if (u.mode === FLY) { const d = Math.hypot(u.x - x, u.y - y); if (d < best) { best = d; to = u; } } this.shoot(to, x, y);
  }
  /** From the keyboard: somebody else does the aiming. */
  fire() { const [px, py] = this.pivot; let best = 1e9, to = null; for (const u of this.flock) if (u.mode === FLY && u.x > 20 && u.x < this.W - 20) { const d = Math.hypot(u.x - px, u.y - py) + (u.kind === RED ? 900 : 0); if (d < best) { best = d; to = u; } } this.shoot(to, this.W * .5, this.H * .3); }
  shoot(u, x, y) {
    this.rise = true; const [px, py] = this.pivot, reach = this.box.w * .8;
    const time = clamp(Math.hypot((u ? u.x : x) - px, (u ? u.y : y) - py) / 2100, .1, .42); if (u) { x = u.x + u.vx * time; y = u.y; }
    this.look(x, y); this.aim = this.want; const mx = px + Math.cos(this.aim) * reach, my = py + Math.sin(this.aim) * reach;
    for (let i = 0; i < this.burst; i++) { const r = i * 24; this.boots.push({ x0: mx, y0: my, x, y, x1: x + rand(-r, r), y1: y + rand(-r, r), t: -i * .018, T: time, hue: Math.random() * 6 | 0, turn: rand(0, 6), spin: rand(9, 17) * pick([-1, 1]), hits: 0 }); }
    this.kick = 1; this.puff(mx, my); this.play('fire', rand(.94, 1.06)); this.say('thoonk', mx + 20, my - 26, '#ffe27a', .75);
  }
  puff(x, y) { for (let i = 0; i < 7; i++) this.bits.push({ puff: rand(7, 15), x, y, vx: Math.cos(this.aim) * rand(30, 190) + rand(-50, 50), vy: Math.sin(this.aim) * rand(30, 190) + rand(-50, 50), t: rand(.3, .55), spin: 0, turn: 0 }); this.rings.push({ star: true, x, y, t: 0, T: .13, r: this.box.w * .2 }); }

  // ---------------------------------------------------------------- them
  spawn(first) {
    let top = 0; while (top < 11 && MEET[top + 1] <= this.count) top++; const red = this.count >= 10 && this.redAt < 0; if (red) this.redAt = rand(35, 70);
    const size = red ? 1.15 : rand(.74, 1.1), y = red ? this.H * rand(.14, .24) : rand(.12, .6) * this.H, newest = MEET[top] > this.count - 4;
    this.flock.push({ kind: red ? RED : newest && Math.random() < .5 ? top : Math.random() * (top + 1) | 0, mode: FLY, size, x: first ? rand(.05, .95) * this.W : -this.U, y, rest: y, vx: red ? 120 : rand(26, 62) * (this.W < 700 ? .7 : 1), vy: 0, turn: 0, spin: 0, f: 0, p: rand(0, 6), t: 0 });
    if (first) { const u = this.flock.at(-1); u.y = this.polite(u); }
  }
  knock(u, dir) {
    if (u.kind === RED) { if (u.t <= 0) { u.vy = -520; u.vx += 60; u.t = 1.2; this.say(pick(['missed', 'too quick', 'not yet']), u.x, u.y + 40, '#ff9f8c'); } return false; }
    u.mode = SHUT; u.vy = -rand(170, 290); u.vx = dir * rand(20, 90); u.spin = dir * rand(5, 9); this.rings.push({ star: true, x: u.x, y: u.y, t: 0, T: .16, r: this.U * .62 });
    for (let i = 0; i < 6; i++) this.bits.push({ drop: rand(2, 4.5), x: u.x, y: u.y, vx: rand(-190, 190), vy: rand(-240, 20), t: .6, spin: 0, turn: 0 }); return true;
  }
  splash(x, big) { this.rings.push({ x, y: this.sea, t: 0, T: big ? .9 : .45, r: big ? 58 : 13 }); if (big) for (let i = 0; i < 11; i++) this.bits.push({ drop: rand(2, 5.5), x: x + rand(-12, 12), y: this.sea, vx: rand(-110, 110), vy: rand(-330, -110), t: .8, spin: 0, turn: 0 }); }
  say(text, x, y, hue, size = 1) { this.words.push({ text, x: clamp(x, 60, this.W - 60), y: Math.max(y, 40), hue, size, t: 0, turn: rand(-.16, .16) }); }

  flockTick(dt) {
    const want = clamp((this.W * this.H) ** .5 / 330 + this.count / 24, 2, this.W < 700 ? 5 : 9) | 0; this.redAt -= dt; let flying = 0; for (const u of this.flock) if (u.mode === FLY) flying++;
    if (flying < want && (this.next = (this.next ?? 0) - dt) < 0) { this.spawn(); this.next = rand(.3, 1.3) / Math.sqrt(this.speed); }
    for (let i = this.flock.length - 1; i >= 0; i--) {
      const u = this.flock[i]; u.p += dt; if (u.mode !== HELD && u.f < (u.mode === FLY ? 0 : 1)) u.f = Math.min(1, u.f + dt * 8);
      if (u.mode === FLY) { u.t -= dt; const gust = 1 + Math.sin(this.t * .4) * .35; u.x += u.vx * gust * dt; u.vy *= Math.exp(-2.4 * dt); const to = this.polite(u); u.y += (u.vy + clamp((to - u.y) * (to === u.rest ? .5 : 1.8), -150, 150) + Math.sin(u.p * 1.5) * 13) * dt; u.turn = .16 + Math.sin(u.p * 1.15) * .17 + u.vy * .0006; if (u.x > this.W + this.U) this.flock.splice(i, 1); }
      else if (u.mode === SHUT) { u.vy += 940 * dt; u.x = clamp(u.x + u.vx * dt, 24, this.W - 24); u.y += u.vy * dt; u.turn += (u.vy < 0 ? u.spin : (Math.PI * Math.sign(u.spin) - u.turn) * 7) * dt; if (u.y > this.sea - 6 && this.up > .5) { u.mode = WET; u.y = this.sea; u.t = 0; u.turn = Math.PI * Math.sign(u.spin) + .2; this.splash(u.x, true); this.play('splash', rand(.9, 1.15)); } }
      else if (u.mode === WET) { u.t += dt; u.x += 7 * dt; const k = Math.exp(-u.t * 3); u.y = this.sea - this.U * .04 + Math.sin(u.t * 9) * 12 * k + Math.sin(u.p * 1.7) * 2; u.turn = Math.PI * Math.sign(u.spin) + Math.sin(u.p * 1.4) * .13 + Math.sin(u.t * 11) * .4 * k; if (u.x > this.W - 20) u.x = this.W - 20; }
      else if (u.mode === TOSSED) { u.t += dt * 2.7; const k = Math.min(1, u.t); u.x = u.x0 + (this.tub.x - u.x0) * k; u.y = u.y0 + (this.tub.y - u.y0) * k - Math.sin(k * Math.PI) * this.tub.w * .95; u.turn = u.from + (Math.PI - u.from) * k + k * 6.283; if (k === 1) { this.flock.splice(i, 1); this.bank(u); } }
    }
  }
  bank(u) {
    this.count++; this.kinds[u.kind] = (this.kinds[u.kind] ?? 0) + 1; this.bump = 1; this.show(); this.play('bank', 1 + Math.min(.5, this.run++ * .06)); this.onHome(u.kind);
    for (let i = 0; i < 4; i++) this.bits.push({ button: Math.random() * 2 | 0, x: this.tub.x, y: this.tub.y, vx: rand(-190, 60), vy: rand(-420, -230), t: 1.4, spin: rand(-9, 9), turn: 0 });
    clearTimeout(this.tell); this.tell = setTimeout(() => { this.news.textContent = `${this.count} ${this.count === 1 ? 'umbrella' : 'umbrellas'} home.`; }, 1800);
  }
  show() {
    const n = this.W < 700 ? 4 : 5, text = String(this.count).slice(-n).padStart(n); while (this.flaps.children.length < n) this.flaps.append(document.createElement('span')); while (this.flaps.children.length > n) this.flaps.lastChild.remove();
    [...this.flaps.children].forEach((el, i) => { if (el.textContent === text[i]) return; el.classList.remove('flip'); void el.offsetWidth; el.classList.add('flip'); setTimeout(() => { el.textContent = text[i]; }, 100); });
  }

  // ---------------------------------------------------------------- the frog
  frogTick(dt) {
    const f = this.frog, s = this.speed; f.t += dt; f.joy = Math.max(0, f.joy - dt * .8); if (this.up < .9) return;
    const next = () => { let best = null, far = 1e9; for (const u of this.flock) if (u.mode === WET && u.t > .25) { const d = Math.abs(u.x - f.x); if (d < far) { far = d; best = u; } } return best; };
    if (f.mode === 'home') { f.blink -= dt; if (f.blink < -.14) f.blink = rand(1.5, 5); f.pose = f.joy > 0 || f.blink < 0 ? SMILE : SIT; f.dir = -1; f.y = 0; if (f.mark = next()) this.leap(f.mark.x); }
    else if (f.mode === 'crouch') { f.pose = CROUCH; if (f.t > .09 / s) { f.mode = 'air'; f.t = 0; this.play('hop', rand(.9, 1.15) * (1 + s * .03), .5); if (s > 3.5) { this.rings.push({ x: f.x, y: this.sea, t: 0, T: .35, r: 70 }); } } }
    else if (f.mode === 'air') { const k = Math.min(1, f.t * s / .5); f.x = f.from + (f.to - f.from) * k; f.y = Math.sin(k * Math.PI) * f.high; f.pose = k < .62 ? LEAP : FALL; if (k === 1) { f.y = 0; this.splash(f.x); this.arrive(next); } }
    else if (f.mode === 'lick') {
      const k = f.t * s / .34, u = f.mark; f.pose = GULP; f.dir = u.x < f.x ? -1 : 1; f.tongue = k < .45 ? k / .45 : Math.max(0, 1 - (k - .45) / .55);
      if (k >= .45 && u.mode === WET) { u.mode = HELD; f.stack.push(u); } if (k >= 1) { f.tongue = 0; f.mark = f.stack.length < 9 ? next() : null; this.leap(f.mark ? f.mark.x : this.home); }
    } else if (f.mode === 'give') { f.pose = f.stack.length ? SIT : SMILE; f.dir = 1; if (f.t > .1 / Math.sqrt(s)) { f.t = 0; const u = f.stack.pop(); if (u) Object.assign(u, { mode: TOSSED, t: 0, x0: u.x, y0: u.y, from: u.turn }); else { f.mode = 'home'; f.joy = .6; } } }
  }
  leap(x) { const f = this.frog, step = clamp(this.W * .2, 110, 270), gap = x - f.x - Math.sign(x - f.x) * (x === this.home ? 0 : this.F * .42); if (Math.abs(gap) < 12) { this.arrive(() => null); return; } f.mode = 'crouch'; f.t = 0; f.dir = gap < 0 ? -1 : 1; f.from = f.x; f.to = f.x + clamp(gap, -step, step); f.high = 24 + Math.abs(f.to - f.x) * .34; }
  arrive() {
    const f = this.frog; f.t = 0; if (f.mark?.mode === WET) { if (Math.abs(f.mark.x - f.x) < this.F * .62) { f.mode = 'lick'; this.play('tongue', rand(.95, 1.1)); this.say('thlip', f.x, this.sea - this.F * .6, '#ff9fb2', .7); } else this.leap(f.mark.x); }
    else if (Math.abs(f.x - this.home) > 14) this.leap(this.home); else if (f.stack.length) { f.mode = 'give'; this.run = 0; } else f.mode = 'home';
  }

  // ---------------------------------------------------------------- every frame
  tick(now) {
    if (!this.on || document.hidden) { this.awake = false; return; } const dt = this.was ? Math.min(.05, (now - this.was) / 1000) : .016; this.was = now; this.t += dt;
    if (this.t < .05 && !this.flock.length) for (let i = 0; i < (this.W < 700 ? 2 : 4); i++) this.spawn(true);
    if (this.rise && !this.up) document.body.classList.add('wet'); const up = this.up; this.up += ((this.rise ? 1 : 0) - this.up) * (1 - Math.exp(-3.2 * dt)); if (this.up > .998) this.up = 1; if (up !== this.up) this.stand.style.setProperty('--up', this.up);
    this.aim += (this.want - this.aim) * (1 - Math.exp(-11 * dt)); this.kick *= Math.exp(-11 * dt); this.bump *= Math.exp(-8 * dt);
    const pose = [this.aim, this.kick, this.bump, this.up].map(v => v.toFixed(3)).join(); if (pose !== this.pose) { this.pose = pose; this.barrel.style.rotate = `${this.aim - this.kick * .12}rad`; this.barrel.style.translate = `${-Math.cos(this.aim) * this.kick * 26}px ${(1 - this.up) * 320 - Math.sin(this.aim) * this.kick * 26}px`; this.stand.style.scale = `${1 + this.bump * .05} ${1 - this.bump * .07}`; }
    for (const b of this.boots) this.bootTick(b, dt); this.boots = this.boots.filter(b => !b.gone); this.flockTick(dt); this.frogTick(dt);
    for (const b of this.bits) { b.t -= dt; if (!b.puff) b.vy += (b.heart ? -20 : 900) * dt; else { b.vx *= Math.exp(-5 * dt); b.vy *= Math.exp(-5 * dt); } b.x += b.vx * dt; b.y += b.vy * dt; b.turn += b.spin * dt; } this.bits = this.bits.filter(b => b.t > 0 && b.y < this.sea + 8);
    for (const w of this.words) w.t += dt; this.words = this.words.filter(w => w.t < .8); for (const r of this.rings) r.t += dt; this.rings = this.rings.filter(r => r.t < r.T);
    this.draw(dt); requestAnimationFrame(this.tick);
  }
  bootTick(b, dt) {
    b.t += dt; if (b.t < 0) return; b.turn += b.spin * dt;
    if (!b.free) { const k = Math.min(1, b.t / b.T), x = b.x, y = b.y; b.x = b.x0 + (b.x1 - b.x0) * k; b.y = b.y0 + (b.y1 - b.y0) * k; if (k === 1) { b.free = true; b.vx = (b.x1 - b.x0) / b.T * .5; b.vy = (b.y1 - b.y0) / b.T * .5; } else if (b.t > dt) { b.vx = (b.x - x) / dt; b.vy = (b.y - y) / dt; } }
    else { b.vy += 1300 * dt; b.x += b.vx * dt; b.y += b.vy * dt; if (b.y > this.sea || b.x < -90 || b.x > this.W + 90) { if (b.y > this.sea && b.x > 0 && b.x < this.W) { this.splash(b.x); } b.gone = true; } }
    if (b.hits < 3) for (const u of this.flock) if (u.mode === FLY && Math.hypot(u.x - b.x, u.y - b.y) < this.U * (u.kind === RED ? .8 : .46) * u.size && this.knock(u, Math.sign(b.vx || 1))) {
      b.hits++; this.play('fwip', rand(.92, 1.12)); this.say('fwip', u.x, u.y - 44, '#9fe0dd'); if (!b.free) { b.free = true; b.vx *= .16; b.vy = -rand(190, 330); b.spin *= -1.2; } break;
    }
  }

  draw() {
    const { ctx: c, W, H, art, U, F, t } = this, sea = this.sea, f = this.frog; c.clearRect(0, 0, W, H);
    for (const pale of [true, false]) { c.beginPath(); for (const d of this.rain) if (d.pale === pale) { d.y += d.v / 60; d.x += d.v * .0021; if (d.y > sea) { if (this.up > .5 && Math.random() < .3) this.rings.push({ x: d.x, y: sea + 3, t: 0, T: .4, r: 8 }); d.y = rand(-90, -20); d.x = rand(-60, W); } c.moveTo(d.x, d.y); c.lineTo(d.x - d.l * .13, d.y - d.l); } c.strokeStyle = pale ? '#ffffff73' : '#3f638a52'; c.lineWidth = 1.5; c.stroke(); }
    const brolly = u => part(c, art, u.kind * CELL, Math.round(u.f * 3) * CELL, CELL, CELL, [u.x, u.y], U * u.size * (1 + u.f * .22), u.turn);
    for (const u of this.flock) if (u.mode === FLY || u.mode === SHUT) brolly(u);
    for (const b of this.boots) if (b.t >= 0) part(c, art, b.hue * SMALL, 4 * CELL + FROG, SMALL, SMALL, [b.x, b.y], U * .5, b.turn);
    for (const u of this.flock) if (u.mode === WET || u.mode === TOSSED) brolly(u);
    if (this.up > .01) { this.drawFrog(c, f, F, sea); this.drawSea(c, sea, t, W, H); }
    for (const r of this.rings) { const k = r.t / r.T; if (r.star) { c.beginPath(); for (let i = 0; i < 20; i++) { const a = i * .314 + r.x, q = r.r * (i % 2 ? .42 : 1) * (.55 + k * .6); c.lineTo(r.x + Math.cos(a) * q, r.y + Math.sin(a) * q); } c.closePath(); c.fillStyle = k < .5 ? '#fffbe9' : '#ffe27a'; c.fill(); c.lineWidth = 3; c.strokeStyle = INK; c.stroke(); } else { c.globalAlpha = 1 - k; c.beginPath(); c.ellipse(r.x, r.y, r.r * (.2 + k), r.r * .2 * (.2 + k), 0, 0, 7); c.lineWidth = 2; c.strokeStyle = '#eafcf7'; c.stroke(); c.globalAlpha = 1; } }
    for (const b of this.bits) {
      if (b.button !== undefined) part(c, art, (6 + b.button) * SMALL, 4 * CELL + FROG, SMALL, SMALL, [b.x, b.y], 62, b.turn); else if (b.heart) { c.globalAlpha = Math.min(1, b.t * 2); c.save(); c.translate(b.x, b.y); c.beginPath(); c.moveTo(0, 9); c.bezierCurveTo(-17, -3, -8, -15, 0, -6); c.bezierCurveTo(8, -15, 17, -3, 0, 9); c.fillStyle = '#ef6a55'; c.fill(); c.lineWidth = 2.5; c.strokeStyle = INK; c.stroke(); c.restore(); c.globalAlpha = 1; }
      else { c.beginPath(); c.arc(b.x, b.y, (b.puff ?? b.drop) * Math.min(1, b.t * 4), 0, 7); c.fillStyle = b.puff ? '#fffaf0' : '#bfe6ea'; c.fill(); c.lineWidth = b.puff ? 2.5 : 1.5; c.strokeStyle = INK; c.stroke(); }
    }
    c.textAlign = 'center'; c.lineJoin = 'round'; for (const w of this.words) { const k = w.t / .8, s = Math.min(1, k * 9) * (1 + Math.max(0, .25 - k) * .8) * w.size; c.save(); c.globalAlpha = Math.min(1, (1 - k) * 3); c.translate(w.x, w.y - k * 26); c.rotate(w.turn); c.scale(s, s); c.font = `34px ${CUT}`; c.lineWidth = 9; c.strokeStyle = INK; c.strokeText(w.text, 0, 0); c.fillStyle = w.hue; c.fillText(w.text, 0, 0); c.restore(); }
  }
  drawFrog(c, f, F, sea) {
    const pw = F * .72, dip = Math.sin(this.t * 1.6) * 1.5 + (f.mode === 'home' ? 0 : -2); if (this.pad.complete) c.drawImage(this.pad, this.home - pw * .52, sea - pw * .2 + dip, pw, pw * .433);
    const y = sea + 5 - (f.y ?? 0) + (f.mode === 'home' ? Math.sin(this.t * 1.6) * 1.5 : 0), air = f.mode === 'air', joy = f.joy > 0 ? Math.abs(Math.sin(f.joy * 14)) * f.joy * 12 : 0, squash = f.mode === 'crouch' ? .92 : 1 + joy * .004;
    if (air && this.speed > 3) { c.strokeStyle = '#fffbe9b0'; c.lineWidth = 3; c.beginPath(); for (let i = 0; i < 4; i++) { const yy = y - F * (.12 + i * .1); c.moveTo(f.x - f.dir * F * .4, yy); c.lineTo(f.x - f.dir * F * (.6 + this.speed * .1), yy + 8); } c.stroke(); }
    if (f.tongue > 0 && f.mark) { const u = f.mark, mx = f.x + f.dir * F * .11, my = y - F * .3, tx = mx + (u.x - mx) * f.tongue, ty = my + (sea - 14 - my) * f.tongue; if (u.mode === HELD) { u.x = tx; u.y = ty; } c.beginPath(); c.moveTo(mx, my); c.quadraticCurveTo((mx + tx) / 2, my - 22, tx, ty); c.lineCap = 'round'; c.lineWidth = 12; c.strokeStyle = INK; c.stroke(); c.lineWidth = 7.5; c.strokeStyle = '#f27c93'; c.stroke(); c.beginPath(); c.arc(tx, ty, 7, 0, 7); c.fillStyle = '#f27c93'; c.fill(); }
    c.save(); c.translate(f.x, y - joy); c.scale(f.dir / squash, squash); c.drawImage(this.art, f.pose * FROG, 4 * CELL, FROG, FROG, -F * FOOT.x, -F * FOOT.y, F, F); c.restore();
    f.stack.forEach((u, i) => { if (f.tongue > 0 && u === f.mark) return; u.x = f.x - f.dir * F * (air ? .1 : .02) + Math.sin(this.t * 7 + i) * i; u.y = y - F * ((air ? .4 : .5) + i * .07) - joy; u.turn = Math.PI / 2 * (i % 2 ? 1 : -1) + Math.sin(this.t * 6 + i) * .04; u.f = 1; part(c, this.art, u.kind * CELL, 3 * CELL, CELL, CELL, [u.x, u.y], this.U * 1.15, u.turn); });
  }
  drawSea(c, sea, t, W, H) {
    const wave = x => sea + Math.sin(x * .013 + t * 1.3) * 3 + Math.sin(x * .031 - t * 1.9) * 1.6; c.beginPath(); c.moveTo(0, H); for (let x = 0; x <= W + 12; x += 12) c.lineTo(x, wave(x)); c.lineTo(W, H); c.closePath();
    const g = c.createLinearGradient(0, sea, 0, H); g.addColorStop(0, '#5fa8ada8'); g.addColorStop(.3, '#357389cc'); g.addColorStop(1, '#1b4560f2'); c.fillStyle = g; c.fill();
    c.beginPath(); for (let x = 0; x <= W + 12; x += 12) c.lineTo(x, wave(x)); c.lineWidth = 3; c.strokeStyle = '#f1fff6d9'; c.stroke();
    c.beginPath(); for (let i = 0; i < W / 130; i++) { const x = (i * 173 + t * 14 + Math.sin(i * 7) * 60) % (W + 80) - 40, y = sea + 13 + (i * 37 % 100) / 100 * (this.deep - 22), l = 13 + i * 29 % 24; c.moveTo(x, y); c.quadraticCurveTo(x + l / 2, y - 4, x + l, y); } c.lineWidth = 2; c.lineCap = 'round'; c.strokeStyle = '#e3fbf55e'; c.stroke();
  }

  // ---------------------------------------------------------------- noise, only when asked for
  async hear(on) {
    if (!on) { this.sound?.ctx.suspend(); this.loud = false; return; } this.loud = true;
    if (!this.sound) { const ctx = new AudioContext(), clips = {}; this.sound = { ctx, clips }; await Promise.all(SOUNDS.map(async n => { try { clips[n] = await ctx.decodeAudioData(await (await fetch(`media/sound/${n}.mp3`)).arrayBuffer()); } catch { /* then it is a quiet one */ } })); }
    if (this.loud) { await this.sound.ctx.resume(); this.play('ribbit'); }
  }
  play(name, rate = 1, gain = .8) { const s = this.sound; if (!this.loud || !s?.clips[name]) return; const n = s.ctx.createBufferSource(), g = s.ctx.createGain(); n.buffer = s.clips[name]; n.playbackRate.value = rate; g.gain.value = gain; n.connect(g).connect(s.ctx.destination); n.start(); }
}
