using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>First of its kind: light behind the brolly in your hand, and a luggage label that swings in with its name and worth.</summary>
    public sealed class Ceremony
    {
        public bool IsOpen { get; private set; }
        readonly RectTransform sheet, rays, label, cord; readonly RectTransform[] ray = new RectTransform[12];
        readonly Image[] rayPic = new Image[12], spark = new Image[10]; readonly TextMeshProUGUI name, worth, number; readonly CanvasGroup group, behind;
        Bounce swing = new Bounce(0), drop = new Bounce(0); float age;

        public Ceremony(Transform safe)
        {
            sheet = Kit.Sheet(safe, "ceremony", 12); group = sheet.Group(); group.blocksRaycasts = false; behind = Kit.Sheet(safe, "rays", -1).Group();
            rays = Kit.Box(behind.transform, "rays", .5f, .5f, 0, -50);
            for (int i = 0; i < ray.Length; i++)
            {
                rayPic[i] = Kit.Pic(rays, "ray", .5f, .5f, 0, 0, 1.15f); ray[i] = rayPic[i].rectTransform.Pivot(.5f, -.46f); ray[i].Turn(i * 360f / ray.Length);
            }
            for (int i = 0; i < spark.Length; i++) spark[i] = Kit.Pic(behind.transform, "spark", .5f, .5f, 0, 0, .9f);
            var hang = Kit.Box(sheet, "hang", .5f, .5f, 300, 150); label = Kit.Box(hang, "label", .5f, .5f, 0, 0, 620, 330).Pivot(.12f, .5f);
            cord = Kit.Pic(hang, "cord", .5f, .5f, 0, 0).rectTransform.Pivot(.965f, .66f); Kit.Pic(label, "luggage", .5f, .5f, 0, 0);
            number = Kit.Text(label, "", 34, Kit.Red, 0, .5f, 344, 96, 420, 40, Kit.Face.Body);
            name = Kit.Text(label, "", 74, Kit.Ink, 0, .5f, 350, 34, 450, 100).Fit(40); Kit.Patch(label, "rule", 0, .5f, 350, -24, 420, 10);
            Kit.Pic(label, "purse", 0, .5f, 262, -82, .62f);
            worth = Kit.Text(label, "", 72, Kit.Ink, 0, .5f, 314, -82, 250, 90, Kit.Face.Head, TextAlignmentOptions.Left); worth.rectTransform.Pivot(0, .5f);
            sheet.Show(false); behind.Show(false);
        }
        public void Open(int kind)
        {
            IsOpen = true; age = 0; sheet.Show(true); behind.Show(true); bool known = kind < 12; var d = Economy.Kinds[Mathf.Min(kind, 11)];
            name.text = known ? d.Name : "The Red One"; Kit.Begin(); if (known) { Kit.Put("No. "); Kit.Long(kind + 1); Kit.Put(" of 12"); } else Kit.Put("The last one");
            Kit.Into(number); Kit.Begin(); Kit.Long(known ? d.Value : 0); Kit.Put(" each"); Kit.Into(worth);
            for (int i = 0; i < ray.Length; i++) rayPic[i].color = (i % 2 == 0 ? Kit.C("fff2b8") : Kit.C("ffd873")).Fade(i % 2 == 0 ? .42f : .34f); swing.Snap(1);
            swing.To = 0; drop.Snap(0);
            drop.To = 1; Sfx.Ui("ceremony");
        }
        public void Close() { if (!IsOpen) return; IsOpen = false; drop.To = 0; }

        public void Tick(float dt)
        {
            if (!sheet.gameObject.activeSelf) return; age += dt; float d = drop.Step(dt, IsOpen ? 2.2f : 4, IsOpen ? .55f : 1);
            if (!IsOpen && d < .01f) { sheet.Show(false); behind.Show(false); return; }
            group.alpha = behind.alpha = Game.I.Ui.Title.IsOpen ? 0 : Mathf.Clamp01(d * 2); rays.Scale(Mathf.Max(.01f, d)); rays.Turn(Clock.RawNow * (Prefs.Calm ? 0 : 7));
            float s = swing.Step(dt, .85f, .22f); bool hand = GameInput.Device == Device.Touch; var hang = label.parent.Rect(); hang.anchoredPosition = hand ? new Vector2(292 + s * 260, 172 + s * 560) : new Vector2(316 + s * 260, 128 + s * 560); hang.Scale(hand ? .8f : 1);          // clear of the thumb's buttons
            label.Turn(-4 + s * 46 + (Prefs.Calm ? 0 : Mathf.Sin(age * 1.4f) * 1.6f)); cord.Turn(s * -50); cord.localScale = new Vector3(1 + s * .8f, 1, 1);
            for (int i = 0; i < spark.Length; i++)
            {
                float t = Mathf.Repeat(age * .7f + i * .618f, 1), a = i * 2.4f;
                spark[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (250 + t * 230) + new Vector2(0, -40);
                spark[i].transform.Scale(Mathf.Sin(t * Mathf.PI) * (.5f + i % 3 * .3f)); spark[i].rectTransform.Turn(t * 120 + i * 30);
            }
        }
    }
}
