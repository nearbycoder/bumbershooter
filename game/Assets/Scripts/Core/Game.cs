using UnityEngine;
using static Bumbershooter.Dev.PerfDev;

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
        public Player Player; public Launcher Launcher; public SecondWind Wind; public Ui Ui; public Calls Calls; public Finale Finale; public Travel Travel;

        /// <summary>World systems run behind the title, the shop and while travelling. Not while paused.</summary>
        public bool WorldRuns => !Paused;

        void Awake()
        {
            I = this; Events.Clear(); Application.targetFrameRate = -1;
            Dev.Args.Parse(); Dev.PerfDev.Begin();
            P = Save.Load() ?? Profile.New();
            GameInput.Init();
            Cam = new GameObject("Camera").AddComponent<Camera>(); Cam.tag = "MainCamera"; Cam.gameObject.AddComponent<AudioListener>();
            Quality.Init(Cam); Lap("save");
            Sfx.Init(); Music.Init(); Lap("sound"); Fx.Init(); Lap("fx");
            Place = new Place(); Lap("place"); Sky = new BrollyField(); Lap("brollies"); Boots = new Boots(); Stand = new Stand(); Frogs = new Frogs(); Crew = new Crew(); Lap("cast");
            Player = new Player(); Launcher = new Launcher(); Wind = new SecondWind(); Calls = new Calls(); Finale = new Finale(); Travel = new Travel(); Lap("player"); Ui = new Ui(); Lap("ui");
            Arrive();
            Ui.Title.Open(); Lap("title"); Warm.Start(); Lap("warm");
            Dev.Capture.Begin(this); Dev.Pilot.Begin(this); Dev.SoakDev.Begin(this);
        }

        /// <summary>(Re)builds the world for P.place.</summary>
        public void Arrive()
        {
            Place.Build(P.place); Lap("build place"); Sky.Reset(); Boots.Reset(); Lap("build sky"); Stand.Rebuild(); Frogs.Sync(); Crew.Sync(); Player.Reset(); Music.SetPlace(P.place); Lap("build cast");
            Events.PlaceChanged?.Invoke(P.place); Lap("build ui");
        }

        public void Play() { State = Travel.Active ? GameState.Travelling : GameState.Playing; Ui.Title.Close(); GameInput.CaptureMouse(true); }
        public void NewGame() { P = Profile.New(); Save.Write(P); Arrive(); Play(); Travel.Land(); }

        float saveIn = 10;
        void Update()
        {
            Frame(); Clock.Advance(); GameInput.Poll(); Intent left = default;
            for (int n = 0; Clock.Step(); n++)
            {
                if (n > 0) GameInput.Again();
                if (WorldRuns) World(Clock.Dt);
                if (n == 0) left = GameInput.Now;                 // what the world did not use is for the screens
            }
            GameInput.Now = left;
            Ui.Tick(Clock.Raw); Lap("ui"); Music.Tick(Clock.Raw); Sfx.Tick(Clock.Raw); Lap("sound");
            if (State == GameState.Playing && (saveIn -= Clock.Raw) < 0) { saveIn = 10; Save.Write(P); Lap("save"); }
        }
        void World(float dt)
        {
            if (State == GameState.Playing) { P.seconds += Clock.Beat; P.stay += Clock.Beat; Calls.Tick(dt); }
            if (State == GameState.Title) while (Travel.Active) { Travel.Tick(1); State = GameState.Title; }           // left on the way: the journey ends at once, behind the title
            Place.Tick(dt); Lap("place"); if (State != GameState.Travelling) Player.Tick(dt); Travel.Tick(dt); Launcher.Tick(dt); Lap("player"); Sky.Tick(dt); Lap("brollies"); Crew.Tick(dt); Lap("crew"); Boots.Tick(dt); Lap("boots"); Wind.Tick(dt); Frogs.Tick(dt); Lap("frogs"); Stand.Tick(dt); Finale.Tick(dt); Lap("stand"); Fx.Tick(dt); Lap("fx");
        }
        void LateUpdate()
        {
            Lap("engine update"); var c = Cam.transform; if (!Dev.Capture.TakeCamera(c) && !Finale.PlaceCamera(c) && !Travel.PlaceCamera(c)) Player.PlaceCamera();
            Lap("camera"); Finale.Draw(); Place.Draw(); Lap("draw place"); Sky.Draw(); Lap("draw brollies"); Boots.Draw(); Frogs.Draw(); Herd.Draw(); Troupe.Draw(); Lap("draw cast"); Fx.Draw(); Lap("draw fx");
        }
        void Keep() { if (State != GameState.Title) Save.Write(P); }                    // the title has saved already, or has nothing to save
        void OnApplicationPause(bool away) { if (away) Keep(); }
        void OnApplicationFocus(bool here) { if (!here) Keep(); }
        void OnApplicationQuit() => Keep();
    }
}
