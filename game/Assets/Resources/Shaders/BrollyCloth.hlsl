// The fourteen cloths, drawn by sums instead of textures so they are crisp in your hand and calm on the horizon.
// Everything is measured on the cloth itself in metres (for a canopy of radius 1): x across the panel, y down the rib.
#ifndef BROLLY_CLOTH_INCLUDED
#define BROLLY_CLOTH_INCLUDED

struct Cloth
{
    half3 col;      // dye, linear
    half3 emit;     // light of its own
    half thin;      // how much daylight comes through: 0 card, 1 silk, more = glass
    half gloss;
    half alpha;     // below 0.5 is a hole on opaque kinds, real transparency on the jellybell and your own
};

#define RGB(r, g, b) BLinear(half3(r, g, b) / 255.0h)
#define TAU 6.2831853

float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise(float2 p)
{
    float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}
// anti-aliased: 1 where d > 0
half Step(float d) { return saturate(d / max(fwidth(d), 1e-5) + 0.5); }
// a line of half width w along d = 0: never thinner than a pixel, paler instead
half Wire(float d, float w) { float a = max(fwidth(d), 1e-5), q = max(w, a * 0.5); return saturate((q - abs(d)) / a + 0.5) * saturate(w / q); }
// repeated lines, period p, that settle to their average when they get too fine to draw
half Wires(float x, float p, float w) { float d = abs(frac(x / p + 0.5) - 0.5) * p, a = max(fwidth(x), 1e-5); return lerp(saturate((max(w, a * 0.5) - d) / a + 0.5) * saturate(w / (a * 0.5)), 2 * w / p, saturate(a / p * 2.5 - 0.6)); }
// angle to the middle of the nearest of n sectors, and which one
float2 Sector(float angle, float n, float shift) { float a = angle * n / TAU + shift, i = floor(a); return float2((a - i - 0.5) * TAU / n, fmod(i + n * 4, n)); }

// little painted flower: returns petals, heart
half2 Flower(float2 p, float r, float petals, float turn) { float a = atan2(p.x, p.y) + turn, d = length(p); return half2(Step(r * (0.72 + 0.28 * cos(a * petals)) - d), Step(r * 0.27 - d)); }

struct At { float u, s, v, r, x, y, fine, angle, mid, panel, seed; int layer; half3 n, v3; };

