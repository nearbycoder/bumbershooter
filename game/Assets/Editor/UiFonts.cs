using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace BumbershooterEditor
{
    /// <summary>
    /// Bakes the two typefaces (art/ui/fonts, both OFL) into signed distance field atlases under Resources/Ui/Fonts, with the
    /// materials the interface uses. Run once after changing a font: tools/unity.sh run BumbershooterEditor.UiFonts.Bake
    /// </summary>
    public static class UiFonts
    {
        const string Out = "Assets/Resources/Ui/Fonts/";
        static readonly Color Ink = new Color32(28, 35, 80, 255);

        public static void Bake()
        {
            Directory.CreateDirectory(Out);
            var head = Face("LondrinaSolid-Black", "Londrina", 92, 15);
            var body = Face("Grandstander-Bold", "Grandstander", 76, 11);
            head.fallbackFontAssetTable = new List<TMP_FontAsset> { body }; body.fallbackFontAssetTable = new List<TMP_FontAsset> { head };
            EditorUtility.SetDirty(head); EditorUtility.SetDirty(body);
            Outlined(head, "LondrinaInk", .30f, .5f); Outlined(body, "GrandstanderInk", .34f, .5f);
            Settings(head);
            AssetDatabase.SaveAssets(); Debug.Log("[Builder] fonts baked");
        }

        static TMP_FontAsset Face(string file, string name, int points, int padding)
        {
            string ttf = Path.GetFullPath(Path.Combine(Application.dataPath, "../../art/ui/fonts", file + ".ttf")), path = Out + name + ".asset";
            var f = TMP_FontAsset.CreateFontAsset(ttf, 0, points, padding, GlyphRenderMode.SDFAA, 2048, 1024);
            var all = new List<uint>(); for (uint c = 32; c < 127; c++) all.Add(c); for (uint c = 161; c < 256; c++) all.Add(c);
            foreach (char c in " …‘’“”–—•▸∞→") all.Add(c);
            f.TryAddCharacters(all.ToArray(), out var missing, true);
            Debug.Log($"[Builder] {name}: {f.characterTable.Count} characters on {f.atlasTextures.Length} atlas, missing {(missing == null ? 0 : missing.Length)}");
            f.atlasPopulationMode = AtlasPopulationMode.Static; f.name = name; f.atlasTextures[0].name = name + " Atlas"; f.material.name = name;
            AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(f, path);
            AssetDatabase.AddObjectToAsset(f.atlasTextures[0], f); AssetDatabase.AddObjectToAsset(f.material, f);
            var s = new SerializedObject(f); s.FindProperty("m_SourceFontFilePath").stringValue = ""; s.ApplyModifiedPropertiesWithoutUndo();          // a path on this computer is nobody's business
            return f;
        }

        /// <summary>Same face with a fat navy outline and a short hard shadow: readable over any sky.</summary>
        static void Outlined(TMP_FontAsset font, string name, float width, float drop)
        {
            var m = new Material(font.material) { name = name }; string path = Out + name + ".mat";
            m.EnableKeyword("OUTLINE_ON"); m.SetFloat("_OutlineWidth", width); m.SetFloat("_FaceDilate", width); m.SetColor("_OutlineColor", Ink);
            m.EnableKeyword("UNDERLAY_ON"); m.SetColor("_UnderlayColor", new Color(Ink.r, Ink.g, Ink.b, .55f)); m.SetFloat("_UnderlayOffsetX", .12f); m.SetFloat("_UnderlayOffsetY", -drop); m.SetFloat("_UnderlayDilate", width); m.SetFloat("_UnderlaySoftness", .12f);
            AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path);
        }

        static void Settings(TMP_FontAsset font)
        {
            const string path = "Assets/Resources/TMP Settings.asset";
            if (!AssetDatabase.LoadAssetAtPath<Object>(path)) AssetDatabase.CopyAsset("Packages/com.unity.ugui/Package Resources/TMP Settings.asset", path);
            var s = new SerializedObject(AssetDatabase.LoadAssetAtPath<TMP_Settings>(path));
            s.FindProperty("m_defaultFontAsset").objectReferenceValue = font; s.FindProperty("m_UseOSFontFallbacks").boolValue = false; s.FindProperty("m_warningsDisabled").boolValue = true; s.FindProperty("m_enableEmojiSupport").boolValue = false;
            s.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
