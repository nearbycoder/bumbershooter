using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Colours the UI borrows from the current place.</summary>
    public struct UiTheme { public Color Paper, PaperDark, Ink, Accent, AccentInk, Good; }

    /// <summary>
    /// The scenery: sky dome, mirror water, weather, props, light, fog and post for one of the four places (DESIGN.md).
    /// CONTRACT (owner: world agent). Keep these members.
    /// </summary>
    public sealed class Place
    {
        public int Index { get; private set; }
        public UiTheme Theme { get; private set; }
        /// <summary>World wind in m/s. Mostly +X. Gusts with time.</summary>
        public Vector3 Wind { get; private set; } = new Vector3(6, 0, 0);
        /// <summary>0 calm .. 1 full gust, for foliage, sound and flutter.</summary>
        public float Gust { get; private set; }
        /// <summary>Columns of rising air (x, radius, z). Standing in one lifts a floating player.</summary>
        public Vector3[] Updraughts { get; private set; } = { new Vector3(-9, 2.2f, 14), new Vector3(12, 2.2f, 17) };
        public Transform Root { get; private set; }

        public void Build(int index)
        {
            Index = index; if (Root) Object.Destroy(Root.gameObject); Root = new GameObject("Place").transform;
            Theme = new UiTheme { Paper = new Color(.98f, .94f, .84f), PaperDark = new Color(.9f, .83f, .68f), Ink = new Color(.16f, .19f, .3f), Accent = new Color(.95f, .66f, .2f), AccentInk = new Color(.2f, .14f, .1f), Good = new Color(.2f, .62f, .5f) };
        }
        public void Tick(float dt) { }
        public void Draw() { }
        /// <summary>A brolly, boot, frog or player touched the water: ripple.</summary>
        public void Ripple(Vector3 pos, float strength) { }
        /// <summary>The finale and the last-one moment: 0 = normal weather, 1 = rain stopped, sky clearing, sun through.</summary>
        public float Clearing { get; set; }
        public void Lightning() { }
    }
}
