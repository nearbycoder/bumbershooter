using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Owns every screen. Built in code on one root canvas (plus nested canvases for things that move every frame).
    /// Must support capture: Ui.SetCapture(cam) switches all canvases to Screen Space - Camera on a UI camera so offscreen
    /// renders include the interface. CONTRACT (owner: ui agent).
    /// </summary>
    public sealed class Ui
    {
        public TitleScreen Title = new TitleScreen(); public Hud Hud = new Hud(); public Shop Shop = new Shop(); public Radio Radio = new Radio();
        public Ceremony Ceremony = new Ceremony(); public PauseMenu Pause = new PauseMenu();
        /// <summary>A screen that wants the mouse/pad is open (shop, pause, title).</summary>
        public bool Modal => Title.IsOpen || Shop.IsOpen || Pause.IsOpen;
        public void Tick(float dt) { }
        public void SetCapture(Camera cam) { }
        /// <summary>Full-screen fade used by travelling and the finale. 0 clear .. 1 covered.</summary>
        public void Fade(float amount, Color color) { }
        /// <summary>Hides the whole interface (trailer shots, finale).</summary>
        public bool Hidden { get; set; }
    }

    public sealed class TitleScreen { public bool IsOpen { get; private set; } public void Open() { IsOpen = true; } public void Close() { IsOpen = false; } }

    /// <summary>The kit roll: five tabs (brollies, frogs, crew, ledger, onward) + cash in.</summary>
    public sealed class Shop { public bool IsOpen { get; private set; } public void Open(int tab = -1) { IsOpen = true; } public void Close() { IsOpen = false; } }

    public sealed class PauseMenu { public bool IsOpen { get; private set; } public void Open() { IsOpen = true; } public void Close() { IsOpen = false; } }

    public enum Glyph { None, Move, Look, Fire, Interact, Shop, Cash, Float }

    public sealed class Hud
    {
        /// <summary>One small prompt near the bottom: a key/button/touch glyph plus at most three words. Call every frame it should show.</summary>
        public void Prompt(Glyph glyph, string words) { }
        /// <summary>Buttons arrive: the purse counts up and bounces.</summary>
        public void PurseKick() { }
        /// <summary>Screen position of the purse in viewport space, target of the button fountain.</summary>
        public Vector2 PurseViewport => new Vector2(.08f, .92f);
        public void Sticker(int index) { }
        public void PlaceCard(string name) { }
    }

    /// <summary>Nan on the wind-up wireless. Dumb widget: Calls drives it.</summary>
    public sealed class Radio
    {
        public bool IsOpen { get; private set; }
        /// <summary>The wireless pops up buzzing; the player can take it (Interact) or not (Decline).</summary>
        public void Ring(bool on) { }
        public void Open() { IsOpen = true; }
        /// <summary>Shows a line; letters = how many are visible so far (typewriter is driven by Calls).</summary>
        public void Line(bool nan, string text, int letters) { }
        public void Close() { IsOpen = false; }
    }

    /// <summary>First of its kind: name card around the brolly in your hand.</summary>
    public sealed class Ceremony { public bool IsOpen { get; private set; } public void Open(int kind) { IsOpen = true; } public void Close() { IsOpen = false; } }
}
