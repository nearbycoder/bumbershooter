using UnityEngine;
using UnityEngine.Rendering;

namespace Bumbershooter
{
    /// <summary>
    /// Graphics drivers compile a shader when it is first drawn, and the picture stands still for that long (worst in browsers on Windows). So everything
    /// the title does not show, the twelve ceremony umbrellas above all, is compiled behind the loading picture. Only on OpenGL: Vulkan and its cousins
    /// need to know much more than the shader, keep what they built on disk, and crash when asked like this.
    /// </summary>
    public static class Warm
    {
        public static void Start()
        {
            if (SystemInfo.graphicsDeviceType is not (GraphicsDeviceType.OpenGLES3 or GraphicsDeviceType.OpenGLCore)) return;
            var c = new ShaderVariantCollection(); void Up(string shader, params string[] keys) { var s = Shader.Find(shader); if (s) c.Add(new ShaderVariantCollection.ShaderVariant(s, PassType.ScriptableRenderPipeline, keys)); }
            Up("Bumber/Fx"); Up("Bumber/FxHero"); Up("Bumber/Wheel"); Up("Bumber/Wake", "INSTANCING_ON"); for (int i = 0; i < BrollyLook.Kinds; i++) Up("Bumber/Brolly", "K" + i);
            c.WarmUp(); Object.Destroy(c);
        }
    }
}
