using UnityEngine;

namespace Bumbershooter
{
    /// <summary>You: wading, looking, floating on your own brolly, reaching for things. CONTRACT (owner: gameplay agent).</summary>
    public sealed class Player
    {
        public Vector3 Pos; public float Yaw, Pitch;
        public Vector3 Eye => Pos + Vector3.up * Layout.EyeHeight;
        public Vector3 Aim => Quaternion.Euler(-Pitch, Yaw, 0) * Vector3.forward;
        public bool Floating { get; private set; }
        /// <summary>Kind in your hand (first of its kind, or taken from a frog), or -1.</summary>
        public int Holding { get; set; } = -1;
        public void Reset() { Pos = Vector3.zero; Yaw = 0; Pitch = 8; Holding = -1; }
        public void Tick(float dt) { }
        /// <summary>Puts the camera at the eye with bob, lean, recoil and shake. The finale takes the camera over when it wants.</summary>
        public void PlaceCamera() { var c = Game.I.Cam.transform; if (Dev.Capture.TakeCamera(c)) return; c.position = Eye; c.rotation = Quaternion.Euler(-Pitch, Yaw, 0); }
    }
}
