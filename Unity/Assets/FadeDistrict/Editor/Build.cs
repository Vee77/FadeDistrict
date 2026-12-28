using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FadeDistrict.EditorTools
{
    public static class Build
    {
        const string Root = "Assets/FadeDistrict";
        const string ScenePath = Root + "/Practice.unity";

        [MenuItem("Fade District/Rebuild practice scene")]
        public static void Setup()
        {
            Directory.CreateDirectory(Root + "/Materials");
            PlayerSettings.productName = "Fade District";
            PlayerSettings.companyName = "Fade District";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Icon/app_icon.png");
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            foreach (var name in new[] { "Mobile_RPAsset", "PC_RPAsset" })
            {
                var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/{name}.asset");
                if (!rp) continue;
                rp.msaaSampleCount = 4;
                rp.renderScale = 1f;
                rp.shadowDistance = 1.6f;
                EditorUtility.SetDirty(rp);
            }

            var skinTex = Texture("skin.png", false);
            var skin = Mat("Skin", "FadeDistrict/Skin", m => { m.SetTexture("_BaseMap", skinTex); m.SetColor("_Tint", new Color(0.97f, 0.94f, 0.92f)); });
            var hair = Mat("Hair", "FadeDistrict/Hair", m => { });
            var eye = Surface("Eye", new Color(0.66f, 0.63f, 0.61f), 0.85f, Texture("eye.png", true), cutoff: 0.5f);
            var brow = Surface("Brow", new Color(0.55f, 0.40f, 0.30f), 0.05f, Texture("brow.png", true), blend: true);
            var lash = Surface("Lash", new Color(0.5f, 0.4f, 0.35f), 0.05f, Texture("lash.png", true), blend: true);
            var cape = Surface("Cape", new Color(0.085f, 0.080f, 0.078f), 0.12f, null, twoSided: true);
            var wall = Surface("Backdrop", Color.white, 0f, Backdrop(), unlit: true);
            var metal = Surface("Metal", new Color(0.3f, 0.3f, 0.31f), 0.6f, null);
            var clip = Surface("Clipping", new Color(0.27f, 0.19f, 0.13f), 0f, null, unlit: true, twoSided: true);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "/Materials/Studio.asset");
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, Root + "/Materials/Studio.asset");
                var tone = profile.Add<Tonemapping>(true);
                tone.mode.value = TonemappingMode.Neutral;
                AssetDatabase.AddObjectToAsset(tone, profile);
                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.value = 0.26f;
                vignette.smoothness.value = 0.5f;
                AssetDatabase.AddObjectToAsset(vignette, profile);
                EditorUtility.SetDirty(profile);
            }
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var app = new GameObject("Fade District").AddComponent<FadeApp>();
            string[] ids = { "", "_dre", "_reyes", "_kenji", "_walt" };
            app.heads = System.Array.ConvertAll(ids, id => AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Art/Head/head" + id + ".bytes"));
            app.skins = System.Array.ConvertAll(ids, id => Texture("skin" + id + ".png", true));
            app.eyes = System.Array.ConvertAll(ids, id => Texture("eye" + id + ".png", true));
            app.missionArt = Picture("mission_complete.png");
            app.missionSides = Picture("mission_sides.png");
            app.titleArt = Picture("title_shop.png");
            app.careerArt = Picture("career_shop.png");
            app.storeArt = Picture("store_shop.png");
            app.clipperArt = System.Array.ConvertAll(new[] { 0, 1, 2, 3, 4, 5 }, i => Picture($"clipper{i}.png"));
            app.capeArt = Numbered("cape", 14, false);
            app.capeCloth = Numbered("cloth", 14, true);
            app.stationArt = Numbered("station", 11, false);
            app.skinMaterial = skin; app.hairMaterial = hair; app.eyeMaterial = eye; app.browMaterial = brow;
            app.lashMaterial = lash; app.capeMaterial = cape; app.backdropMaterial = wall; app.metalMaterial = metal;
            app.clippingMaterial = clip; app.volume = profile;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.18f, 0.17f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        public static void BuildWindows()
        {
            Setup();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "../Builds/Windows/FadeDistrict.exe",
                target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"FDBUILD {report.summary.result} errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>A second Windows build, so testing works while the main one is open.</summary>
        public static void BuildCheck()
        {
            Setup();
            UnityEditor.Build.Reporting.BuildReport report;
            Sound(false);       // the test copy has no sound at all, so nobody has to hear a test run
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = "../Builds/Check/FadeDistrict.exe",
                    target = BuildTarget.StandaloneWindows64
                });
            }
            finally { Sound(true); }
            Debug.Log($"FDBUILD {report.summary.result} errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static void Sound(bool on)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
            settings.FindProperty("m_DisableAudio").boolValue = !on;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Writes the Xcode project. A Mac compiles it; signing happens later on the PC.</summary>
        public static void ExportIOS()
        {
            Setup();
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.fadedistrict.barber");
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;     // designed for a phone: no iPad listing or screenshots
            PlayerSettings.bundleVersion = "1.0";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "../Builds/iOS",
                target = BuildTarget.iOS
            });
            Debug.Log($"FDBUILD {report.summary.result} errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>The browser demo. Changes only settings the browser build reads.</summary>
        public static void BuildWeb()
        {
            Setup();
            // smaller head pictures in the browser only, to load faster and use less memory
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art/Head" }))
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                var web = imp.GetPlatformTextureSettings("WebGL");
                web.overridden = true;
                web.maxTextureSize = 1024;
                imp.SetPlatformTextureSettings(web);
                imp.SaveAndReimport();
            }
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.WebGL.template = "PROJECT:Fade";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;      // works on any host, whatever headers it sends
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "../Builds/Web",
                target = BuildTarget.WebGL
            });
            Debug.Log($"FDBUILD {report.summary.result} errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static Texture2D Texture(string file, bool alpha)
        {
            var path = $"{Root}/Art/Head/{file}";
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.sRGBTexture = true;
            imp.alphaIsTransparency = alpha;
            imp.maxTextureSize = 2048;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Flat screen art: kept at its own shape, no smaller copies.</summary>
        static Texture2D Picture(string file)
        {
            var path = $"{Root}/Art/Splash/{file}";
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D[] Numbered(string name, int count, bool repeats)
        {
            var all = new Texture2D[count];
            for (int i = 0; i < count; i++)
            {
                all[i] = Picture($"{name}{i}.png");
                if (!repeats) continue;
                var imp = (TextureImporter)AssetImporter.GetAtPath($"{Root}/Art/Splash/{name}{i}.png");
                imp.wrapMode = TextureWrapMode.Mirror;          // mirrored, so the joins do not show
                imp.mipmapEnabled = true;
                imp.SaveAndReimport();
            }
            return all;
        }

        /// <summary>Soft warm concrete with a pool of light behind the chair.</summary>
        static Texture2D Backdrop()
        {
            const string path = Root + "/Materials/backdrop.png";
            const int w = 1024, h = 576;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                float glow = Mathf.Exp(-((u - 0.5f) * (u - 0.5f) * 14f + (v - 0.62f) * (v - 0.62f) * 9f));
                float n = Mathf.PerlinNoise(u * 9f, v * 5f) * 0.55f + Mathf.PerlinNoise(u * 41f, v * 23f) * 0.3f
                        + Mathf.PerlinNoise(u * 190f, v * 107f) * 0.15f;
                float k = (0.055f + glow * 0.17f) * (0.72f + n * 0.56f);
                tex.SetPixel(x, y, new Color(k * 1.08f, k * 0.97f, k * 0.88f));
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Mat(string name, string shader, System.Action<Material> set)
        {
            var path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find(shader);
            set(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Surface(string name, Color color, float gloss, Texture2D tex, float cutoff = 0f, bool blend = false,
                                bool unlit = false, bool twoSided = false) =>
            Mat(name, "FadeDistrict/Surface", m =>
            {
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_Color", color);
                m.SetFloat("_Gloss", gloss);
                m.SetFloat("_Cutoff", blend ? 0.02f : cutoff);
                m.SetFloat("_Unlit", unlit ? 1 : 0);
                m.SetFloat("_SrcBlend", (float)(blend ? BlendMode.SrcAlpha : BlendMode.One));
                m.SetFloat("_DstBlend", (float)(blend ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
                m.SetFloat("_ZWrite", blend ? 0 : 1);
                m.SetFloat("_Cull", blend || twoSided ? 0 : 2);
                m.renderQueue = blend ? (int)RenderQueue.Transparent : -1;
            });
    }
}
