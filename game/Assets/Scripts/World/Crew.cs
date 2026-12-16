using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Friends with blunderbusses of their own, each on a perch. Throughput is exactly what Economy says: shots a second, with a pause to
    /// crank after every second shot until the last crank level. The rest is acting.
    /// </summary>
    public sealed class Crew
    {
        sealed class Mate
        {
            public Transform Root, Perch, Figure, Head, Arms, Bell, Card; public Quaternion HeadRest, ArmsRest;
            public float Due, Yaw, Pitch, Raise, Here, Cheer, Fidget, Nod, Blur, Wave; public int Left; public bool Seen; public Vector3 At, Vel; public Spring Kick, Hop;
        }
        readonly System.Collections.Generic.List<Mate> mates = new System.Collections.Generic.List<Mate>();
        const float Arriving = 1.5f;
        int place = -1; long milestone = 100;
        /// <summary>When set, everyone lowers their launcher and looks there (the Red One, the ending).</summary>
        public Vector3? Watch;

        public Crew()
        {
            Events.Bought += b => { if (b.Type == BuyType.NewMate) Sync(); else if (b.Type >= BuyType.MateRate && b.Type <= BuyType.MateCrank && b.Index < mates.Count) { mates[b.Index].Hop.V += 2.6f; mates[b.Index].Cheer = Mathf.Max(mates[b.Index].Cheer, .5f); } };
            Events.TotalChanged += n => { if (n < milestone) return; while (milestone <= n) milestone *= 10; Cheer(); };
        }

        /// <summary>Matches the friends on stage to the profile. A new one arriving while you play drops in with a splash.</summary>
        public void Sync()
        {
            var g = Game.I; bool travelled = place != g.P.place; place = g.P.place; milestone = 100; while (milestone <= g.P.total) milestone *= 10; Watch = null;
            while (mates.Count > g.P.mates.Count) { var m = mates[mates.Count - 1]; Object.Destroy(m.Root.gameObject); Object.Destroy(m.Perch.gameObject); mates.RemoveAt(mates.Count - 1); }
            bool entrance = !travelled && g.State == GameState.Playing;
            while (mates.Count < g.P.mates.Count) Add(mates.Count, entrance);
        }
        void Add(int i, bool entrance)
        {
            var spot = Layout.MateSpot(i); var m = new Mate { Perch = Models.Spawn("perch_" + i, null, spot, i * 37), Root = new GameObject(Cast.Mates[i]).transform, Here = entrance ? 0 : Arriving + 1, Left = Economy.Barrels, Due = 1 + i * .35f, Fidget = 2 + i * 1.3f };
            m.Root.position = spot + Vector3.up * Layout.PerchHeight; m.Figure = Models.Spawn("mate_" + i, m.Root);
            m.Head = Models.Find(m.Figure, "head"); m.Arms = Models.Find(m.Figure, "arms"); m.Bell = Models.Find(m.Figure, "launcher");
            if (m.Head) m.HeadRest = Quaternion.Inverse(m.Figure.rotation) * m.Head.rotation; if (m.Arms) m.ArmsRest = Quaternion.Inverse(m.Figure.rotation) * m.Arms.rotation;
            if (i == 1) { var card = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(card.GetComponent<Collider>()); card.GetComponent<Renderer>().sharedMaterial = Models.Toon; m.Card = card.transform; m.Card.SetParent(m.Figure, false); m.Card.gameObject.SetActive(false); }
            Troupe.Take(m.Perch); Troupe.Take(m.Figure); mates.Add(m);
        }
        public Transform Body(int i) => i >= 0 && i < mates.Count ? mates[i].Root : null;
        /// <summary>Everybody jumps about for a moment.</summary>
        public void Cheer() { for (int i = 0; i < mates.Count; i++) mates[i].Cheer = 1.5f + i * .12f; }

        // ---------------------------------------------------------------- acting
        public void Tick(float dt)
        {
            var g = Game.I; bool playing = g.State == GameState.Playing;
            for (int i = 0; i < mates.Count; i++)
            {
                var m = mates[i]; var save = g.P.mates[i]; var spot = Layout.MateSpot(i); bool before = m.Here < .62f; m.Here += dt;
                if (m.Here < Arriving + .1f) { Entrance(m, spot, before); }
                float rate = (float)Economy.MateShots(save.rate); bool busy = playing && !Watch.HasValue && m.Here > Arriving && m.Cheer <= 0;
                if (busy) Work(m, i, save, rate, dt);
                Pose(m, i, spot, rate, dt);
            }
        }

        void Entrance(Mate m, Vector3 spot, bool before)
        {
            float up = Mathf.Clamp01(m.Here / .35f); m.Perch.position = spot + Vector3.up * (-1.3f * (1 - up) * (1 - up) + Mathf.Sin(up * Mathf.PI) * .18f);
            if (m.Hop.V == 0 && m.Here < .1f) { m.Hop.V = .001f; Fx.Splash(spot, 1.6f); Fx.Ring(spot, 2.4f); Sfx.At("splash_l", spot); Game.I.Place.Ripple(spot, 1); }
            if (before && m.Here >= .62f) { m.Hop.V = -5; m.Cheer = 1.6f; Fx.Splash(spot + Vector3.back * .5f, 1.1f); Sfx.At("splash_m", spot); Fx.Puff(spot + Vector3.up * Layout.PerchHeight, Vector3.up * .4f, new Color(.95f, .93f, .88f, .8f), .9f, 5); }
        }

        void Work(Mate m, int i, ShooterSave save, float rate, float dt)
        {
            var g = Game.I; m.Due -= dt; m.At += m.Vel * dt;
            if (!m.Seen && m.Due < .45f) m.Seen = g.Sky.Crowd(Random.value, out m.At, out m.Vel);
            if (!m.Seen) { m.Due = Mathf.Max(m.Due, .12f); return; }
            for (int n = 0; m.Due <= 0 && n < 4; n++)
            {
                var from = Muzzle(m); float radius = (float)Economy.Burst(save.burst); var at = m.At; if (Random.value < .2f) at += Random.onUnitSphere * (radius * 1.6f);       // only human
                var dir = (at - from).normalized; int boots = g.Sky.BootsOut(save.boots); g.Boots.Fire(from, dir, radius, boots, false);
                Fx.Muzzle(from, dir, 1.15f + boots * .05f); Sfx.At("fire_mate", from, .8f, Random.Range(.9f, 1.1f) * (1.12f - i * .06f)); m.Kick.V += 11; m.Hop.V -= 1.1f;
                double crank = Economy.Crank(save.crank); m.Due += 1 / rate; if (--m.Left <= 0) { m.Left = Economy.Barrels; if (!double.IsInfinity(crank)) { m.Due += (float)(Economy.CrankSeconds / crank); if (crank < 4) Sfx.At("crank", from, .3f, 1.2f); } }
                m.Seen = g.Sky.Crowd(Random.value, out m.At, out m.Vel); if (!m.Seen) break;
            }
        }
        Vector3 Muzzle(Mate m) => (m.Bell ? m.Bell.position : m.Root.position + Vector3.up) + m.Root.rotation * Quaternion.Euler(-m.Pitch, 0, 0) * Vector3.forward * .5f;

        void Pose(Mate m, int i, Vector3 spot, float rate, float dt)
        {
            var g = Game.I; m.Kick.Tick(dt, 260, 17); m.Hop.Tick(dt, 170, 11); m.Cheer -= dt; m.Fidget -= dt; float t = Clock.Now + i * 1.7f, loud = Mathf.Clamp01((rate - 3) / 4);
            bool aiming = m.Seen && m.Cheer <= 0 && !Watch.HasValue && (m.Due < .6f || rate > 1.5f), idle = !aiming && m.Cheer <= 0;
            var eye = m.Root.position + Vector3.up * 1.1f; float yaw = Mathf.Sin(t * .31f) * 22, pitch = 12 + Mathf.Sin(t * .43f) * 6;
            // with a moment to spare they turn round: to do their little act, or to wave back when you look at them
            var you = g.Player.Eye - eye; bool seen1 = you.sqrMagnitude < 170 && Vector3.Dot(you.normalized, g.Player.Aim) < -.965f; bool spare = idle && (m.Due > .9f || !m.Seen); m.Wave = Mathf.MoveTowards(m.Wave, spare && seen1 ? 1 : 0, dt * 3);
            if (spare && (m.Wave > 0 || m.Fidget < .4f) || m.Cheer > 0) { yaw = Mathf.Atan2(you.x, you.z) * Mathf.Rad2Deg + (m.Wave > 0 ? 0 : 38); pitch = 2; }
            if (aiming || Watch.HasValue) { var d = (Watch ?? m.At) - eye; yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; pitch = Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; }
            float quick = Clock.Ease(aiming ? 9 + rate * 4 : 3.5f); m.Yaw = Mathf.LerpAngle(m.Yaw, yaw, quick); m.Pitch = Mathf.Lerp(m.Pitch, pitch, quick); m.Raise = Mathf.Lerp(m.Raise, aiming ? 1 : 0, Clock.Ease(8)); m.Blur = Mathf.Lerp(m.Blur, aiming ? loud : 0, Clock.Ease(5));

            if (m.Card && !idle && m.Card.gameObject.activeSelf) m.Card.gameObject.SetActive(false);
            float hop = 0, lean = Mathf.Sin(t * 1.1f) * 1.2f, side = Mathf.Sin(t * .8f) * 1.3f, twirl = 0, squash = m.Hop.X * .5f, nod = 0, armsUp = 0, armsRoll = 0;
            if (idle && !Watch.HasValue && m.Wave < .5f) Idle(m, i, t, ref hop, ref lean, ref side, ref twirl, ref squash, ref nod, ref armsUp);
            if (m.Cheer > 0) { float k = Mathf.Min(1, m.Cheer * 4); hop = Mathf.Abs(Mathf.Sin(t * 8.5f)) * .2f * k; armsUp = 62 * k; armsRoll = Mathf.Sin(t * 11) * 22 * k; squash += Mathf.Cos(t * 17) * .05f * k; side += Mathf.Sin(t * 8.5f) * 5 * k; }
            if (m.Wave > 0) { armsUp = Mathf.Max(armsUp, (44 + Mathf.Sin(t * 10) * 14) * m.Wave); armsRoll += Mathf.Sin(t * 10) * 16 * m.Wave; side += Mathf.Sin(t * 10) * 3 * m.Wave; hop += Mathf.Abs(Mathf.Sin(t * 5)) * .05f * m.Wave; }
            // going like the clappers: a shivering blur in its own steam
            var shiver = new Vector3(Mathf.Sin(t * 91), Mathf.Sin(t * 77) * .5f, Mathf.Cos(t * 83)) * (.022f * m.Blur); if (m.Blur > .4f && Random.value < dt * 9 * m.Blur) Fx.Puff(Muzzle(m), Vector3.up * .8f, new Color(.93f, .91f, .87f, .7f), .7f, 1);

            float drop = m.Here < Arriving ? Mathf.Max(0, .62f - m.Here) : 0; hop += drop * drop * 26; bool seen = m.Here > .18f; if (m.Figure.gameObject.activeSelf != seen) m.Figure.gameObject.SetActive(seen);
            m.Root.SetPositionAndRotation(spot + new Vector3(0, Layout.PerchHeight + hop, 0) + shiver - Quaternion.Euler(0, m.Yaw, 0) * Vector3.forward * (m.Kick.X * .10f), Quaternion.Euler(0, m.Yaw + twirl, 0) * Quaternion.Euler(-lean - m.Kick.X * 9, 0, side));
            float s = Mathf.Clamp(squash, -.2f, .2f); m.Figure.localScale = new Vector3(1 - s * .5f, 1 + s, 1 - s * .5f);
            var face = m.Figure.rotation; if (m.Head) m.Head.rotation = face * Quaternion.Euler(Mathf.Clamp(-m.Pitch * .75f * (idle ? .4f : 1), -42, 20) + nod, idle ? Mathf.Sin(t * .6f) * 16 : 0, side * .6f) * m.HeadRest;
            if (m.Arms) m.Arms.rotation = face * Quaternion.Euler(Mathf.Lerp(24 + nod * .3f, -m.Pitch, m.Raise) - armsUp - m.Kick.X * 16, 0, armsRoll) * m.ArmsRest;
        }

        /// <summary>What each of them does when the sky gives them a moment.</summary>
        static void Idle(Mate m, int i, float t, ref float hop, ref float lean, ref float side, ref float twirl, ref float squash, ref float nod, ref float armsUp)
        {
            float k = m.Fidget; if (k < -1.6f) { m.Fidget = Random.Range(3f, 6.5f); m.Nod = 0; } bool on = k < 0; float w = on ? Mathf.Sin(Mathf.Clamp01(-k / 1.6f) * Mathf.PI) : 0;
            switch (i)
            {
                case 0: { float b = Mathf.Abs(Mathf.Sin(t * 4.6f)); hop = b * (.05f + .13f * w); squash += (b - .5f) * .09f; side += Mathf.Sin(t * 4.6f) * 5; break; }               // Dot cannot keep still
                case 1:                                                                                                                                                                // Barnaby reads somebody's postcard
                    nod = 26 * w; lean -= 5 * w; if (m.Card.gameObject.activeSelf != on) m.Card.gameObject.SetActive(on);
                    if (on) { m.Card.localPosition = new Vector3(Mathf.Sin(t * 1.9f) * .01f, 1.02f + .12f * w, .34f); m.Card.localRotation = Quaternion.Euler(-35, Mathf.Sin(t * 2.3f) * 8, 4); m.Card.localScale = new Vector3(.21f, .14f, .006f) * Mathf.Min(1, w * 3); }
                    break;
                case 2: if (on && m.Nod == 0) { m.Nod = 1; Fx.Puff(m.Root.position + m.Root.rotation * new Vector3(0, .9f, .4f), new Vector3(.3f, .5f, 0), new Color(1, .98f, .94f, .95f), .9f, 7); } side += Mathf.Sin(t * 16) * 4 * w; break;      // Mrs Plum and her flour
                case 3: if (on) { float q = Mathf.Clamp01(-k / .9f); twirl = 360 * q * q * (3 - 2 * q); hop = Mathf.Sin(q * Mathf.PI) * .16f; } break;                                    // Ozzie twirls
                default:
                {   // the Captain nods off until a gust wakes him
                    float doze = Mathf.Clamp01(1 - Game.I.Place.Gust * 2.2f); m.Nod = Mathf.MoveTowards(m.Nod, doze, Clock.Dt * (doze > m.Nod ? .35f : 5)); nod = 34 * m.Nod; lean -= (7 + Mathf.Sin(t * 1.4f) * 4) * m.Nod; squash += Mathf.Sin(t * 1.4f) * .03f * m.Nod;
                    if (m.Nod > .6f) Fx.Bubble(m.Root.TransformPoint(.07f, 1.13f, .42f), (.06f + .06f * Mathf.Sin(t * 1.4f)) * m.Nod, new Color(.6f, .85f, .95f)); break;
                }
            }
        }
    }
}
