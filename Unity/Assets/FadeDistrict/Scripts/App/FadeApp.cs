using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FadeDistrict
{
    /// <summary>Builds the practice station at start-up and ties the parts together.</summary>
    public class FadeApp : MonoBehaviour
    {
        [Header("Set by Editor/Build.cs")]
        public TextAsset[] heads;
        public Texture2D[] skins, eyes;
        public Texture2D missionArt, missionSides, titleArt, careerArt, storeArt;
        public Texture2D[] clipperArt, capeArt, capeCloth, stationArt;
        /// <summary>Kept across the scene reload that seats the next man.</summary>
        public static int CustomerIndex;
        public Customer Customer => Customer.All[CustomerIndex];
        public Material skinMaterial, hairMaterial, eyeMaterial, browMaterial, lashMaterial, capeMaterial, backdropMaterial,
                        metalMaterial, clippingMaterial;
        public VolumeProfile volume;

        public HeadData Head { get; private set; }
        public HairField Field { get; private set; }
        public HairRenderer Hair { get; private set; }
        public ClipperTool Clipper { get; private set; }
        public OrbitCamera Orbit { get; private set; }
        public MeshCollider HeadCollider { get; private set; }
        public Feedback Feedback { get; private set; }
        public InputController Controls { get; private set; }
        public float LastStampMs { get; private set; }
        public TargetPreview Preview { get; private set; }
        public TargetHaircut Target { get; private set; }
        public int TargetIndex { get; private set; } = -1;
        public ScoreReport Report { get; private set; }
        public bool ShowGuides, ShowMistakes;
        public FadeCoach Coach { get; private set; }
        /// <summary>The coach is leading: guides on, a cut asked for, and nothing else on screen.</summary>
        public bool Coaching => ShowGuides && Coach != null && Report == null && !ShowMistakes && !ShowLengthMap;
        public int CoachAdvances { get; private set; }     // the screen calls it out when this goes up
        public string LastDone { get; private set; }
        const string FirstDone = "fd.firstDone";           // the first cut ever is an easy buzz
        float _measureAt;
        public int Slips { get; private set; }              // the screen warns when this goes up
        public int Ruined { get; private set; }             // sampled cells cut shorter than he asked for

        HairData _low, _high;
        System.Collections.Generic.List<int[]> _columns;
        readonly System.Collections.Generic.List<(Mesh, Material)> _previewParts = new();
        float _started;

        /// <summary>Picks what the customer is asking for (-1 is free practice) and sits a fresh head down.</summary>
        public void SelectTarget(int index, bool freshHead = true)
        {
            TargetIndex = index;
            Report = null;
            ShowMistakes = false;
            Target = index < 0 ? null : new TargetHaircut(FadeStyle.All[index], Field, Head.eyeY);
            if (Target != null)
            {
                _low.Set(Target.Low);
                _high.Set(Target.High);
                Preview.Show(Target);
            }
            if (freshHead) ResetHaircut();
            StartCoach();
        }

        void StartCoach()
        {
            Coach = Target == null ? null : new FadeCoach(Target.Style, Field, Head.eyeY);
            if (Coach == null) return;
            while (!Coach.Finished && Coach.Advance()) { }        // skip what is already cut
            Ruined = CountRuined();
            PickStepTool();
        }

        const int SlipCells = 20;       // a stray touch is forgiven, a real gouge is not

        int CountRuined()
        {
            int n = 0;
            for (int i = 0; i < Field.Length.Length; i += 7)
                if (Field.Density[i] >= 0.5f && Field.Length[i] < Target.Low[i] - 0.0015f) n++;
            return n;
        }

        public void CoachGo(int index)
        {
            if (Coach == null) return;
            Coach.Go(index);
            PickStepTool();
        }

        void PickStepTool()
        {
            if (!ShowGuides) return;
            var s = Clipper.Settings;
            var step = Coach.Current;
            s.guard = step.guard;
            s.lever = step.lever;
            s.trimmer = false;
            s.blend = false;
        }

        public void ToggleGuides()
        {
            ShowGuides = !ShowGuides;
            if (ShowGuides && Coach != null) { Coach.Measure(); PickStepTool(); }
        }

        void RunCoach()
        {
            // a paying client gets no safety net: go over the line and it stays cut
            Clipper.Limited = Coaching && Career.Mode != GameMode.Career && !Clipper.Settings.trimmer && !Coach.Current.Everywhere;
            if (Clipper.Limited)
            {
                Clipper.Ceiling = Head.eyeY + Coach.Current.height;
                Clipper.Above = Coach.Current.above;
            }
            if (!Coaching || Clipper.IsDown || Time.unscaledTime < _measureAt) return;
            _measureAt = Time.unscaledTime + 0.25f;
            int ruined = CountRuined();
            if (ruined > Ruined + SlipCells) Slips++;
            if (ruined > Ruined + SlipCells || ruined < Ruined) Ruined = ruined;     // it goes back down on undo
            Coach.Measure();
            var finishing = Coach.Current;
            if (!Coach.Advance()) return;
            LastDone = finishing.done;
            CoachAdvances++;
            if (Coach.Finished && !Testing) PlayerPrefs.SetInt(FirstDone, 1);
            if (!Coach.Finished) PickStepTool();
        }

        static bool _started_once;
#if UNITY_WEBGL
        public const bool Demo = true;             // the web demo: nothing on screen that cannot be used
#else
        public const bool Demo = false;
#endif
        public static bool Testing => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") >= 0;

        void Save()
        {
            if (Field != null && !Testing) ChairSave.Write(CustomerIndex, TargetIndex, Field.Length);
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationFocus(bool focused) { if (!focused) Save(); }
        void OnApplicationQuit() => Save();

        static int? _pendingStyle;              // set while the scene reloads for another man
        public bool HasPendingCut => _pendingStyle.HasValue;
        public int CustomerIndex_ => CustomerIndex;

        /// <summary>Seats a man and starts a cut from the home screen.</summary>
        public void StartCut(GameMode mode, int customer, int style)
        {
            Career.Mode = mode;
            if (!Testing) PlayerPrefs.SetInt("fd.firstDone", 1);      // they have chosen for themselves now
            if (customer == CustomerIndex)
            {
                ShowGuides = mode != GameMode.FreeCut;
                SelectTarget(style);
                Ui.ShowHome(false);
                return;
            }
            _pendingStyle = style;
            CustomerIndex = customer;
            Field = null;
            if (!Testing) ChairSave.Forget();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        public void StartCareer(int level)
        {
            if (Profile.DayOver) { Ui.ShowDayReport(); return; }      // close the books before the next man sits down
            Career.Level = level;
            Profile.OpenJob();
            var (customer, style) = Career.Levels[level];
            StartCut(GameMode.Career, customer, style);
        }

        public PracticeUI Ui { get; private set; }

        public void NextCustomer()
        {
            CustomerIndex = (CustomerIndex + 1) % Customer.All.Length;
            var next = Customer.All[CustomerIndex];
            Field = null;                       // the man leaving must not be saved over the next one
            if (!Testing) ChairSave.Forget();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        public void ResetHaircut()
        {
            Field.ResetHaircut();
            BrushedHim = false;
            if (Clippings) Clippings.Clear();
            if (Coach != null) CoachGo(0);
            Report = null;
            ShowMistakes = false;
            _started = Time.time;
        }

        public void Score()
        {
            if (Target == null) return;
            _columns ??= TargetHaircut.SampleColumns(HeadCollider, Head.eyeY);
            Report = Target.Judge(_columns, Time.time - _started);
            // only the job this client asked for counts towards the career
            if (Career.Mode == GameMode.Career && Career.Levels[Career.Level] == (CustomerIndex, TargetIndex))
            {
                Career.Record(Career.Level, Report.Stars);
                Profile.PayJob(Report, Target.Style, BrushedHim);
            }
        }

        /// <summary>A quick look at how the cut stands, for the meter on screen. Every fifth cell is near enough.</summary>
        public ScoreReport Glance()
        {
            _columns ??= TargetHaircut.SampleColumns(HeadCollider, Head.eyeY);
            return Target.Judge(_columns, 0f, 5);
        }

        public void CloseReport() => Report = null;

        /// <summary>Photographs him as he walked in and as he is now.</summary>
        public void TakeBeforeAndAfter()
        {
            var before = new float[Field.Length.Length];
            for (int i = 0; i < before.Length; i++) before[i] = Field.Initial(i);
            Preview.Compare(before, Field.Length);
        }

        public bool ShowLengthMap;
        public bool LeftHanded { get => Prefs.LeftHanded; set => Prefs.LeftHanded = value; }

        /// <summary>The neck brush is in hand instead of a blade.</summary>
        public bool Brushing;
        public bool BrushedHim { get; private set; }      // at least once on this cut
        public Clippings Clippings { get; private set; }
        public MeshCollider CapeCollider { get; private set; }
        public Vector3 BrushAt, BrushNormal;
        Vector3 _brushed;
        float _brushedAt;

        /// <summary>Whatever the finger is over that a brush can sweep: skin or cape.</summary>
        public bool HitSurface(Ray ray, out RaycastHit hit)
        {
            bool head = HeadCollider.Raycast(ray, out var onHead, 3f), cape = CapeCollider.Raycast(ray, out var onCape, 3f);
            hit = head && (!cape || onHead.distance < onCape.distance) ? onHead : onCape;
            return head || cape;
        }

        public void Sweep(Vector3 point, Vector3 normal)
        {
            float since = Time.unscaledTime - _brushedAt;
            Vector3 step = since < 0.25f ? point - _brushed : Vector3.zero;
            BrushAt = point;
            BrushNormal = normal;
            _brushed = point;
            _brushedAt = Time.unscaledTime;
            if (step.magnitude > 0.001f) BrushedHim = true;
            Clippings.Brush(point, step, 0.030f);
            if (step != Vector3.zero) Feedback.Brushed(step.magnitude / Mathf.Max(Time.unscaledDeltaTime, 0.004f) * 2.5f);
        }

        Light _key;
        ToolModels _tools;
        public bool ForceCursor;          // tests: show the tool without a finger down

        public static int DefaultStrandCount => Application.isMobilePlatform ? 70000 : 130000;

        void Awake()
        {
#if UNITY_WEBGL
            Application.targetFrameRate = -1;          // the browser paces the frames itself
#else
            Application.targetFrameRate = 60;
#endif
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // the first start of a session picks up whoever was left in the chair (never during automated tests)
            float[] saved = null;
            int savedStyle = -1;
            if (!_started_once && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") < 0)
            {
                var lengths = new float[HairField.Size * HairField.Size];
                if (ChairSave.Read(out var man, out savedStyle, lengths)) { saved = lengths; CustomerIndex = man; }
            }
            _started_once = true;

            var who = Customer;
            Head = HeadData.Load(heads[CustomerIndex].bytes);
            skinMaterial = new Material(skinMaterial);
            skinMaterial.SetTexture("_BaseMap", skins[CustomerIndex]);
            eyeMaterial = new Material(eyeMaterial);
            eyeMaterial.SetTexture("_BaseMap", eyes[CustomerIndex]);
            eyeMaterial.SetColor("_Color", who.eyeTint);
            browMaterial = new Material(browMaterial);
            browMaterial.SetColor("_Color", who.brow);
            ScalpMap.Fit(who.recede, who.forehead, Head.earTopY - Head.eyeY, who.density);
            Field = new HairField(Head, who.sideLength, who.topLength);
            Clipper = new ClipperTool(Field);
            // phones draw fewer, slightly thicker strands (to be tuned on a real device)
            if (Application.isMobilePlatform)
            {
                hairMaterial = new Material(hairMaterial);
                hairMaterial.SetFloat("_Width", 0.00030f);
            }
            Hair = new HairRenderer(Field, Head, hairMaterial, Application.isMobilePlatform ? DefaultStrandCount * 3 / 5 : DefaultStrandCount);

            BuildHead();
            BuildCape();
            BuildStudio();
            ApplyGear();

            // cut hair keeps the man's own colour, lifted a little so it reads on a black cape
            clippingMaterial = new Material(clippingMaterial);
            clippingMaterial.SetColor("_Color", Color.Lerp(who.hair * 1.8f, new Color(0.42f, 0.34f, 0.27f), 0.45f));
            Clippings = gameObject.AddComponent<Clippings>();
            Clippings.Init(clippingMaterial, HeadCollider, CapeCollider, Head.eyeY);
            Feedback = gameObject.AddComponent<Feedback>();
            Feedback.Init(Clippings);
            Controls = gameObject.AddComponent<InputController>();
            Controls.Init(this);
            _low = new HairData();
            _high = new HairData();
            _low.BindGlobal("_FDLow");
            _high.BindGlobal("_FDHigh");
            Preview = gameObject.AddComponent<TargetPreview>();
            Preview.Init(this, _previewParts);
            Orbit.Camera.cullingMask = ~(1 << TargetPreview.Layer);
            RenderPipelineManager.beginCameraRendering += LightFor;
            Ui = gameObject.AddComponent<PracticeUI>();
            Ui.Init(this);
            bool first = !Testing && PlayerPrefs.GetInt(FirstDone, 0) == 0;
            if (first && savedStyle != FadeStyle.Buzz) saved = null;
            int? pending = _pendingStyle;
            _pendingStyle = null;
            SelectTarget(pending ?? (saved != null ? savedStyle : first ? FadeStyle.Buzz : who.usualCut), false);
            ShowGuides = !Testing && !(Career.Mode == GameMode.FreeCut && (pending.HasValue || saved != null));
            if (ShowGuides) StartCoach();
            if (saved != null) { Field.Restore(saved); StartCoach(); Debug.Log($"FDSAVE restored {Customer.name}"); }
            AutoTest.AttachIfRequested(this);
        }

        public CustomerLife Life { get; private set; }

        void BuildHead()
        {
            var meshes = new Mesh[Head.parts.Length];
            Head.parts[0].TrimUnderCape(Head.eyeY - 0.142f);
            var materials = new[] { skinMaterial, eyeMaterial, browMaterial, lashMaterial };
            for (int i = 0; i < Head.parts.Length; i++)
            {
                var go = new GameObject(Head.parts[i].name);
                if (i == 1) Head.parts[i].DropCornea();
                if (i == 2) Head.parts[i].Shift(new Vector3(0f, 0f, -0.0011f));     // brows clear of a closing lid
                var mesh = meshes[i] = Head.parts[i].ToMesh();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = materials[i];
                _previewParts.Add((Instantiate(mesh), materials[i]));     // the reference pictures do not blink
                if (i > 1) r.shadowCastingMode = ShadowCastingMode.Off;
                if (i == 0)
                {
                    HeadCollider = go.AddComponent<MeshCollider>();
                    HeadCollider.sharedMesh = mesh;
                }
            }
            Life = gameObject.AddComponent<CustomerLife>();
            Life.Init(this, meshes[0], meshes[1], meshes[3]);
        }

        /// <summary>Puts whatever he owns and has chosen into the chair.</summary>
        public void ApplyGear()
        {
            _tools?.Destroy();
            _tools = new ToolModels(metalMaterial);
            Clipper.Settings.wide = Gear.Using(Gear.Kind.Clipper).width;
            capeMaterial.SetTexture("_BaseMap", capeCloth[Gear.Using(Gear.Kind.Cape).slot]);
            capeMaterial.color = new Color(0.82f, 0.80f, 0.78f);      // the cloth brings its own colour
        }

        /// <summary>A barber's cape from the neck down, which also hides where the bust ends.</summary>
        void BuildCape()
        {
            // find the neck
            float neckY = Head.eyeY - 0.142f;
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            foreach (var p in Head.Skin.positions)
                if (Mathf.Abs(p.y - neckY) < 0.006f && Mathf.Abs(p.x) < 0.09f) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            Vector3 c = (min + max) * 0.5f;
            float rx = (max.x - min.x) * 0.5f + 0.004f, rz = (max.z - min.z) * 0.5f + 0.004f;

            // height relative to the neck, half width, half depth, centre shift back
            var rings = new[]
            {
                new Vector4(0.012f, rx, rz, 0f), new Vector4(0.000f, rx + 0.006f, rz + 0.006f, 0f),
                new Vector4(-0.028f, rx + 0.078f, rz + 0.048f, 0.006f), new Vector4(-0.055f, 0.215f, 0.128f, 0.012f),
                new Vector4(-0.095f, 0.285f, 0.160f, 0.014f), new Vector4(-0.160f, 0.310f, 0.185f, 0.012f),
                new Vector4(-0.320f, 0.360f, 0.225f, 0.012f)
            };
            const int sides = 96;
            var verts = new Vector3[rings.Length * (sides + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new System.Collections.Generic.List<int>();
            for (int r = 0; r < rings.Length; r++)
            for (int s = 0; s <= sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                float fold = 1f + (Mathf.Sin(a * 13f + 0.7f) * 0.035f + Mathf.Sin(a * 29f) * 0.012f) * Mathf.Clamp01(r / 3f);
                int i = r * (sides + 1) + s;
                verts[i] = new Vector3(c.x + Mathf.Sin(a) * rings[r].y * fold, neckY + rings[r].x,
                                       c.z + rings[r].w - Mathf.Cos(a) * rings[r].z * fold);
                // the print is measured down the cloth, not by height, so it does not stretch over the shoulders
                float down = r == 0 ? 0f : -uvs[i - (sides + 1)].y * 0.22f + Vector3.Distance(verts[i], verts[i - (sides + 1)]);
                uvs[i] = new Vector2(s / (float)sides * 8f, -down / 0.22f);
                if (r == 0 || s == 0) continue;
                int p = i - (sides + 1);
                tris.AddRange(new[] { p - 1, p, i, p - 1, i, i - 1 });
            }
            var mesh = new Mesh { name = "cape", vertices = verts, uv = uvs, triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            var go = new GameObject("cape");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            capeMaterial = new Material(capeMaterial);          // the store changes its colour
            go.AddComponent<MeshRenderer>().sharedMaterial = capeMaterial;
            _previewParts.Add((mesh, capeMaterial));

            // cut hair and the brush need to find the cloth, from either side of it
            var both = new System.Collections.Generic.List<int>(tris);
            for (int i = 0; i < tris.Count; i += 3) both.AddRange(new[] { tris[i], tris[i + 2], tris[i + 1] });
            CapeCollider = go.AddComponent<MeshCollider>();
            CapeCollider.sharedMesh = new Mesh { name = "cape shape", vertices = verts, triangles = both.ToArray() };
        }

        void BuildStudio()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 12f;
            cam.fieldOfView = 28f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.050f, 0.047f);
            cam.allowMSAA = true;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            Orbit = camGo.AddComponent<OrbitCamera>();

            _key = new GameObject("key light").AddComponent<Light>();
            _key.type = LightType.Directional;
            _key.color = new Color(1f, 0.91f, 0.80f);
            _key.intensity = 1.25f;
            _key.shadows = LightShadows.Soft;
            _key.shadowStrength = 0.85f;
            _key.shadowBias = 0.02f;
            _key.shadowNormalBias = 0.25f;

            if (volume)
            {
                var v = new GameObject("post").AddComponent<Volume>();
                v.isGlobal = true;
                v.sharedProfile = volume;
            }

            // dark wall behind the chair; it turns with the camera so it is always behind the head
            var wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(wall.GetComponent<Collider>());
            wall.name = "backdrop";
            wall.transform.SetParent(camGo.transform, false);
            wall.transform.localPosition = new Vector3(0, 0, 3f);
            wall.transform.localScale = new Vector3(4.6f, 2.6f, 1f);
            var wr = wall.GetComponent<MeshRenderer>();
            wr.sharedMaterial = backdropMaterial;
            wr.shadowCastingMode = ShadowCastingMode.Off;

            Shader.SetGlobalColor("_FDHairColor", Customer.hair);
            Shader.SetGlobalFloat("_FDCurl", Customer.curl);
            Shader.SetGlobalColor("_FDAmbientUp", new Color(0.46f, 0.43f, 0.42f));
            Shader.SetGlobalColor("_FDAmbientDown", new Color(0.24f, 0.20f, 0.18f));
        }

        /// <summary>The key, fill and rim lights follow whoever is looking, so the side in view is always readable.</summary>
        void LightFor(ScriptableRenderContext context, Camera camera)
        {
            var turn = Quaternion.Euler(0f, camera.transform.eulerAngles.y, 0f);
            _key.transform.rotation = turn * Quaternion.Euler(38f, 34f, 0f);
            Shader.SetGlobalVector("_FDFillDir", turn * new Vector3(-0.85f, 0.10f, -0.5f).normalized);
            Shader.SetGlobalVector("_FDRimDir", turn * new Vector3(-0.5f, 0.45f, 0.74f).normalized);
        }

        void LateUpdate()
        {
            Shader.SetGlobalColor("_FDFillColor", new Color(0.33f, 0.37f, 0.46f));
            Shader.SetGlobalColor("_FDRimColor", new Color(0.85f, 0.66f, 0.45f));
            Shader.SetGlobalFloat("_FDShowMap", ShowMistakes && Target != null ? 2f : ShowLengthMap ? 1f : 0f);
            RunCoach();
            Orbit.Low = Brushing;
            // line height, wanted length, and whether to draw them
            Shader.SetGlobalVector("_FDGuide", !Coaching || Coach.Finished ? Vector4.zero
                : new Vector4(Coach.Current.Everywhere ? 10f : Head.eyeY + Coach.Current.height, Coach.Current.length, 0f, 1f));
            UpdateBrushVisuals();
            Hair.Upload();
            Hair.Draw(Orbit.Camera);
            Preview.Tick();

            float removed = Clipper.ConsumeRemoved(out var where, out var cells);
            Feedback.Tick(removed, cells, where, Clipper.Normal, Clipper.IsDown, Clipper.Settings);
        }

        void UpdateBrushVisuals()
        {
            bool show = Controls.ShowCursor || ForceCursor;
            var s = Clipper.Settings;
            Vector3 p = Clipper.Position, n = Clipper.Normal, a = Clipper.Across, l = Clipper.Along;
            Shader.SetGlobalVector("_FDBrushPos", new Vector4(p.x, p.y, p.z, show && !Brushing ? 1 : 0));
            Shader.SetGlobalVector("_FDBrushNormal", n);
            Shader.SetGlobalVector("_FDBrushAcross", new Vector4(a.x, a.y, a.z, s.HalfWidth));
            Shader.SetGlobalVector("_FDBrushAlong", new Vector4(l.x, l.y, l.z, s.HalfDepth));
            if (show && Brushing) _tools.PoseBrush(BrushAt, BrushNormal);
            else if (show && !ShowLengthMap) _tools.Pose(s, p, n, l, Clipper.Rise, Clipper.IsDown);
            else _tools.Hide();
        }

        /// <summary>Drag with timing, for the performance overlay.</summary>
        public void Cut(Vector3 point, Vector3 normal)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Clipper.Drag(point, normal);
            LastStampMs = (float)sw.Elapsed.TotalMilliseconds;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= LightFor;
            Hair?.Dispose();
            _low?.Release();
            _high?.Release();
        }
    }
}
