using UnityEngine;
using UnityEngine.Networking;

namespace Bumbershooter
{
    /// <summary>
    /// A tune on its way. Usually out of the game's own files. In a browser the tunes of the places and the ending lie beside the game instead
    /// (Builder.Web puts them there) and are fetched when they are first wanted, so nobody has to wait for music they have not reached yet.
    /// </summary>
    public sealed class Tape
    {
        readonly ResourceRequest shelf; readonly UnityWebRequest post; AudioClip clip;

        public Tape(string name)
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer || !name.Contains('_') && name != "finale") { shelf = Resources.LoadAsync<AudioClip>("Audio/Music/" + name); return; }
            post = UnityWebRequestMultimedia.GetAudioClip(Application.streamingAssetsPath + "/Music/" + name + ".m4a", AudioType.ACC); post.SendWebRequest();
        }

        public bool Done => shelf != null ? shelf.isDone : post.isDone;
        /// <summary>Null until Done, and after that only if there is no such tune.</summary>
        public AudioClip Clip
        {
            get
            {
                if (clip || !Done) return clip; if (shelf != null) return clip = shelf.asset as AudioClip;
                if (post.result == UnityWebRequest.Result.Success) clip = DownloadHandlerAudioClip.GetContent(post); else Debug.LogWarning("[Music] " + post.url + ": " + post.error); return clip;
            }
        }
        public void Free() { if (!Clip) return; if (shelf != null) Resources.UnloadAsset(clip); else { Object.Destroy(clip); post.Dispose(); } }
    }
}
