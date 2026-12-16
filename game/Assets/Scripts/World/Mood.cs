using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The palette and weather of a place. Every place has two: as it is, and with the clouds gone (Place.Clearing blends them). Colours are sRGB.</summary>
    public sealed class Mood
    {
        // sky, from straight up down to the horizon, and the glow in it
        public Color Top, Mid, Low, Haze, Glow; public Vector2 Sun; public float GlowWide = .6f, GlowTight = .4f;
        // painted clouds
        public Color CloudLit, CloudLitB, CloudBody, CloudShade; public float CloudLight = 1, Bank = 1, Ceiling = .5f, CloudHaze = .6f, Stars, Rays = .2f, FarRain = .3f, Swirl, Drift = .0006f, CeilingScale = .16f;
        // light on things. Key and Sun are (degrees right of straight ahead, degrees up)
        public Color KeyColor, AmbientSky, AmbientGround, AoTint, Rim; public Vector2 Key; public float KeyPower = 1, AmbientPower = 1, RimPower = .6f;
        // air
        public float FogMetres = 130, FogFall = .03f, FogMost = .97f, FogClear = 6, Mist = .5f;
        // water
        public Color WaterDeep, WaterShallow, Foam; public float Reflect = .42f, Glitter = 1, Mud = 1, Chop = 1;
        // weather
        public float Rain = .6f, WindBase = 6, WindGust = 5, GlowPower = 1; public Color RainColor = Color.white;
        // post
        public float Bloom = .55f, Contrast = 9, Saturation = 9; public Color ShadowTone = Color.grey, LightTone = Color.grey;

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static float L(float a, float b, float t) => a + (b - a) * t;
        static Color L(Color a, Color b, float t) => Color.LerpUnclamped(a, b, t);

        /// <summary>Writes the blend of a and b into this one.</summary>
        public void Blend(Mood a, Mood b, float t)
        {
            Top = L(a.Top, b.Top, t); Mid = L(a.Mid, b.Mid, t); Low = L(a.Low, b.Low, t); Haze = L(a.Haze, b.Haze, t); Glow = L(a.Glow, b.Glow, t); Sun = Vector2.Lerp(a.Sun, b.Sun, t); GlowWide = L(a.GlowWide, b.GlowWide, t); GlowTight = L(a.GlowTight, b.GlowTight, t);
            CloudLit = L(a.CloudLit, b.CloudLit, t); CloudLitB = L(a.CloudLitB, b.CloudLitB, t); CloudBody = L(a.CloudBody, b.CloudBody, t); CloudShade = L(a.CloudShade, b.CloudShade, t); CloudLight = L(a.CloudLight, b.CloudLight, t); Bank = L(a.Bank, b.Bank, t); Ceiling = L(a.Ceiling, b.Ceiling, t);
            CloudHaze = L(a.CloudHaze, b.CloudHaze, t); Stars = L(a.Stars, b.Stars, t); Rays = L(a.Rays, b.Rays, t); FarRain = L(a.FarRain, b.FarRain, t); Swirl = L(a.Swirl, b.Swirl, t); Drift = a.Drift; CeilingScale = a.CeilingScale;
            KeyColor = L(a.KeyColor, b.KeyColor, t); AmbientSky = L(a.AmbientSky, b.AmbientSky, t); AmbientGround = L(a.AmbientGround, b.AmbientGround, t); AoTint = L(a.AoTint, b.AoTint, t); Rim = L(a.Rim, b.Rim, t); Key = Vector2.Lerp(a.Key, b.Key, t);
            KeyPower = L(a.KeyPower, b.KeyPower, t); AmbientPower = L(a.AmbientPower, b.AmbientPower, t); RimPower = L(a.RimPower, b.RimPower, t);
            FogMetres = L(a.FogMetres, b.FogMetres, t); FogFall = L(a.FogFall, b.FogFall, t); FogMost = L(a.FogMost, b.FogMost, t); FogClear = L(a.FogClear, b.FogClear, t); Mist = L(a.Mist, b.Mist, t);
            WaterDeep = L(a.WaterDeep, b.WaterDeep, t); WaterShallow = L(a.WaterShallow, b.WaterShallow, t); Foam = L(a.Foam, b.Foam, t); Reflect = L(a.Reflect, b.Reflect, t); Glitter = L(a.Glitter, b.Glitter, t); Mud = L(a.Mud, b.Mud, t); Chop = L(a.Chop, b.Chop, t);
            Rain = L(a.Rain, b.Rain, t); WindBase = L(a.WindBase, b.WindBase, t); WindGust = L(a.WindGust, b.WindGust, t); GlowPower = L(a.GlowPower, b.GlowPower, t); RainColor = L(a.RainColor, b.RainColor, t);
            Bloom = L(a.Bloom, b.Bloom, t); Contrast = L(a.Contrast, b.Contrast, t); Saturation = L(a.Saturation, b.Saturation, t); ShadowTone = L(a.ShadowTone, b.ShadowTone, t); LightTone = L(a.LightTone, b.LightTone, t);
        }

        /// <summary>Holds its breath: everything a little darker, cooler and further away, so that one red thing is the brightest there is. k 0..1.</summary>
        public void Hush(float k)
        {
            Top = L(Top, Hex("5B74A6"), k * .75f); Mid = L(Mid, Hex("7F86B4"), k * .8f); Low = L(Low, Hex("A197BE"), k * .8f); Haze = L(Haze, Hex("A99CC0"), k * .85f); CloudLit = L(CloudLit, Hex("C6B4D2"), k * .85f); CloudLitB = L(CloudLitB, Hex("AFA2C8"), k * .85f); CloudBody = L(CloudBody, Hex("9288B4"), k * .85f); CloudShade = L(CloudShade, Hex("6A68A0"), k * .85f);
            KeyPower *= 1 - .3f * k; AmbientPower *= 1 - .22f * k; FogMetres *= 1 + k; Bloom *= 1 - .3f * k; Saturation -= 12 * k; GlowWide *= 1 - .4f * k;
        }

        public static Vector3 Direction(Vector2 at) => Quaternion.Euler(-at.y, at.x, 0) * Vector3.forward;

        // ---------------------------------------------------------------- the four places
        public static Mood Of(int place) => place switch { 0 => Bottom(), 1 => Row(), 2 => Gale(), _ => Eye() };

        static Mood Bottom() => new Mood
        {
            Top = Hex("6C9DAB"), Mid = Hex("A3C7C6"), Low = Hex("EDE2D2"), Haze = Hex("FFDFBE"), Glow = Hex("FFD09A"), Sun = new Vector2(-28, 10), GlowWide = .62f, GlowTight = .3f,
            CloudLit = Hex("FFF3D6"), CloudLitB = Hex("F4F1E2"), CloudBody = Hex("C4D4CD"), CloudShade = Hex("94B3B6"), Ceiling = .45f, Rays = .28f, FarRain = .35f,
            KeyColor = Hex("FFE2AE"), Key = new Vector2(-64, 36), KeyPower = 1.15f, AmbientSky = Hex("B4D0D6"), AmbientGround = Hex("8FA58C"), AmbientPower = .72f, AoTint = Hex("8C86C4"), Rim = Hex("FFE9AE"), RimPower = .7f,
            FogMetres = 165, FogMost = .88f, WaterDeep = Hex("3F6E70"), WaterShallow = Hex("8A8A58"), Foam = Hex("F7F3DE"), Rain = .45f, WindBase = 5.5f, WindGust = 4.5f, GlowPower = .8f,
        };
        static Mood Row() => new Mood
        {
            Top = Hex("4650A0"), Mid = Hex("8479C2"), Low = Hex("DD98AC"), Haze = Hex("FFC081"), Glow = Hex("FF9A58"), Sun = new Vector2(30, 3), GlowWide = .75f, GlowTight = .4f,
            CloudLit = Hex("FFC09A"), CloudLitB = Hex("D6A5D0"), CloudBody = Hex("9C86C6"), CloudShade = Hex("6A66B2"), Ceiling = .4f, Stars = .8f, Rays = .18f, FarRain = .25f,
            KeyColor = Hex("FFB98A"), Key = new Vector2(62, 26), KeyPower = .95f, AmbientSky = Hex("A9A4EA"), AmbientGround = Hex("A07AA6"), AmbientPower = .84f, AoTint = Hex("7A63B8"), Rim = Hex("FFB070"), RimPower = .9f,
            FogMetres = 150, FogClear = 12, WaterDeep = Hex("38407E"), WaterShallow = Hex("6A5C8C"), Foam = Hex("F6DCD6"), Rain = .5f, WindBase = 5, WindGust = 4, GlowPower = 2.4f, RainColor = Hex("FFE2C8"), Bloom = .8f,
        };
        static Mood Gale() => new Mood
        {
            Top = Hex("484873"), Mid = Hex("726E9C"), Low = Hex("84ADA8"), Haze = Hex("B4A6BC"), Glow = Hex("FA94AC"), Sun = new Vector2(-38, 3), GlowWide = .52f, GlowTight = .28f,
            CloudLit = Hex("D8B4D2"), CloudLitB = Hex("A7B8C4"), CloudBody = Hex("7D78A6"), CloudShade = Hex("555588"), Ceiling = .8f, CloudHaze = .5f, Rays = .12f, FarRain = .8f, Drift = .0022f,
            KeyColor = Hex("E9C6E0"), Key = new Vector2(-58, 30), KeyPower = .9f, AmbientSky = Hex("97A2CC"), AmbientGround = Hex("5E958C"), AmbientPower = .7f, AoTint = Hex("6A62B0"), Rim = Hex("FF8FBC"), RimPower = .95f,
            FogMetres = 135, FogMost = .93f, WaterDeep = Hex("2C5C66"), WaterShallow = Hex("4C8A80"), Foam = Hex("F2EAF0"), Rain = 1, WindBase = 9, WindGust = 8, Chop = 1.7f, GlowPower = 2, RainColor = Hex("DCE8F2"), Bloom = .65f,
        };
        static Mood Eye() => new Mood
        {
            Top = Hex("AEDFE0"), Mid = Hex("FFDDB0"), Low = Hex("F7C9B8"), Haze = Hex("F3C6C4"), Glow = Hex("FFD48A"), Sun = new Vector2(0, 58), GlowWide = .8f, GlowTight = .55f,
            CloudLit = Hex("FFF0CE"), CloudLitB = Hex("FFC9BE"), CloudBody = Hex("F6C4B4"), CloudShade = Hex("C19DC6"), Ceiling = .3f, CloudHaze = .45f, Rays = .9f, FarRain = 0, Swirl = 1, Drift = .0035f,
            KeyColor = Hex("FFE6B8"), Key = new Vector2(-30, 58), KeyPower = 1.15f, AmbientSky = Hex("FFD9D4"), AmbientGround = Hex("C9A6DC"), AmbientPower = .74f, AoTint = Hex("A07CC8"), Rim = Hex("FFE2A0"), RimPower = .9f,
            FogMetres = 170, FogFall = .02f, WaterDeep = Hex("B886AE"), WaterShallow = Hex("F6CBB6"), Foam = Hex("FFF6E6"), Rain = .05f, WindBase = 8, WindGust = 4, Mud = .5f, Chop = .38f, Reflect = .55f, GlowPower = 1.6f, Bloom = .9f,
        };

        /// <summary>The same place when the rain stops: the clouds part, the sun gets through, everything is warm and rinsed.</summary>
        public static Mood Clear(Mood m, int place)
        {
            var c = new Mood(); c.Blend(m, m, 0); bool eye = place == 3;
            c.Top = Color.Lerp(m.Top, Hex(eye ? "8FC9EC" : "5FA8DC"), .75f); c.Mid = Color.Lerp(m.Mid, Hex(eye ? "D5ECEC" : "A9DBEC"), .75f); c.Low = Color.Lerp(m.Low, Hex("FBE3CE"), .75f); c.Haze = Color.Lerp(m.Haze, Hex("FFD8AE"), .7f);
            c.Glow = Hex("FFD8A4"); c.GlowWide = eye ? .5f : .65f; c.GlowTight = eye ? .4f : .65f; c.Rays = .6f; c.FarRain = 0; c.Stars = 0; c.Bank = eye ? .9f : .5f; c.Ceiling = m.Ceiling * .25f; c.CloudHaze = .5f;
            c.CloudLit = Hex(eye ? "FFE9C2" : "FFF6E0"); c.CloudLitB = Hex(eye ? "FFD9BE" : "FFF0DA"); c.CloudBody = Color.Lerp(m.CloudBody, Hex(eye ? "FFDCC4" : "F3E6E0"), .75f); c.CloudShade = Color.Lerp(m.CloudShade, Hex(eye ? "F0BDBE" : "B9C8E0"), .75f);
            c.KeyColor = Hex("FFEBBE"); c.KeyPower = m.KeyPower * 1.3f; c.AmbientSky = Color.Lerp(m.AmbientSky, Hex(eye ? "FFEBD2" : "D6E6F0"), .55f); c.AmbientGround = Color.Lerp(m.AmbientGround, Hex(eye ? "FFC9B4" : "DCC79C"), eye ? .75f : .5f); c.AmbientPower = m.AmbientPower * .95f; c.Rim = Hex("FFE6A8");
            c.WaterDeep = Color.Lerp(m.WaterDeep, Hex("3E86A0"), eye ? .2f : .5f); c.FogMetres = m.FogMetres * 1.8f; c.Mist = .15f; c.Rain = 0; c.Chop = m.Chop * .55f; c.Glitter = 1.7f; c.GlowPower = .6f; c.WindBase = 4; c.WindGust = 2; c.Saturation = 14; return c;
        }
    }
}