#if defined(K0)         // Common Marigold
void Dye(At a, inout Cloth k)
{
    float petal = 1 - abs(a.u), hem = a.v - 0.925 - 0.014 * sin(a.u * 9 + a.mid * 5);
    k.col = lerp(RGB(206, 92, 10), RGB(250, 158, 18), smoothstep(0.04, 0.5, a.s + petal * 0.14));
    k.col = lerp(k.col, RGB(255, 198, 52), smoothstep(0.45, 0.95, a.s) * (0.35 + 0.65 * petal));
    float vein = abs(frac(a.u * 2.5) - 0.5) / 2.5 * a.r * 0.3927;
    k.col = lerp(k.col, RGB(214, 104, 12), Wire(vein, 0.006 * (1.15 - a.s)) * smoothstep(0.1, 0.3, a.s) * smoothstep(0.95, 0.5, a.s) * 0.65);
    half pale = Step(hem); k.col = lerp(k.col, RGB(255, 238, 196), pale); k.thin *= 1 - pale * 0.25;
    float heart = Step(0.135 - a.y + 0.012 * cos(a.angle * 16)); k.col = lerp(k.col, RGB(112, 52, 22), heart); k.thin *= 1 - heart * 0.6;
    float2 bite = float2(a.x - 0.05, a.y - 1.16);                                         // one in thirty is Mrs Plum's
    if (a.seed > 0.967 && a.panel == 1) k.alpha = Step(min(length(bite) - 0.19, min(length(bite - float2(0.15, 0.03)) - 0.13, length(bite + float2(0.16, -0.02)) - 0.13)));
}
#elif defined(K1)       // Pinstripe Gent
void Dye(At a, inout Cloth k)
{
    k.col = lerp(RGB(26, 36, 104), RGB(44, 66, 156), smoothstep(0.1, 1.0, a.s));
    k.col = lerp(k.col, RGB(246, 232, 204), Wires(a.x, 0.094, 0.0052) * step(a.v, 0.93) * lerp(0.95, 0.45, saturate(fwidth(a.x) * 30 - 0.3)));
    k.col = lerp(k.col, RGB(246, 232, 204), Wire(a.v - 0.94, 0.007));
    k.col = lerp(k.col, RGB(18, 24, 54), Step(a.v - 0.95) * 0.7);
    k.thin = 0.85; k.gloss = 0.6;
}
#elif defined(K2)       // Seaside Stripe
void Dye(At a, inout Cloth k)
{
    half odd = fmod(a.panel, 2); half3 teal = RGB(14, 142, 146), cream = RGB(252, 238, 208);
    if (a.layer == 2) { float strand = abs(frac(a.u * 7) - 0.5); k.col = RGB(246, 190, 74); k.alpha = Step(0.3 - 0.12 * a.v - strand); k.thin = 0.7; return; }
    if (a.layer == 1) odd = 1 - odd;
    float seam = (1 - abs(a.u)) * a.r * 0.3927;
    k.col = lerp(teal, cream, odd);
    if (a.layer == 0) k.col = lerp(k.col, lerp(cream, teal, odd), max(Wire(seam - 0.05, 0.008), Wire(seam - 0.082, 0.0045)) * step(0.14, a.s));
    if (a.layer == 1) { float hem = Wire(a.v - 0.88, 0.05); k.col = lerp(k.col, lerp(cream, teal, odd), hem); }
    k.thin = 1.05;
}
#elif defined(K3)       // Cocktail Sprig
void Dye(At a, inout Cloth k)
{
    k.col = lerp(RGB(232, 78, 148), RGB(255, 168, 196), smoothstep(0.05, 0.75, a.s));
    k.col *= 0.94 + 0.1 * Noise(float2(a.x * 40, a.y * 9));
    half3 wood = RGB(112, 56, 62), leaf = RGB(64, 148, 108), petal = RGB(255, 244, 240);
    float twig = a.y - 0.60 - 0.05 * sin(a.angle * 4 + 0.6); k.col = lerp(k.col, wood, Wire(twig, 0.011) * 0.9);
    float2 q = Sector(a.angle, 4, 0), w = Sector(a.angle, 8, 0.5), l = Sector(a.angle, 16, 0.2);
    float2 lp = float2(l.x * a.r, a.y - 0.60 - 0.07 * (fmod(l.y, 2) * 2 - 1)); lp = float2(lp.x * 0.8 + lp.y * 0.6, lp.y * 0.8 - lp.x * 0.6);
    k.col = lerp(k.col, leaf, Step(0.045 - length(lp * float2(1, 2.3))));
    half2 big = Flower(float2(q.x * a.r, a.y - 0.62), 0.185, 5, 0.3), small = Flower(float2(w.x * a.r, a.y - 0.86), 0.075, 5, w.y);
    k.col = lerp(k.col, lerp(petal, RGB(255, 214, 226), smoothstep(0.09, 0.19, length(float2(q.x * a.r, a.y - 0.62)))), big.x); k.col = lerp(k.col, RGB(214, 40, 120), big.y);
    k.col = lerp(k.col, RGB(255, 238, 190), small.x); k.col = lerp(k.col, RGB(230, 120, 60), small.y);
    k.col = lerp(k.col, RGB(38, 160, 160), Wire(a.v - 0.955, 0.012)); k.col = lerp(k.col, RGB(38, 160, 160), Wire(a.y - 0.2, 0.01));
    k.thin = 1.15; k.gloss = 0;
}
#elif defined(K4)       // Polka Dotty
void Dye(At a, inout Cloth k)
{
    k.col = lerp(RGB(40, 138, 220), RGB(96, 188, 244), smoothstep(0.0, 1.0, a.s));
    float row = clamp(round(a.y / 0.232), 1, 4), far = a.y - row * 0.232; float2 c = Sector(a.angle, row * 4, row * 0.5);
    k.col = lerp(k.col, RGB(255, 252, 244), Step(0.082 - length(float2(c.x * a.r, far))) * step(a.v, 0.95));
    k.col = lerp(k.col, RGB(255, 252, 244), Step(a.v - 0.955));
}
#elif defined(K5)       // Toadstool
void Dye(At a, inout Cloth k)
{
    if (a.layer == 1)
    {   // gills
        float g = abs(frac(a.angle * 48 / TAU) - 0.5) * 2, fine = saturate(fwidth(a.angle * 48 / TAU) * 2 - 0.5);
        k.col = lerp(lerp(RGB(206, 132, 176), RGB(255, 240, 220), g), RGB(250, 204, 210), fine); k.col = lerp(k.col, RGB(120, 46, 110), smoothstep(0.82, 1.0, a.v) * 0.8) * (0.6 + 0.4 * a.v); k.thin = 0.85; k.gloss = 0; k.emit = k.col * 0.07; return;
    }
    k.col = lerp(RGB(92, 26, 92), RGB(168, 62, 138), smoothstep(0.1, 1.0, a.s)); k.col = lerp(k.col, RGB(226, 150, 176), smoothstep(0.9, 1.0, a.v));
    float row = clamp(round(a.y / 0.25), 1, 5), count = row < 2 ? 4 : row < 3 ? 7 : row < 4 ? 9 : 10; float2 c = Sector(a.angle, count, row * 0.37);
    float h = Hash(float2(c.y, row)), size = 0.045 + 0.055 * h; float2 d = float2(c.x * a.r + (h - 0.5) * 0.09, a.y - row * 0.25 + (frac(h * 7) - 0.5) * 0.09);
    float lump = size * (1 + 0.12 * sin(atan2(d.x, d.y) * 3 + h * 20)) - length(d);
    k.col = lerp(k.col, k.col * 0.45, Step(lump + 0.016) * 0.7);
    k.col = lerp(k.col, lerp(RGB(206, 170, 160), RGB(255, 246, 222), smoothstep(-0.05, 0.03, -d.y + lump * 0.5)), Step(lump)); k.thin *= 1 - 0.5 * Step(lump);
    k.gloss = 0.7;
}
#elif defined(K6)       // Frilly Parasol
void Dye(At a, inout Cloth k)
{
    half3 ivory = RGB(255, 246, 228), lilac = RGB(186, 150, 224);
    if (a.layer > 0)
    {   // lace: x runs round the frill, v down it
        float n = a.layer == 1 ? 56 : 88, x = a.angle * n / TAU, q = a.v, e = fwidth(x) * 0.9; float2 c = float2(frac(x) - 0.5, frac(x + 0.5) - 0.5);
        float size = a.layer == 1 ? 1.6 : 1.5;
        float hole = length(float2(c.x, (q - 0.30) * size)) - 0.30; hole = min(hole, length(float2(c.y, (q - 0.62) * size)) - 0.17); hole = min(hole, length(float2(c.x, (q - 0.80) * size)) - 0.13);
        float edge = 1.0 - 0.13 * (1 - abs(c.y * 2)) - q;
        k.alpha = e > 0.55 ? Step(edge) : min(Step(hole + e * 0.25), Step(edge));
        k.col = lerp(ivory, lilac, saturate(Step(0.10 - q) + Step(q - 0.93 + 0.13 * (1 - abs(c.y * 2))))); k.thin = 0.8; return;
    }
    k.col = lerp(ivory, RGB(216, 190, 236), smoothstep(0.40, 0.95, a.s));
    float seam = (1 - abs(a.u)) * a.r * 0.3927; k.col = lerp(k.col, lilac, Step(0.016 - seam + 0.006 * sin(a.y * 60)));
    float2 f = float2(a.x, a.y - 0.40); half2 sprig = Flower(f, 0.06, 5, 0); k.col = lerp(k.col, RGB(112, 168, 130), Wire(a.x + 0.02 * sin(a.y * 18), 0.005) * step(0.42, a.y) * step(a.y, 0.56));
    k.col = lerp(k.col, lilac, sprig.x); k.col = lerp(k.col, RGB(250, 206, 110), sprig.y); k.thin = 0.72;
}
#elif defined(K7)       // Stormcap
// lightning down the cloth: x where it runs at height y, new every time it strikes
float Bolt(float y, float seed) { y *= 7; float i = floor(y), f = y - i; return lerp(Hash(float2(i, seed)), Hash(float2(i + 1, seed)), f) - 0.5; }
void Dye(At a, inout Cloth k)
{
    float2 q = float2(sin(a.angle), cos(a.angle)) * a.r; float puff = abs(Noise(q * 3.1 + 3) - 0.5) * 1.2 + abs(Noise(q * 7.5) - 0.5) * 0.6 + Noise(q * 19) * 0.12;
    k.col = lerp(RGB(72, 78, 168), RGB(24, 24, 78), smoothstep(0.08, 0.55, puff)); k.col = lerp(k.col, RGB(150, 158, 226), smoothstep(0.16, 0.10, puff) * (0.35 + 0.4 * a.s));
    float rag = a.v - 0.90 - 0.09 * (Noise(float2(a.angle * 9, 1.5)) * 1.3 - 0.35) - 0.03 * Noise(float2(a.angle * 34, 4)); k.alpha = Step(-rag);
    float beat = _BrollyTime * (0.35 + 0.1 * frac(a.panel * 0.618)) + a.seed * 7 + a.panel * 0.381, turn = floor(beat); beat -= turn;
    half strike = exp(-beat * 6) * (0.55 + 0.45 * step(0.45, frac(beat * 13))), seam = 1 - fmod(a.panel, 2);
    float seed = a.panel + turn * 3.1, main = a.x - Bolt(a.y, seed) * 0.34 * (0.25 + a.s), side = a.x - (Bolt(a.y, seed) + (a.y - 0.55) * 1.3 * (Hash(float2(seed, 1)) > 0.5 ? 1 : -1)) * 0.34 * (0.25 + a.s);
    half line0 = max(Wire(main, 0.013 * (1.25 - a.s)), Wire(side, 0.006) * step(0.55, a.y) * step(a.y, 0.95)) * smoothstep(0.05, 0.12, a.s) * step(a.v, 0.93) * lerp(strike, 1, seam), halo = exp(-abs(main) * 13) * smoothstep(0.0, 0.2, a.s);
    k.col = lerp(k.col, RGB(255, 212, 60), line0);
    k.emit = RGB(255, 208, 72) * (line0 * (0.30 + 3.2 * strike) + halo * strike * 0.8) + k.col * (0.08 + strike * 0.35); k.thin = 0.85;
}
#elif defined(K8)       // Jellybell
void Dye(At a, inout Cloth k)
{
    half rim = 1 - saturate(abs(dot(a.n, a.v3))); half beat = 0.6 + 0.4 * sin(_BrollyTime * 3.1 + a.seed * 50 - a.s * 4);
    half3 aqua = RGB(54, 208, 214), deep = RGB(34, 104, 206), violet = RGB(214, 138, 244);
    if (a.layer == 3)
    {   // tentacles and the frilly arms inside
        k.col = lerp(aqua, violet, smoothstep(0.1, 0.8, a.s)); k.alpha = lerp(0.85, 0.12, a.s * a.s); k.emit = k.col * (0.25 + 0.35 * saturate(sin(a.s * 14 - _BrollyTime * 5 + a.seed * 9))) * k.alpha; k.thin = 1.2; return;
    }
    k.col = lerp(deep, aqua, smoothstep(0.0, 0.9, a.s));
    half canal = Wire(a.x, 0.010) + Wire((1 - abs(a.u)) * a.r * 0.3927, 0.016); k.alpha = saturate(0.56 + rim * rim * 0.42 + canal * 0.3);
    float2 c = Sector(a.angle, 4, 0); float2 p = float2(c.x * a.r, a.y - 0.34); float loop = abs(length(p * float2(1, 1.15)) - 0.12); half organ = smoothstep(0.045, 0.012, loop) * smoothstep(-0.11, 0.0, p.y + 0.06);
    k.col = lerp(k.col, violet, organ); k.alpha = max(k.alpha, organ * 0.9);
    float2 b = Sector(a.angle, 24, 0); half bead = Step(0.028 - length(float2(b.x * a.r, (a.v - 0.94) * 1.1)));
    half hem = smoothstep(0.82, 1.0, a.v); k.alpha = max(k.alpha, hem * 0.75); k.col = lerp(k.col, RGB(206, 255, 246), max(bead, hem * 0.4));
    k.emit = k.col * (0.10 + 0.22 * beat * canal + 0.5 * organ * beat + 1.5 * bead * beat + 0.35 * rim * rim); k.thin = 1.1; k.gloss = 1;
}
#elif defined(K9)       // Stained Glass
half3 Pane(float i)
{
    i = fmod(i, 7);
    return i < 1 ? RGB(22, 74, 206) : i < 2 ? RGB(252, 176, 28) : i < 3 ? RGB(14, 150, 92) : i < 4 ? RGB(126, 52, 196) : i < 5 ? RGB(20, 176, 196) : i < 6 ? RGB(244, 112, 172) : RGB(255, 226, 130);
}
// three beams of coloured light to a panel, fading as they fall
half3 Thrown(float u, float v, float panel) { float b = (u + 1) * 1.4999, i = floor(b), e = (b - i) * 2 - 1; half soft = 1 - e * e; return Pane(i * 2 + panel * 3) * (soft * (1 - v) * (1 - v)); }
void Dye(At a, inout Cloth k)
{   // a rose window: petals round the boss, a medallion in every panel, lancets between, a border of little squares
    float x = abs(a.x), half0 = a.r * 0.3927, lead = 1e3, id; float p = a.panel;
    float ring0 = a.y - 0.21, ring1 = a.y - 0.86, disc = length(float2(a.x, a.y - 0.545)) - 0.205, core = disc + 0.11, spoke = half0 - x;
    float edgeSq = abs(frac(a.u * 2) - 0.5) * half0;
    if (ring0 < 0) { id = fmod(p, 2) < 1 ? 1 : 3; lead = min(-ring0, spoke); }
    else if (ring1 > 0) { id = floor((a.u + 1) * 2) + p * 4; id = fmod(id, 2) < 1 ? 0 : (fmod(id, 4) < 2 ? 4 : 1); lead = min(min(ring1, edgeSq), spoke); }
    else if (core < 0) { id = fmod(p, 2) < 1 ? 6 : 1; lead = -core; }
    else if (disc < 0) { id = fmod(p, 2) < 1 ? 5 : 4; lead = min(min(-disc, core), x); if (a.y > 0.545) id = fmod(p, 2) < 1 ? 3 : 2; lead = min(lead, abs(a.y - 0.545)); }
    else { bool low = a.y > 0.545; id = low ? 0 : 2; id = fmod(p, 2) < 1 ? id : (low ? 3 : 0); lead = min(min(min(ring0, -ring1), disc), spoke); lead = min(lead, abs(a.y - 0.545)); }
    half3 glass = Pane(id); float bubble = Noise(float2(a.x * 9 + id * 5, a.y * 5 + p * 3)); glass *= (0.66 + 0.5 * bubble) * (0.72 + 0.5 * smoothstep(0.0, 0.07, lead));
    half came = 1 - Step(lead - 0.012); came = max(came, Step(a.v - 0.965));
    k.col = lerp(glass, RGB(34, 34, 46), came); k.thin = lerp(1.9, 0.1, came); k.gloss = 1; k.emit = glass * ((1 - came) * 0.22);
}
#elif defined(K10)      // Peacock
void Dye(At a, inout Cloth k)
{
    half look = saturate(abs(dot(a.n, a.v3)));
    half3 teal = lerp(RGB(22, 60, 128), RGB(8, 126, 118), look); float row = a.s > 0.74 ? 0 : a.s > 0.46 ? 1 : 2;
    float n = row < 2 ? 16 : 8, y0 = row < 1 ? 0.96 : row < 2 ? 0.60 : 0.30, size = row < 1 ? 0.125 : row < 2 ? 0.088 : 0.084; float2 c = Sector(a.angle, n, row == 1 ? 0.5 : 0);
    float2 p = float2(c.x * a.r, a.y - y0); float axis = abs(p.x);
    half barbs = Wires(p.y * 0.9 - axis * 1.5, 0.030, 0.004);
    k.col = lerp(teal * 0.55, teal, smoothstep(-0.25, 0.1, p.y)); k.col = lerp(k.col, RGB(150, 176, 60), barbs * 0.55); k.col = lerp(k.col, RGB(214, 164, 80), Wire(p.x, 0.005) * step(0, p.y + size));
    float tip = length(float2(p.x, max(p.y, 0))); float d = length(p * float2(1, p.y > 0 ? 1.0 : 0.82)) / size;
    k.col = lerp(k.col, RGB(206, 138, 58), Step(1.0 - d)); k.col = lerp(k.col, RGB(242, 204, 96), Step(0.80 - d)); k.col = lerp(k.col, lerp(RGB(24, 190, 190), RGB(20, 150, 220), 1 - look), Step(0.68 - d));
    float2 h = p / size - float2(0, 0.10); h.y -= abs(h.x) * 0.45; k.col = lerp(k.col, RGB(38, 22, 110), Step(0.36 - length(h)));
    if (row < 1) { float strand = abs(frac(c.x * n / TAU * 9 + a.y * 2.5) - 0.5); k.alpha = a.v > 0.9 ? Step(0.45 - (a.v - 0.9) * 2.4 * saturate(d - 0.95) - strand) : 1; }
    k.emit = k.col * (Step(0.80 - d) * 0.30); k.thin = 1.1; k.gloss = 0.5;
}
#elif defined(K11)      // Night Sky
half Star(float2 q, float scale, float rare, float seed)
{
    float2 g = q * scale, i = floor(g), f = g - i - 0.5; float h = Hash(i + seed), w = fwidth(g.x) + 1e-4;
    f -= (float2(Hash(i + 3.7), Hash(i + 9.1)) - 0.5) * 0.6; float size = lerp(0.035, 0.12, h * h * h), d = length(f);
    float point0 = saturate((max(size, w * 0.5) - d) / w + 0.5) * saturate(size / max(size, w * 0.5)), rays = exp(-abs(f.x * f.y) * 1600 * (1.2 - h)) * smoothstep(size * 5, 0, d) * step(0.93, h);
    return (point0 + rays * 0.7 + exp(-d * d * 70) * 0.12) * step(rare, h) * (0.6 + 0.4 * sin(_BrollyTime * (1.5 + 4 * h) + h * 60));
}
float Segment(float2 p, float2 a, float2 b) { p -= a; b -= a; return length(p - b * saturate(dot(p, b) / dot(b, b))); }
static const float2 Figure[9] = { float2(-0.20, 0.0), float2(-0.13, 0.12), float2(0, 0.17), float2(0.13, 0.12), float2(0.20, 0.0), float2(0, 0.17), float2(0, -0.14), float2(0.035, -0.18), float2(0.07, -0.14) };
void Dye(At a, inout Cloth k)
{
    float2 q = float2(sin(a.angle), cos(a.angle)) * a.r; float band = Noise(q * 3 + 1) * 0.6 + Noise(q * 8) * 0.4, milky = exp(-pow((q.x * 0.7 + q.y * 0.5 + 0.05) * 3.4, 2));
    k.col = lerp(RGB(16, 20, 84), RGB(44, 46, 150), smoothstep(0.15, 0.75, a.s)); k.col = lerp(k.col, RGB(168, 88, 190), smoothstep(0.62, 1.0, a.s) * 0.75);
    k.col = lerp(k.col, RGB(116, 112, 214), milky * smoothstep(0.3, 0.8, band) * 0.75);
    half3 warm = RGB(255, 234, 176); half stars = Star(q + 7, 7, 0.55, 0) + Star(q + 3, 15, 0.62, 5) * 0.8;
    float2 m = q - float2(0.40, 0.34); float disc = length(m) - 0.16, bite = length(m - float2(0.075, 0.04)) - 0.132; half moon = Step(min(-disc, bite));
    float2 c = q - float2(-0.42, -0.36); c = float2(c.x * 0.75 + c.y * 0.66, c.y * 0.75 - c.x * 0.66); float line0 = 1, dots = 1;                        // a constellation you may recognise
    [unroll] for (int i = 0; i < 9; i++) { dots = min(dots, length(c - Figure[i])); if (i > 0 && i != 5) line0 = min(line0, Segment(c, Figure[i - 1], Figure[i])); }
    line0 = min(line0, Segment(c, Figure[0], Figure[4]));
    stars += Wire(line0, 0.0028) * 0.35 + Step(0.013 - dots) + exp(-dots * 90) * 0.3;
    float T = frac(_BrollyTime * 0.11 + a.seed * 5) * 7; float2 from = float2(-0.75, 0.15), dir = normalize(float2(0.8, -0.55)), head = q - from - dir * T * 1.3; float back = -dot(head, dir);
    half shoot = T < 1 ? Wire(dot(head, float2(-dir.y, dir.x)), 0.010) * step(0, back) * saturate(1 - back * 2.2) : 0;
    k.col = lerp(k.col, warm, max(moon, saturate(stars)));
    k.emit = warm * (stars * 1.1 + moon * (0.55 + 0.25 * Noise(m * 26)) + exp(-max(disc, 0) * 12) * 0.2 + shoot * 2.2) + k.col * 0.16; k.col = lerp(k.col, RGB(240, 194, 108), Step(a.v - 0.965)); k.thin = 0.95; k.gloss = 0.3;
}
#elif defined(K12)      // the Red One
#define PATCHES 25
static const float4 Patches[PATCHES] = {  // angle, down the rib, half width, half height
    float4(6.01, 0.55, 0.108, 0.109), float4(1.46, 0.80, 0.150, 0.115), float4(5.30, 0.83, 0.131, 0.114), float4(4.13, 0.98, 0.119, 0.093), float4(4.46, 0.31, 0.121, 0.103),
    float4(3.09, 0.35, 0.087, 0.075), float4(0.05, 0.80, 0.110, 0.119), float4(3.73, 0.80, 0.173, 0.127), float4(1.37, 0.30, 0.125, 0.077), float4(1.47, 1.02, 0.091, 0.101),
    float4(0.57, 1.04, 0.104, 0.083), float4(2.29, 1.03, 0.091, 0.083), float4(5.86, 1.05, 0.111, 0.108), float4(3.18, 1.03, 0.124, 0.106), float4(6.19, 0.34, 0.113, 0.081),
    float4(2.19, 0.82, 0.153, 0.107), float4(4.95, 0.58, 0.121, 0.114), float4(0.77, 0.83, 0.151, 0.114), float4(1.85, 0.59, 0.125, 0.115), float4(4.20, 0.61, 0.161, 0.127),
    float4(4.49, 0.82, 0.170, 0.102), float4(1.01, 0.53, 0.144, 0.096), float4(3.09, 0.56, 0.124, 0.095), float4(4.94, 0.99, 0.134, 0.079), float4(2.93, 0.79, 0.143, 0.145) };
