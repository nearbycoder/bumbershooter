using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The frogs: who they are, what you can do with them, and everything they share (claims on your attention, spray, streaks, noise).</summary>
    public sealed class Frogs
    {
        /// <summary>Something every frog turns to watch (the Red One). Null when there is nothing special in the sky.</summary>
        public static Vector3? Watch;

        readonly List<Frog> list = new List<Frog>(); readonly bool[] promised = new bool[12];
        readonly Wakes wakes = new Wakes(); Profile builtFor; int builtPlace = -1;
        static Game G => Game.I;

        public Frogs()
        {
            Events.Bought += p =>
            {
                if (p.Type == BuyType.NewFrog) Sync();
                else if (p.Type is BuyType.FrogHop or BuyType.FrogStack or BuyType.FrogKnack && p.Index < list.Count) list[p.Index].Treat(p.Type);
            };
            Events.CashedIn += v => { for (int i = 0; i < list.Count; i++) list[i].Cheer(.25f + i * .05f); };
        }

        /// <summary>Matches the frogs to the profile (new frog, new place, new name).</summary>
        public void Sync()
        {
            var P = G.P; bool fresh = P != builtFor || P.place != builtPlace;
            if (fresh && hand.Count > 0) { G.Player.Holding = -1; G.Ui.Ceremony.Close(); }
            if (fresh) { foreach (var f in list) f.Destroy(); list.Clear(); builtFor = P; builtPlace = P.place; System.Array.Clear(promised, 0, promised.Length); Watch = null; hand = default; wakes.Clear(); }
            for (int i = 0; i < P.frogs.Count; i++)
            {
                if (i < list.Count)
                {
                    if (list[i].Save == P.frogs[i]) { list[i].Dress(); continue; }
                    list[i].Destroy(); list[i] = new Frog(this, i, P.frogs[i]); continue;
                }
                var f = new Frog(this, i, P.frogs[i]); list.Add(f); if (!fresh) f.Enter();
            }
        }

        public void Tick(float dt)
        {
            HandOver(dt); if (boomIn > 0 && (boomIn -= dt) <= 0) Boom(racer, Layout.FrogRest(racer.Index)); sprayLeft = 8; boom -= dt; zoom -= dt;
            if (list.Count > 0) first = (first + 1) % list.Count;                              // whoever goes first gets the pick of the mud, so they take turns
            for (int i = 0; i < list.Count; i++) { var f = list[(first + i) % list.Count]; f.Run(dt * G.Sky.Plenty); f.Pose(dt); f.DrawHaul(); }
        }
        /// <summary>Wakes, always. And while paused, when nothing ticks, the towers and the heap, which have to be there all the same.</summary>
        public void Draw() { wakes.Draw(); if (G.WorldRuns) return; for (int i = 0; i < list.Count; i++) list[i].DrawHaul(); G.Stand.DrawPile(); }

        public Transform Body(int i) => i >= 0 && i < list.Count ? list[i].Rig.Root : null;
        public Frog this[int i] => list[i];
        public int Count => list.Count;

        // ---------------------------------------------------------------- first of a kind

        /// <summary>True for exactly one frog per unmet kind: that brolly goes to your hand.</summary>
        public bool FirstToBring(int kind) { if (promised[kind]) return false; return promised[kind] = true; }
        /// <summary>Her surprise flew off before anybody saw it: the next one counts as the first again.</summary>
        public void Forget(int kind) => promised[kind] = false;
        Frog presenter;
        /// <summary>Surprises come up to you one at a time. Whoever brings the next one carries on until it is her turn.</summary>
        public bool MayPresent(Frog f)
        {
            if (presenter != null && presenter != f && presenter.Gift >= 0 && list.Contains(presenter) || G.Player.Holding >= 0) return false;
            presenter = f; return true;
        }
        /// <summary>Where a frog with a surprise sits down: in front of you, on the side the Wellington does not hide, a little further off when you look up. From there she jumps until you see her.</summary>
        public Vector3 PresentSpot()
        {
            var p = G.Player; var f = Quaternion.Euler(0, p.Yaw - 9, 0) * Vector3.forward; var at = p.Pos + f * Mathf.Clamp(1.5f / Mathf.Tan(Mathf.Max(4, 31 - p.Pitch) * Mathf.Deg2Rad), 2.9f, 4.4f); at.y = -.03f;
            var d = at - Layout.Stand; d.y = 0; if (d.sqrMagnitude < 4) at = Layout.Stand + (d.sqrMagnitude > .01f ? d.normalized : Vector3.right) * 2 - Vector3.up * .03f;
            return at;
        }

        Picked hand; float handAge; bool fireWas;
        /// <summary>What you hold sails into the Stand on the next fresh press (holding the trigger down does not count).</summary>
        void HandOver(float dt)
        {
            var p = G.Player; bool fire = GameInput.Now.Fire && !fireWas; fireWas = GameInput.Now.Fire; if (hand.Count == 0) return;
            if (p.Holding != hand.Kind) { hand = default; return; } p.HoldingCount = hand.Count;
            if ((handAge += dt) > .3f && GameInput.Now.Interact || handAge > .9f && fire) PopIn();
        }
        /// <summary>The brolly in your hand goes into the Stand now.</summary>
        public void PopIn()
        {
            if (hand.Count == 0) return; var p = G.Player; G.Stand.Throw(hand.Kind, hand.Count, p.Eye + p.Aim * .9f - Vector3.up * .25f); p.Holding = -1; G.Ui.Ceremony.Close(); hand = default;
        }

        // ---------------------------------------------------------------- you and them

        const float CallingRange = 12;
        /// <summary>Somebody by the Stand is holding her haul up, and you are near enough to say thank you.</summary>
        public bool Waiting
        {
            get
            {
                if (G.Player.Holding >= 0 || (G.Player.Pos - Layout.Stand).sqrMagnitude > CallingRange * CallingRange) return false;
                for (int i = 0; i < list.Count; i++) if (list[i].Now == Frog.Mode.Offer) return true; return false;
            }
        }

        /// <summary>The frog that Interact would reach: the one with a surprise, else a head to pat.</summary>
        Frog Reach(Vector3 eye, Vector3 aim, out bool pet)
        {
            pet = false; if (G.Player.Holding >= 0) return null; Frog best = null; float top = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var f = list[i]; var to = f.Drawn + Vector3.up * .5f - eye; float far = to.magnitude, dot = Vector3.Dot(to / Mathf.Max(.01f, far), aim); float score = 0; bool stroke = false;
                if (f.Shown && far < 8.5f && dot > .45f) score = 30 + dot;
                else if (f.CanPet && far < 3.6f && dot > .86f) { score = 10 + dot * 5; stroke = true; }
                if (score > top) { top = score; best = f; pet = stroke; }
            }
            return best;
        }

        /// <summary>What Interact would do for someone looking along aim: "Take" (the surprise in front of you, or everything the frogs by the Stand hold up), "Pet", or null.</summary>
        public string Offer(Vector3 eye, Vector3 aim) { var f = Reach(eye, aim, out bool pet); return f != null && !pet || Waiting ? "Take" : pet ? "Pet" : null; }

        /// <summary>Does it. True when the press was used.</summary>
        public bool Interact(Vector3 eye, Vector3 aim)
        {
            var f = Reach(eye, aim, out bool pet); if ((f == null || pet) && Waiting) { TakeAll(); return true; }
            if (f == null) return false;
            if (pet) { f.Stroke(); G.P.pets++; Sfx.At("pet", f.Drawn, 1, f.Style.Voice); Events.FrogPetted?.Invoke(f.Index); return true; }
            hand = f.HandOver(); handAge = 0; G.Player.Holding = hand.Kind; G.P.met[hand.Kind] = true;
            Events.FirstOfKind?.Invoke(hand.Kind); G.Ui.Ceremony.Open(hand.Kind); return true;
        }

        /// <summary>One word from you and every haul that is held up goes into the Stand, one brolly after another, however many there are: a roll on a brass drum.</summary>
        void TakeAll()
        {
            int n = 0; for (int i = 0; i < list.Count; i++) if (list[i].Now == Frog.Mode.Offer) n += list[i].Carried;
            float step = Mathf.Clamp(1.5f / Mathf.Max(1, n), .014f, .09f), at = 0;
            for (int i = 0; i < list.Count; i++) { var f = list[(first + i) % list.Count]; if (f.Now != Frog.Mode.Offer) continue; int c = f.Carried; f.Give(at, step); at += c * step; }
        }

        // ---------------------------------------------------------------- what a camera would see of it

        int sprayLeft, first; float boom, zoom;

        /// <summary>Crowns and ripples are for landings you can tell apart; a few a frame for all frogs together.</summary>
        public bool MaySpray(float speed) => (speed < 60 || Random.value < 9 / speed) && sprayLeft-- > 0;

        /// <summary>One more jump too quick to see: its wake, its noise.</summary>
        public void Leg(Frog f, Vector3 from, Vector3 to, float height, float born, float dur)
        {
            float v = f.Speed, k = Mathf.InverseLerp(Frog.Blur, Frog.Mach1, v), far = (to - from).magnitude; bool web = v > Frog.Web;
            if (web) wakes.Add(from, to, height, born, dur, .5f, .2f, .05f, far * Random.Range(-.11f, .11f), f.Style.Skin);
            else wakes.Add(from, to, height, born, dur, Mathf.Lerp(.8f, .6f, k), Mathf.Lerp(.26f, 1.25f, Mathf.Sqrt(k)), Mathf.Lerp(.15f, .08f, k), 0, f.Style.Skin);
            if (zoom < 0 && far > 2) { zoom = Mathf.Lerp(.25f, .12f, k); Sfx.At("zoom", from, Mathf.Lerp(.45f, .3f, k), Mathf.Lerp(.85f, 1.5f, k) * f.Style.Voice); }
            if (v >= Frog.Mach1 && boom < 0 && far > 6) { boom = Random.Range(.35f, .8f); Fx.Ring(from, 2.4f); G.Place.Ripple(from, 1); Sfx.At("sonic", from, .35f, Random.Range(.9f, 1.2f)); }
        }

        Frog racer; float boomIn;
        /// <summary>The first time she outruns her own croak: once round the whole pond before anybody has heard a thing. The bang comes after.</summary>
        public void Lap(Frog f, Vector3 pad)
        {
            racer = f; boomIn = .24f; float born = Clock.Now; var from = pad;
            for (int i = 0; i < Round.Length; i++)
            {
                var to = i + 1 < Round.Length ? Round[i] : pad; float dur = (to - from).magnitude / 420; wakes.Add(from, to, .35f, born, dur, 1.25f, 1.5f, .3f, 0, f.Style.Skin); G.Place.Ripple(to, .8f); born += dur; from = to;
            }
            Sfx.At("zoom", pad, 1, 1.4f);
        }
        static readonly Vector3[] Round = { new Vector3(2, 0, 9), new Vector3(8, 0, 17.5f), new Vector3(12, 0, 25), new Vector3(1, 0, 29), new Vector3(-9, 0, 23), new Vector3(-9.5f, 0, 14) };

        void Boom(Frog f, Vector3 at)
        {
            boom = 1; Sfx.At("sonic", at, 1, .8f); for (int i = 0; i < list.Count; i++) if (list[i] != f) list[i].Cheer(.02f + i * .03f); Fx.Shake(.45f); Fx.HitStop(.05f);
            for (int i = 1; i <= 3; i++) Fx.Ring(at + Vector3.up * (.15f * i), 2.2f * i, i == 2 ? f.Style.Skin : (Color?)null);
            Fx.Splash(at, 2.6f); Fx.Puff(at + Vector3.up * .3f, Vector3.up * 3, Color.white, 1.6f, 18); G.Place.Ripple(at, 1);
        }
    }
}
