using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// How umbrellas look: procedural meshes (near, far), one material per kind, fold animation in the vertex shader.
    /// Kinds 0..11 are Economy.Kinds, 12 is the Red One, 13 is the player's own patchwork brolly.
    ///
    /// Model space: the shaft is the Y axis, canopy rim plane at y = 0 when open, canopy radius 1, top spike (ferrule) tip at
    /// y = +TipY, handle end at y = -HandleY. Closed, the canopy wraps the shaft between them.
    /// A landed brolly is upside down (spike in the mud, handle in the air).
    /// Per-instance vector: x = fold (0 open .. 1 closed, may overshoot a little), y = white flash 0..1, z = random seed 0..1,
    /// w = flutter strength 0..1.
    /// CONTRACT (owner: brolly agent). Keep these members.
    /// </summary>
    public static class BrollyLook
    {
        public const float TipY = .42f, HandleY = 1.0f;
        public static void Init() { }
        /// <summary>Draws up to 1023-sized slices itself, so count may be anything up to the array length.</summary>
        public static void Draw(int kind, bool near, Matrix4x4[] matrices, Vector4[] inst, int count) { }
        /// <summary>A single brolly as a GameObject (ceremony, Stand, your own). Set its fold with SetFold.</summary>
        public static Transform Prop(int kind, Transform parent = null) { var t = new GameObject("brolly " + kind).transform; t.SetParent(parent, false); return t; }
        public static void SetFold(Transform prop, float fold, float flutter = 0, float flash = 0) { }
        /// <summary>Main canopy colour, for particles, UI tints and popups.</summary>
        public static Color Tint(int kind) => Color.HSVToRGB(kind / 14f, .6f, .95f);
    }
}