half3 Patch(float i, float2 p)
{
    float kind = fmod(i, 8); half3 c;
    if (kind < 1)
    {   // curtain florals
        float2 g = p / 0.085, n = floor(g), f = (g - n - 0.5) * 0.085; float h = Hash(n + i); half2 b = Flower(f + (h - 0.5) * 0.02, 0.034, 5, h * 6);
        c = RGB(250, 234, 206); c = lerp(c, RGB(88, 150, 110), Wires(p.x + 0.02 * sin(p.y * 50), 0.085, 0.004)); c = lerp(c, h > 0.5 ? RGB(72, 112, 190) : RGB(240, 150, 60), b.x); return lerp(c, RGB(255, 220, 110), b.y);
    }
    if (kind < 2) { float x = p.x + p.y; c = RGB(30, 44, 92); c = lerp(c, RGB(236, 186, 74), Wires(x, 0.07, 0.011)); return lerp(c, RGB(240, 232, 214), Wires(x + 0.02, 0.07, 0.003)); }          // a tie
    if (kind < 3) { half a = Step(abs(frac(p.x / 0.056) - 0.5) - 0.25), b = Step(abs(frac(p.y / 0.056) - 0.5) - 0.25); return lerp(RGB(252, 246, 232), RGB(70, 148, 112), (a + b) * 0.48); }        // gingham
    if (kind < 4) { float z = p.x + abs(frac(p.y / 0.06) - 0.5) * 0.05; c = lerp(RGB(150, 112, 78), RGB(92, 66, 50), Wires(z, 0.018, 0.0045)); return lerp(c, RGB(226, 150, 70), Wires(p.y, 0.09, 0.003)); }      // tweed
    if (kind < 5) { float2 g = frac(p / 0.05 + 0.5) - 0.5; return lerp(RGB(240, 178, 60), RGB(255, 246, 224), Step(0.25 - length(g))); }                                                              // a duster
    if (kind < 6) { c = lerp(RGB(250, 244, 230), RGB(92, 130, 180), Wires(p.x, 0.042, 0.0075)); return lerp(c, RGB(92, 130, 180), Wires(p.x + 0.013, 0.042, 0.0015)); }                              // ticking
    if (kind < 7) { c = lerp(RGB(196, 40, 52), RGB(60, 30, 50), Step(abs(frac(p.x / 0.09) - 0.5) - 0.32) * 0.5 + Step(abs(frac(p.y / 0.09) - 0.5) - 0.32) * 0.5); return lerp(c, RGB(250, 214, 130), max(Wires(p.x, 0.09, 0.0025), Wires(p.y, 0.09, 0.0025))); }       // a blanket
    float q = abs(frac((p.x + p.y * 0.6) / 0.08) - 0.5) + abs(frac((p.x - p.y * 0.6) / 0.08) - 0.5); return lerp(RGB(126, 92, 160), RGB(214, 190, 226), Step(q - 0.5));                               // a cardigan
}
void Dye(At a, inout Cloth k)
{
    k.col = lerp(RGB(158, 26, 30), RGB(222, 62, 42), smoothstep(0.05, 0.85, a.s)); float2 weave = float2(a.x, a.y) * 120; k.col *= 0.84 + 0.22 * Noise(float2(a.x * 9, a.y * 5)) + 0.10 * Noise(weave * float2(1, 0.25)) ;
    k.col = lerp(k.col, RGB(138, 22, 30), Step(a.v - 0.945) * 0.65); k.col = lerp(k.col, RGB(255, 206, 150), Wires(a.x, 0.030, 0.0085) * Wire(a.v - 0.945, 0.006));
    half calm = saturate(fwidth(a.y) * 34 - 0.35) * 0.55;                                  // from afar it is one red dot
    [unroll] for (int i = 0; i < PATCHES; i++)
    {
        float4 w = Patches[i]; float turn = a.angle - w.x; turn -= TAU * round(turn / TAU); float2 p = float2(turn * a.r, a.y - w.y);
        float tilt = (Hash(float2(i, 3)) - 0.5) * 0.55, cs = cos(tilt), sn = sin(tilt); p = float2(p.x * cs + p.y * sn, p.y * cs - p.x * sn);
        float2 q = abs(p) - w.zw + 0.03 + 0.0035 * sin(p.yx * 55 + i); float d = min(max(q.x, q.y), 0) + length(max(q, 0)) - 0.03;
        k.col *= 1 - 0.4 * saturate(1 - d / 0.02) * step(0, d); half in0 = Step(-d) * step(a.v, 0.985); if (in0 <= 0) continue;
        half3 c = Patch(i, p) * (0.82 + 0.18 * smoothstep(0, 0.035, -d));
        float run = q.x > q.y ? p.y : p.x; half stitch = saturate((0.0042 - abs(d + 0.014)) / max(a.fine, 1e-5) + 0.5) * step(0.18, abs(frac(run / 0.030) - 0.5));
        c = lerp(c, fmod(i, 3) < 1 ? RGB(40, 44, 80) : RGB(255, 248, 226), stitch); k.col = lerp(k.col, lerp(c, k.col, calm), in0); k.thin = lerp(k.thin, 0.85, in0);
    }
}
#else                   // K13, your own: see-through, with the rain on it
void Dye(At a, inout Cloth k)
{
    half rim = 1 - saturate(abs(dot(a.n, a.v3))); half3 mustard = RGB(236, 168, 30);
    half hem = Step(a.v - 0.93), seam = Wire((1 - abs(a.u)) * a.r * 0.3927, 0.011);
    float t = _BrollyTime; half wet = 0, shade = 0, glint = 0;
    for (int i = 0; i < 2; i++)
    {   // beads sit, runs slide to the rim and leave a trail
        float scale = i == 0 ? 11 : 19; float2 g = float2(a.x, a.y) * scale + a.panel * 7, n = floor(g), f = g - n - 0.5; float h = Hash(n + i * 31), life = frac(h * 9 + t * (0.05 + 0.06 * h));
        f += (float2(Hash(n + 5), Hash(n + 8)) - 0.5) * 0.45; float size = lerp(0.10, 0.27, h) * smoothstep(0, 0.2, life) * smoothstep(1, 0.93, life); float d = length(f) / max(size, 1e-3);
        half drop = Step(1 - d) * step(0.25, h); wet = max(wet, drop); shade = max(shade, drop * smoothstep(0.35, 1.0, d - f.y / max(size, 0.02) * 0.35)); glint = max(glint, drop * Step(0.26 - length(f / max(size, 1e-3) + float2(0.32, 0.36))));
    }
    float lane = floor(a.x * 14 + a.panel * 16 + 100), h = Hash(float2(lane, 2)), fall = frac(t * (0.10 + 0.12 * h) + h * 7) * 1.5 - 0.2; float2 f = float2((frac(a.x * 14) - 0.5) / 14 + 0.010 * sin(a.y * 23 + h * 30), a.y - fall * fall * 1.1);
    float trail = f.y < 0 ? saturate(1 + f.y * 2.2) : 0; half run = step(0.35, h) * max(Step(0.018 - length(f * float2(1, 0.7))), Wire(f.x, 0.005 * trail) * step(0.02, trail) * 0.6); wet = max(wet, run); glint = max(glint, step(0.35, h) * Step(0.006 - length(f + 0.006)));
    half3 sky = BSky(reflect(-a.v3, a.n)), flip = BSky(normalize(float3(-a.v3.x, abs(a.v3.y) * 0.3 + 0.05, -a.v3.z)));
    k.alpha = 0.09 + 0.45 * rim * rim * rim; k.col = half3(1, 1, 1); k.emit = sky * 0.16 * k.alpha;
    k.alpha = max(k.alpha, seam * 0.55); k.alpha = max(k.alpha, wet * 0.34 + shade * 0.4 * wet); k.col = lerp(k.col, lerp(flip, half3(0.25, 0.32, 0.42), shade), wet); k.emit += glint * 1.4;
    k.col = lerp(k.col, mustard, hem); k.alpha = max(k.alpha, hem * 0.94); k.col = lerp(k.col, RGB(255, 226, 150), Wires(a.x, 0.03, 0.008) * Wire(a.v - 0.948, 0.004));
    half boss = Step(0.10 - a.y); k.col = lerp(k.col, mustard, boss); k.alpha = max(k.alpha, boss * 0.94); k.gloss = 1; k.thin = 1.1;
}
#endif

