using UnityEngine;

namespace Bumbershooter
{
    /// <summary>A brolly in your gloved fist, for the moments when the camera is not the player's own. Built at the same small, near scale as the view model, so nothing pokes through it.</summary>
    public sealed class Held
    {
        const float Small = Launcher.Small;
        public readonly Transform Brolly; readonly Transform hand;

        public Held(Transform brolly)
        {
            Brolly = brolly; hand = Models.Spawn("hand"); var glove = new Material(Shader.Find("Bumber/FxHero")) { name = "Hand" }; glove.SetFloat("_Metal", 0);
            foreach (var r in hand.GetComponentsInChildren<Renderer>()) { var all = r.sharedMaterials; for (int i = 0; i < all.Length; i++) all[i] = glove; r.sharedMaterials = all; }
            foreach (var t in hand.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Water.Layer;
        }

        public bool Visible { set { Brolly.gameObject.SetActive(value); hand.gameObject.SetActive(value); } }
        /// <summary>Opens the hand. The brolly belongs to somebody else.</summary>
        public void LetGo() => Object.Destroy(hand.gameObject);

        /// <summary>grip: from the eye to the fist, at full size. shaft: the way the handle leans. choke: how far up the handle the fist sits, 0..1.</summary>
        public void Place(Vector3 eye, Vector3 grip, Quaternion shaft, float turn, float size, float fold, float flutter, float flash = 0, float choke = .07f)
        {
            Brolly.SetPositionAndRotation(eye + (grip + shaft * (Vector3.up * (size * (1 - choke)))) * Small, shaft * Quaternion.Euler(0, turn, 0)); Brolly.localScale = Vector3.one * (size * Small); BrollyLook.SetFold(Brolly, fold, flutter, flash);
            hand.SetPositionAndRotation(eye + grip * Small, shaft * Quaternion.Euler(0, -72, 0) * Quaternion.Euler(-90, 0, 0)); hand.localScale = new Vector3(-1, 1, 1) * Small;
        }
    }
}
