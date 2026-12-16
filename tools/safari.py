"""Opens the website and the browser version in Safari on a Mac and photographs them. Runs on a GitHub Mac: .github/workflows/safari.yml
   python3 tools/safari.py https://nearbycoder.github.io/bumbershooter/ OUTDIR      wants `sudo safaridriver --enable` and `safaridriver -p 4444` beforehand"""
import json, subprocess, sys, time, urllib.request

site, out = sys.argv[1], sys.argv[2]

def ask(method, path, body=None):
    r = urllib.request.Request('http://localhost:4444' + path, method=method, data=json.dumps(body if body is not None else {}).encode() if method == 'POST' else None, headers={'Content-Type': 'application/json'})
    try:
        return json.load(urllib.request.urlopen(r, timeout=120))['value']
    except urllib.error.HTTPError as e:
        raise SystemExit(f'{method} {path}: {e.read().decode()[:500]}')

s = '/session/' + ask('POST', '/session', {'capabilities': {'alwaysMatch': {'browserName': 'safari'}}})['sessionId']
run = lambda js, sort='sync': ask('POST', f'{s}/execute/{sort}', {'script': js, 'args': []})
def shot(name): subprocess.run(['screencapture', '-x', f'{out}/{name}.png'])      # the whole screen: Safari leaves the game out of the pictures it takes itself
FPS = 'const done=arguments[arguments.length-1];let n=0;const a=performance.now();(function go(){performance.now()-a>4000?done(Math.round(n/4)):(n++,requestAnimationFrame(go))})()'
try:
    ask('POST', s + '/window/rect', {'width': 1280, 'height': 800}); ask('POST', s + '/timeouts', {'script': 60000, 'pageLoad': 120000})
    print('browser:', run('return navigator.userAgent'))
    ask('POST', s + '/url', {'url': site}); time.sleep(4); shot('mac-home')
    print('home:', run("return document.readyState + ', films ' + [...document.querySelectorAll('video')].map(v => v.readyState + (v.paused ? ' paused' : ' playing')).join(', ')"), '|', run(FPS, 'async'), 'frames a second')
    for name, query in (('title', ''), ('play', '?stage=new%3Bplay%3Bwait%3D9%3Bfire%3D2')):
        ask('POST', s + '/url', {'url': site + 'play/' + query}); t = time.time(); up = False
        while time.time() - t < 150 and not up: time.sleep(1); up = run("const l=document.querySelector('#load'); return !l || l.classList.contains('gone')")
        print(f'{name}:', f'playing after {time.time() - t:.0f} s' if up else 'NEVER STARTED: ' + run('return document.body.innerText')[:300]); time.sleep(13); shot('mac-' + name)
        if not up: raise SystemExit(1)
        print('   ', run("const g=document.createElement('canvas').getContext('webgl2'), x=g&&g.getExtension('WEBGL_debug_renderer_info'); return g ? g.getParameter(x ? x.UNMASKED_RENDERER_WEBGL : g.RENDERER) : 'no WebGL 2'"), '|', run(FPS, 'async'), 'frames a second')
finally:
    ask('DELETE', s)