At Where(float4 cut, float4 more, float4 inst, bool ribbon, half3 n, half3 v)
{
    At a; a.x = cut.x; a.u = ribbon ? 0 : cut.x / (_Link.z * cut.w); a.s = cut.y; a.v = cut.z; a.r = cut.w; a.y = cut.y * _Dome.z; a.fine = fwidth(a.y) + fwidth(a.x); a.mid = more.x; a.angle = more.x + a.u * _Link.z; a.panel = round(more.x / (2 * _Link.z));
    a.seed = inst.z; a.layer = (int)(more.y + 0.5); a.n = n; a.v3 = v; return a;
}
Cloth Cut(At a)
{
    Cloth k; k.col = 1; k.emit = 0; k.thin = _Body.x; k.gloss = _Body.y; k.alpha = 1;
    Dye(a, k);
    if (a.layer == 0) k.col *= 1 - 0.3 * Wire((1 - abs(a.u)) * a.r * _Link.z, 0.007);
    k.col *= lerp(half3(0.95h, 0.98h, 1.05h), half3(1.05h, 1.01h, 0.94h), frac(a.seed * 13));     // no two dyed quite alike
#if !defined(K8) && !defined(K13)
    k.alpha = k.alpha > 0.5 ? 1 : 0;
#endif
    return k;
}
#endif
