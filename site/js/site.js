// Everything here is extra. Without it the page is a page.
import { Weather } from './toy.js';

const $ = (q, el = document) => el.querySelector(q), $$ = (q, el = document) => [...el.querySelectorAll(q)], still = matchMedia('(prefers-reduced-motion: reduce)').matches, KEY = 'bumbershooter-page';
const load = () => { try { return JSON.parse(localStorage.getItem(KEY)) ?? {}; } catch { return {}; } }, save = more => { saved = { ...saved, ...more }; try { localStorage.setItem(KEY, JSON.stringify(saved)); } catch { /* private window, fine */ } };
let saved = load();
const make = (html) => { const t = document.createElement('template'); t.innerHTML = html.trim(); return t.content.firstChild; };

// ---------------------------------------------------------------- the weather and its two switches
const sky = new Weather({ count: saved.count ?? 0, kinds: saved.kinds ?? [], place: (...parts) => valves.after(...parts), onHome(kind) { save({ count: sky.count, kinds: sky.kinds }); stamp(kind, true); $('#forget').hidden = false; $('.hint').hidden = true; } });
const film = $('.hero .film'), loops = $$('.loop'), seen = new WeakSet(); let weather = saved.rain ?? !still;

const valves = make(`<div class="valves" role="group" aria-label="Weather">
  <a class="valve go" href="play/"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 3.5 20 12 6.3 20.5Z"/></svg><span>Play</span></a>
  <button class="valve" id="noise" type="button" aria-pressed="false"><svg viewBox="0 0 24 24" aria-hidden="true"><path class="y" d="M3 9h4l6-5v16l-6-5H3Z"/><path class="off x" d="m17 9 5 6m0-6-5 6"/><path class="yes" d="M17 8q3 4 0 8m3-11q5 7 0 14"/></svg><span>Sound</span></button>
  <button class="valve" id="rain" type="button"><svg viewBox="0 0 24 24" aria-hidden="true"><path class="f" d="M12 2q8 10 8 14a8 7 0 0 1-16 0Q4 12 12 2Z"/><path class="x" d="M3 21 21 4"/></svg><span></span></button></div>`);
$('.hero').after(valves);

function setRain(on, tell) {
  weather = on; const b = $('#rain'), text = on ? 'Stop the weather' : 'Let it rain'; $('span', b).textContent = text; b.setAttribute('aria-label', text); $('.x', b).style.display = on ? '' : 'none'; $('#noise').hidden = !on; $('.hint').hidden = !on || sky.count > 0;
  document.body.classList.toggle('calm', !on); if (on) sky.start(); else sky.stop(); if (on) film.play().catch(() => {}); else film.pause(); for (const v of loops) if (on && seen.has(v)) v.play().catch(() => {}); else v.pause(); if (tell) save({ rain: on });
}
$('#rain').addEventListener('click', () => setRain(!weather, true));
$('#noise').addEventListener('click', e => { const b = e.currentTarget, on = b.getAttribute('aria-pressed') !== 'true'; b.setAttribute('aria-pressed', on); noise(on); sky.hear(on); });
const noise = on => { $('#noise .off').style.display = on ? 'none' : ''; $('#noise .yes').style.display = on ? '' : 'none'; $('#noise').setAttribute('aria-label', on ? 'Sound is on' : 'Sound is off'); }; noise(false);

if (matchMedia('(pointer: coarse)').matches) $('.hint span').textContent = 'Or tap the sky.';

// ---------------------------------------------------------------- what the frog has brought home is stamped on the plate
function stamp(kind, fresh) { const li = $(`[data-kind="${kind}"]`), n = sky.kinds[kind]; if (!li || !n) return; const s = $('.got', li) ?? li.appendChild(make('<span class="got"></span>')); s.textContent = `Got ${n}`; s.classList.remove('new'); if (fresh) { void s.offsetWidth; s.classList.add('new'); } }
sky.kinds.forEach((_, k) => stamp(k)); const forget = $('#forget'); forget.hidden = !sky.count;
forget.addEventListener('click', () => { sky.count = 0; sky.kinds = []; save({ count: 0, kinds: [] }); if (sky.on) sky.show(); $$('.got').forEach(s => s.remove()); forget.hidden = true; $('#top').scrollIntoView(); });

// ---------------------------------------------------------------- films play while somebody looks
new IntersectionObserver(es => { for (const e of es) { document.body.classList.toggle('past', !e.isIntersecting); if (!weather) continue; if (e.isIntersecting) film.play().catch(() => {}); else film.pause(); } }, { threshold: .12 }).observe($('.hero'));
let last = scrollY; addEventListener('scroll', () => { const d = scrollY - last; if (Math.abs(d) < 8) return; last = scrollY; document.body.classList.toggle('down', d > 0 && scrollY > innerHeight); }, { passive: true });
const watch = new IntersectionObserver(es => { for (const e of es) { if (e.isIntersecting) { seen.add(e.target); if (weather && !navigator.connection?.saveData) e.target.play().catch(() => {}); } else { seen.delete(e.target); e.target.pause(); } } }, { threshold: .25 }); loops.forEach(v => watch.observe(v));

const trailer = $('#trailer'), roll = $('.roll-film'); trailer.controls = false; roll.hidden = false;
const drying = () => { roll.hidden = true; trailer.controls = false; $('.drying').hidden = false; };
roll.addEventListener('click', () => { roll.hidden = true; trailer.controls = true; trailer.play().catch(() => {}); trailer.focus(); });
$('source', trailer).addEventListener('error', drying); trailer.addEventListener('error', drying);
trailer.addEventListener('ended', () => { trailer.controls = false; trailer.load(); roll.hidden = false; });

// ---------------------------------------------------------------- the luggage label with your name on it
const ua = navigator.userAgent, os = /iPhone|iPad/.test(ua) || /Mac/.test(ua) && navigator.maxTouchPoints > 1 ? 'ios' : /Android/.test(ua) ? 'android' : /Windows/.test(ua) ? 'windows' : /Mac/.test(ua) ? 'mac' : /Linux|X11/.test(ua) ? 'linux' : '', mine = os && $(`.tag[data-os="${os}"]`);
if (mine) { mine.classList.add('yours'); mine.append(make('<span class="yours-flag">Yours, by the look of it</span>')); }

setRain(weather);
