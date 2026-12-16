using UnityEngine;

namespace Bumbershooter
{
    public enum GameState { Title, Playing, Travelling, Finale }

    /// <summary>Builds the whole game in code and ticks it in a fixed order. The only singleton.</summary>
    public sealed class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        public Profile P;
        public GameState State = GameState.Title;
        public bool Paused;
        public Camera Cam;

        public Place Place; public BrollyField Sky; public Boots Boots; public Frogs Frogs; public Crew Crew; public Stand Stand;
        public Player Player; public Launcher Launcher; public Ui Ui; public Calls Calls; public Finale Finale; public Travel Travel;

        /// <summary>World systems run behind the title, the shop and while travelling. Not while paused.</summary>
        public bool WorldRuns => !Paused;

        void Awake()
        {
            I = this; Events.Clear(); Application.targetFrameRate = -1;
            Dev.Args.Parse();
            P = Save.Load() ?? Profile.New();
            GameInput.Init();
            Cam = new GameObject("Camera").AddComponent<Camera>(); Cam.tag = "MainCamera"; Cam.gameObject.AddComponent<AudioListener>();
            Quality.Init(Cam);
            Sfx.Init(); Music.Init(); Fx.Init();
            Place = new Place(); Sky = new BrollyField(); Boots = new Boots(); Stand = new Stand(); Frogs = new Frogs(); Crew = new Crew();
            Player = new Player(); Launcher = new Launcher(); Calls = new Calls(); Finale = new Finale(); Travel = new Travel(); Ui = new Ui();
            Arrive();
            Ui.Title.Open();
            Dev.Capture.Begin(this); Dev.Pilot.Begin(this);
        }

        /// <summary>(Re)builds the world for P.place.</summary>
        public void Arrive()
        {
            Place.Build(P.place); Sky.Reset(); Boots.Reset(); Stand.Rebuild(); Frogs.Sync(); Crew.Sync(); Player.Reset(); Music.SetPlace(P.place);
            Events.PlaceChanged?.Invoke(P.place);
        }

        public void Play() { State = GameState.Playing; Ui.Title.Close(); GameInput.CaptureMouse(true); }
        public void NewGame() { P = Profile.New(); Save.Write(P); Arrive(); Play(); Travel.Land(); }

        float saveIn = 10;
        void Update()
        {
            Clock.Advance(); GameInput.Poll();
            float dt = Clock.Dt;
            if (WorldRuns)
            {
                if (State == GameState.Playing) { P.seconds += dt; Calls.Tick(dt); }
                Place.Tick(dt); if (State != GameState.Travelling) Player.Tick(dt); Travel.Tick(dt); Launcher.Tick(dt); Sky.Tick(dt); Crew.Tick(dt); Boots.Tick(dt); Frogs.Tick(dt); Stand.Tick(dt); Finale.Tick(dt); Fx.Tick(dt);
            }
            Ui.Tick(Clock.Raw); Music.Tick(Clock.Raw); Sfx.Tick(Clock.Raw);
            if (State == GameState.Playing && (saveIn -= Clock.Raw) < 0) { saveIn = 10; Save.Write(P); }
        }
        void LateUpdate()
        {
            var c = Cam.transform; if (!Dev.Capture.TakeCamera(c) && !Finale.PlaceCamera(c) && !Travel.PlaceCamera(c)) Player.PlaceCamera();
            Place.Draw(); Sky.Draw(); Boots.Draw(); Frogs.Draw(); Fx.Draw();
        }
        void OnApplicationPause(bool p) { if (p && State == GameState.Playing) Save.Write(P); }
        void OnApplicationQuit() { if (State == GameState.Playing) Save.Write(P); }
    }
}
