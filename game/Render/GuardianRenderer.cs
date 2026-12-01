using System;
using Godot;
using Vivarium.Game.App;
using Vivarium.Sim.Core;
using Vivarium.Sim.Guardians;
using Vivarium.Sim.World;

namespace Vivarium.Game.Render;

/// <summary>
/// Controls the visual representation, skeletal animation blending,
/// and terrain contact of the island's unique Guardian Animal.
/// Loads the high-fidelity GLB asset from res://assets/guardians/{archetype}/guardian.glb.
/// </summary>
public partial class GuardianRenderer : Node3D
{
    private VivariumWorld? _w;
    private Node3D? _instance;
    private AnimationPlayer? _animPlayer;
    private Skeleton3D? _skeleton;
    private GuardianDef? _def;

    // Motion smoothing
    private Vector3 _prevPos;
    private Vector3 _curPos;
    private Vector3 _shownPos;
    private float _prevHeading;
    private float _curHeading;
    private float _shownHeading;
    private float _prevShownHeading;
    private double _prevT;
    private double _curT;
    private string _currentAnim = "";
    private float _groundOffset;

    public Camera3D? Camera { get; set; }
    public int Quality { get; set; } = 1;
    public bool Drawn { get; private set; }
    public bool OffScreen { get; private set; }
    public Vector3 DisplayPosition => GlobalPosition;
    public bool IsClimbing => _w?.Guardian?.Activity == GuardianActivity.Climb;
    public FloraRenderer? Vegetation { get; set; }
    public GuardianAppendageModifier? AppendageContact { get; private set; }
    public GuardianVegetationContact? ShrubContact { get; private set; }
    public GuardianTerrainLegModifier? LegContact { get; private set; }
    public GuardianSkinContact? SkinContact { get; private set; }
    public GuardianBreathingModifier? BreathingModifier { get; private set; }
    public GuardianHeadTracker? HeadTracker { get; private set; }
    public GuardianSecondaryMotion? SecondaryMotion { get; private set; }
    public GuardianWaterContact? WaterContact { get; private set; }
    private readonly System.Collections.Generic.List<ShaderMaterial> _guardianMaterials = new();
    public float BodyTrunkCorrection { get; private set; }
    /// <summary>Wall time of each step of the most recent guardian build, in milliseconds.</summary>
    public readonly System.Collections.Generic.Dictionary<string, double> BuildTimings = new();
    /// <summary>Diagnostic studio support only; null uses production terrain/root contact.</summary>
    public float? ReviewSupportPlaneHeight { get; set; }
    public Func<Vector3, float>? ReviewGroundSample { get; set; }
    public bool UseLocalFootholds => _def?.Archetype is not "canopy_serpent";
    public bool FootTargetAllowed(Vector3 point) => _w?.PilotTree?.BlocksTrunk(new Vec2(point.X, point.Z)) != true;
    public float SupportHeight(Vector3 point)
    {
        if (ReviewGroundSample != null) return ReviewGroundSample(point);
        if (ReviewSupportPlaneHeight.HasValue) return ReviewSupportPlaneHeight.Value;
        if (_w == null) return point.Y;
        var xz = new Vec2(point.X, point.Z);
        // A ground-following boa that brushes a vertical trunk must resolve
        // its side, not acquire the tree roof as an instantaneous support target.
        // Preserve real root shelves and support on top of the trunk.
        if ((AppendageContact?.ContinuousGroundedBody == true || UseLocalFootholds || _def?.Archetype == "great_ground") && _w.PilotTree is { } tree &&
            tree.BlocksTrunk(xz) && point.Y < tree.BaseHeight + tree.Def.TrunkHeight - .05)
            return (float)_w.SurfaceHeight(xz);
        return (float)_w.GroundHeight(xz);
    }

    static readonly string[] BodyBoneNames = { "Pelvis", "Spine1", "Chest", "Lumbar", "Neck", "Head", "Snout", "Body", "Body0", "Body1", "Body2", "Body3" };
    // Skin regions sampled by the trunk-avoidance solver. Hoisted: the eight
    // iterations used to allocate a fresh string array every pass, every frame.
    static readonly string[] LimbContactBones = { "Hand_L", "Hand_R", "Foot_L", "Foot_R", "Body", "Head" };
    int[] _bodyBoneIdx = new int[BodyBoneNames.Length];
    int[] _handFootBoneIdx = System.Array.Empty<int>();
    int _attachmentBoneIdx = -1;
    Skeleton3D? _boneCacheSkeleton;
    object? _boneCacheAppendage;
    int _boneCacheCount = -1;

    // Skeleton modifiers are disabled while the guardian is frustum-culled: their
    // constraint solves are the dominant per-frame CPU cost and nothing samples
    // them off screen. The list is captured once per build so culling never
    // allocates or walks the scene tree.
    private readonly System.Collections.Generic.List<SkeletonModifier3D> _skeletonModifiers = new();
    private bool _modifiersActive = true;
    // Last uploaded shader parameters. Uniforms are only re-uploaded when a value
    // actually changes; wetness/water line/contact sphere are static on most frames.
    private bool _shaderParametersPrimed;
    private float _lastWetness = -1f;
    private float _lastWaterLevel = float.NegativeInfinity;
    private Vector3 _lastContactSphere = new(float.MaxValue, float.MaxValue, float.MaxValue);
    private float _lastContactRadius = -1f;
    private float _lastContactDisplacement = -1f;
    private float _lastDayNight = -1f;

    // Bone indices are cached per skeleton instance; refreshed if the skeleton,
    // its bone count, or the appendage config changes.
    void EnsureBoneCache()
    {
        if (_skeleton == null) return;
        int count = _skeleton.GetBoneCount();
        if (ReferenceEquals(_boneCacheSkeleton, _skeleton) && ReferenceEquals(_boneCacheAppendage, AppendageContact) && _boneCacheCount == count) return;
        for (int i = 0; i < BodyBoneNames.Length; i++) _bodyBoneIdx[i] = _skeleton.FindBone(BodyBoneNames[i]);
        var list = new System.Collections.Generic.List<int>();
        for (int b = 0; b < count; b++)
        {
            string n = _skeleton.GetBoneName(b);
            if (n.Contains("Hand") || n.Contains("Foot")) list.Add(b);
        }
        _handFootBoneIdx = list.ToArray();
        _attachmentBoneIdx = AppendageContact == null ? -1
            : _skeleton.FindBone(AppendageContact.ChainPrefix + AppendageContact.FirstTailIndex.ToString(AppendageContact.ChainIndexFormat));
        _boneCacheSkeleton = _skeleton; _boneCacheAppendage = AppendageContact; _boneCacheCount = count;
    }

    /// <summary>Suspends the procedural skeleton modifier stack while the guardian is
    /// outside the camera frustum. Contact, breathing, head tracking and secondary
    /// motion are invisible then, and their constraint solvers dominate guardian CPU.</summary>
    private void SetSkeletonModifiersActive(bool active)
    {
        if (_modifiersActive == active) return;
        _modifiersActive = active;
        for (int i = 0; i < _skeletonModifiers.Count; i++)
        {
            var modifier = _skeletonModifiers[i];
            if (GodotObject.IsInstanceValid(modifier)) modifier.Active = active;
        }
    }

    public void Build(VivariumWorld w)
    {
        _w = w;
        _guardianMaterials.Clear();
        _skeletonModifiers.Clear();
        _modifiersActive = true;
        _shaderParametersPrimed = false;
        SkinContact = null;
        // Loading a guardian is the longest single stage of a world start, so the
        // individual costs are timed and reported instead of guessed at.
        var buildTimer = System.Diagnostics.Stopwatch.StartNew();
        double mark = 0;
        void Mark(string name) { double now = buildTimer.Elapsed.TotalMilliseconds; BuildTimings[name] = now - mark; mark = now; }
        BuildTimings.Clear();
        if (_instance != null)        {
            RemoveChild(_instance);
            _instance.QueueFree();
            _instance = null;
            _animPlayer = null;
            _skeleton = null;
            AppendageContact = null;
            LegContact = null;
            BreathingModifier = null;
            HeadTracker = null;
            SecondaryMotion = null;
            if (ShrubContact != null) { ShrubContact.QueueFree(); ShrubContact = null; }
            if (WaterContact != null) { WaterContact.QueueFree(); WaterContact = null; }
        }

        if (w.Guardian == null) return;

        _def = GuardianCatalog.Find(w.Guardian.ArchetypeId);
        if (_def == null) return;

        string glbPath = $"res://assets/guardians/{_def.Archetype}/guardian.glb";
        // The guardian model is the largest asset in the game. When the world
        // start knows which guardian it will need, the load is started on a
        // worker thread so the island, water, props and tree are prepared while
        // the model is still streaming in.
        var threaded = PreloadGuardians.TryTake(glbPath);
        if (ResourceLoader.Exists(glbPath))
        {
            try
            {
                PackedScene? scene = threaded;
                if (scene == null)
                {
                    var status = ResourceLoader.LoadThreadedGetStatus(glbPath);
                    if (status == ResourceLoader.ThreadLoadStatus.Loaded) scene = ResourceLoader.LoadThreadedGet(glbPath) as PackedScene;
                    else if (status == ResourceLoader.ThreadLoadStatus.InProgress) scene = null;
                }
                if (scene == null) scene = GD.Load<PackedScene>(glbPath);
                Mark("LoadPackedScene");
                if (scene != null)
                {
                    if (_def.Archetype == "woodland_omnivore" && Array.IndexOf(Main.UserArgs, "--guardian-review") >= 0
                        && Main.ArgAfter("--guardian-coati-model-candidate") is { } modelPath)
                    {
                        using var document = new GltfDocument();
                        using var state = new GltfState();
                        if (document.AppendFromFile(modelPath, state) != Error.Ok)
                            throw new InvalidOperationException("Could not load coati model candidate: " + modelPath);
                        _instance = document.GenerateScene(state) as Node3D
                            ?? throw new InvalidOperationException("Coati model candidate is not spatial");
                    }
                    else _instance = scene.Instantiate<Node3D>();
                    Mark("Instantiate");
                    if (_def.Archetype == "woodland_omnivore" && Array.IndexOf(Main.UserArgs, "--guardian-review") >= 0
                        && Main.ArgAfter("--guardian-coati-coat-candidate") is { } coatPath)
                        LoadReviewCoat(_instance, coatPath);
                    AddChild(_instance);

                    _animPlayer = _instance.GetNodeOrNull<AnimationPlayer>("AnimationPlayer")
                        ?? _instance.FindChild("AnimationPlayer", recursive: true, owned: false) as AnimationPlayer;
                    _skeleton = _instance.GetNodeOrNull<Skeleton3D>("Skeleton3D")
                        ?? _instance.FindChild("Skeleton3D", recursive: true, owned: false) as Skeleton3D;

                    Log.Info(LogCategory.App, $"GuardianRenderer: Loaded GLB for '{_def.Name}' from {glbPath} (AnimPlayer={_animPlayer != null}, Skeleton={_skeleton != null})");
                }
            }
            catch (Exception ex)
            {
                Log.Warn(LogCategory.App, $"GuardianRenderer: Failed loading {glbPath}: {ex.Message}");
            }
        }

        if (_instance == null)
        {
            _instance = GuardianStarterModel.Create(_def) ?? CreateFallbackMesh(_def);
            AddChild(_instance);
            Log.Info(LogCategory.App, $"GuardianRenderer: Created {(_instance is GuardianStarterModel ? "species starter model" : "fallback representation")} for '{_def.Name}'");
        }

        // These assets were authored Y-up inside Blender's Z-up scene. glTF
        // export maps their authored up axis to -Z; restore Y-up at the boundary.
        if (_animPlayer != null)
        {
            foreach (string name in _animPlayer.GetAnimationList())
                if (name != "RESET") _animPlayer.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;
            if (_animPlayer.HasAnimation("idle")) { _animPlayer.Play("idle"); _animPlayer.Advance(0); }
        }
        if (_skeleton != null)
            _instance.Basis = new Basis(Vector3.Right, Mathf.Pi / 2) * _instance.Basis;
        float scale = (float)(_def.VisualScale * w.Guardian.Scale * GuardianDef.BodySizeMultiplier);
        _instance.Scale *= scale;
        ApplySurfaceMaterials(_instance);
        Mark("SurfaceMaterials");
        _groundOffset = Math.Max(0, -LowestPoint(_instance, Transform3D.Identity));
        _instance.Position += Vector3.Up * _groundOffset;
        Mark("LowestPoint");

        // Enable contact, appendage, leg IK and skin clearance across all species.
        if (_skeleton != null)
        {
            // Breathing, head tracking and secondary motion run BEFORE contact solvers
            // so terrain leg contact and appendage contact evaluate final modified bone poses.
            BreathingModifier = new GuardianBreathingModifier { Name = "GuardianBreathingModifier" };
            _skeleton.AddChild(BreathingModifier);

            HeadTracker = new GuardianHeadTracker { Name = "GuardianHeadTracker" };
            _skeleton.AddChild(HeadTracker);

            SecondaryMotion = new GuardianSecondaryMotion { Name = "GuardianSecondaryMotion" };
            _skeleton.AddChild(SecondaryMotion);

            ShrubContact = new GuardianVegetationContact { Name = "GuardianShrubContact", Flora = Vegetation };
            AddChild(ShrubContact);
            if (Array.IndexOf(Main.UserArgs, "--guardian-stem-audit") >= 0) ShrubContact.BeginStemAudit(512);
            AppendageContact = new GuardianAppendageModifier { Name = "GuardianTailContact", World = w,
                Renderer = this, Vegetation = ShrubContact };
            if (_def.Archetype == "woodland_omnivore")
                AppendageContact.TipSegmentLength = .123096f; // Revised source leaf, Y compressed by.88.
            if (_def.Archetype == "great_ground")
            { AppendageContact.RootRadius = .0855f; AppendageContact.TipRadius = .001f;
                // Sixteen deformation spans follow the authored compressed tail profile.
                AppendageContact.TipSegmentLength = 0.09206878f;
                AppendageContact.LateralRadii = new[] { 0.0855000f, 0.0798462f, 0.0742300f, 0.0686538f, 0.0631203f, 0.0576329f, 0.0521951f, 0.0468116f, 0.0414876f, 0.0362300f, 0.0310471f, 0.0259503f, 0.0209551f, 0.0160844f, 0.0113764f, 0.0069077f, 0.0010000f };
                AppendageContact.GroundRadii = new[] { 0.1425000f, 0.1330770f, 0.1237166f, 0.1144229f, 0.1052005f, 0.0960548f, 0.0869919f, 0.0780193f, 0.0691460f, 0.0603833f, 0.0517452f, 0.0432506f, 0.0349252f, 0.0268074f, 0.0189606f, 0.0115128f, 0.0010000f }; }
            if (_def.Archetype == "quilled_arboreal")
            {
                AppendageContact.RootRadius = .059f; AppendageContact.TipRadius = .007684f;
                AppendageContact.TipSegmentLength = .078447425f;
                AppendageContact.BodyBrushRadius = .24f;
            }
            if (_def.Archetype == "armored_forest")
            {
                AppendageContact.FirstTailIndex = 0; AppendageContact.RootRadius = .135f; AppendageContact.TipRadius = .008f; AppendageContact.TipSegmentLength = .060f;
                AppendageContact.BodyBrushRadius = .22f;
                // Flattened armored tail: broad in plan, thinner underneath.
                // Profile cross-sections plus 7mm cover allowance, not width spheres.
                AppendageContact.GroundRadii = new[] { .100f, .085f, .072f, .060f, .048f, .036f, .026f, .016f, .010f };
            }
            if (_def.Archetype == "crested_canopy")
            {
                // Four authored feather-fan joints, including the true leaf.
                AppendageContact.FirstTailIndex = 0;
                AppendageContact.RootRadius = .045f; AppendageContact.TipRadius = .014f;
                AppendageContact.TipSegmentLength = .1308625f;
                AppendageContact.BodyBrushRadius = .18f;
                AppendageContact.LateralRadii = new[] { .045f, .08f, .12f, .14f, .14f };
                AppendageContact.GroundRadii = new[] { .018f, .014f, .010f, .006f, .004f };
            }
            if (_def.Archetype == "fernback")
            {
                AppendageContact.FirstTailIndex = 0; AppendageContact.RootRadius = 0.052f; AppendageContact.TipRadius = 0.010f;
                AppendageContact.TipSegmentLength = 0.16f; AppendageContact.BodyBrushRadius = 0.18f;
            }
            if (_def.Archetype == "dewhorn")
            {
                AppendageContact.FirstTailIndex = 1; AppendageContact.RootRadius = 0.035f; AppendageContact.TipRadius = 0.008f;
                AppendageContact.TipSegmentLength = 0.045f; AppendageContact.BodyBrushRadius = 0.20f;
            }
            if (_def.Archetype == "hushbill")
            {
                AppendageContact.BodyBrushRadius = 0.20f;
            }
            if (_def.Archetype == "ruffleback")
            {
                AppendageContact.FirstTailIndex = 0; AppendageContact.RootRadius = 0.032f; AppendageContact.TipRadius = 0.008f;
                AppendageContact.TipSegmentLength = 0.08f; AppendageContact.BodyBrushRadius = 0.24f;
            }
            bool continuousBody = _def.Archetype == "canopy_serpent";
            if (continuousBody) ConfigureBoaContact(AppendageContact);
            else if (!(Array.IndexOf(Main.UserArgs, "--guardian-review") >= 0
                && Array.IndexOf(Main.UserArgs, "--guardian-model-no-contact") >= 0))
            {
                LegContact = new GuardianTerrainLegModifier { Name = "GuardianFootContact", Renderer = this };
                _skeleton.AddChild(LegContact);
            }
            _skeleton.AddChild(AppendageContact);
            Mark("ContactModifiers");
            SkinContact = new GuardianSkinContact(_instance, _skeleton, continuousBody: continuousBody, chainPrefix: continuousBody ? "Body" : "Tail", biped: _def.Archetype is "crested_canopy" or "hushbill");
            if (Array.IndexOf(Main.UserArgs, "--guardian-lowest-point-audit") >= 0)
                SkinContact.LowestPointAuditBudget = 256;
            Mark("SkinContact");
            GD.Print("GUARDIAN_SKIN_CONTACT " + _def.Archetype + " valid=" + SkinContact.Valid + " " + SkinContact.Diagnostic);
        }

        WaterContact = new GuardianWaterContact { Name = "GuardianWaterContact", Renderer = this, World = w };
        AddChild(WaterContact);

        // Initialize motion track
        var startPos = Bridge.V(w.Guardian.Position);
        _prevPos = _curPos = _shownPos = startPos;
        _prevHeading = _curHeading = _shownHeading = _prevShownHeading = (float)w.Guardian.Heading;
        _curT = w.Clock.SimSeconds;
        _prevT = _curT - VivariumWorld.Cadence.FaunaBehaviour * Vivarium.Sim.Time.SimClock.FixedStepSeconds;
        _currentAnim = "";
        Mark("Total");
        // Capture the completed modifier stack once for off-screen suspension.
        _skeletonModifiers.Clear();
        if (_skeleton != null)
            foreach (Node child in _skeleton.GetChildren())
                if (child is SkeletonModifier3D modifier) _skeletonModifiers.Add(modifier);
        _modifiersActive = true;
        _shaderParametersPrimed = false;
    }

    // Review only: replace a single mesh resource while retaining the original
    // imported scene, skeleton, skin binding, face and animation player.
    private static void LoadReviewCoat(Node3D instance, string path)
    {
        using var document = new GltfDocument();
        using var state = new GltfState();
        if (document.AppendFromFile(path, state) != Error.Ok)
            throw new InvalidOperationException("Could not load coat candidate: " + path);
        var candidate = document.GenerateScene(state);
        try
        {
            MeshInstance3D? FindFur(Node root)
            {
                if (root is MeshInstance3D mesh && mesh.Mesh != null)
                    for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                        if (mesh.GetActiveMaterial(i)?.ResourceName == "CoatiFineFur") return mesh;
                foreach (Node child in root.GetChildren())
                    if (FindFur(child) is { } result) return result;
                return null;
            }
            var target = FindFur(instance) ?? throw new InvalidOperationException("Original fur missing");
            var source = FindFur(candidate) ?? throw new InvalidOperationException("Candidate fur missing");
            if (source.Mesh.GetSurfaceCount() != target.Mesh.GetSurfaceCount())
                throw new InvalidOperationException("Coat surface contract changed");
            target.Mesh = source.Mesh;
        }
        finally { candidate.Free(); }
    }

    private static void ConfigureBoaContact(GuardianAppendageModifier contact)
    {
        // Tendrilwyrm (canopy_serpent): 33 stations plus terminal leaf, narrowed -35% at cervical neck
        // (Body00..Body06) and smoothly tapered along the posterior tail for the fern-crosier tip.
        contact.ContinuousGroundedBody = true; contact.ChainPrefix = "Body";
        contact.ChainIndexFormat = "D2"; contact.FirstTailIndex = 0;
        contact.TipSegmentLength = 0.006000212394f;
        contact.RootRadius = 0.0309345f; contact.TipRadius = .002f;
        contact.BodyBrushRadius = .105f;
        contact.LateralRadii = new[] { 0.0309345f, 0.0302263f, 0.0358801f, 0.0462231f, 0.0544666f, 0.0619636f, 0.0700148f, 0.0732727f, 0.0733331f, 0.0743053f, 0.0765347f, 0.0789025f, 0.0799499f, 0.0800983f, 0.0798292f, 0.0785774f, 0.0773368f, 0.0752686f, 0.071404f, 0.0679959f, 0.0670058f, 0.0629338f, 0.0561121f, 0.0499301f, 0.0444697f, 0.036879f, 0.0331824f, 0.0271568f, 0.0200608f, 0.0160059f, 0.0093988f, 0.0063752f, 0.0036f, 0.002f };
        contact.GroundRadii = new[] { 0.0185332f, 0.0411668f, 0.0478934f, 0.057985f, 0.058971f, 0.0646419f, 0.0720591f, 0.076772f, 0.0783909f, 0.0797713f, 0.0817614f, 0.0832424f, 0.0833326f, 0.0827329f, 0.0818515f, 0.0810939f, 0.0807154f, 0.0784285f, 0.0747907f, 0.0719011f, 0.0704398f, 0.0639882f, 0.0563635f, 0.0522968f, 0.043921f, 0.0364141f, 0.031749f, 0.022853f, 0.0185097f, 0.0133217f, 0.0081121f, 0.005799f, 0.0020754f, 0.002f };
    }

    private static Shader? _guardianShader;
    private static Shader GuardianShader => _guardianShader ??= GD.Load<Shader>("res://Shaders/guardian_surface.gdshader");
    private static Shader? _guardianDewdropShader;
    private static Shader GuardianDewdropShader => _guardianDewdropShader ??= GD.Load<Shader>("res://Shaders/guardian_dewdrop.gdshader");

    private static int ModeFor(string name)
    {
        string n = name.ToLowerInvariant();
        if (n.Contains("dewdrop")) return 5;
        if (n.Contains("mouth") || n.Contains("mucosa") || n.Contains("tongue") || n.Contains("nostril") || n.Contains("rhinarium") || n.Contains("nasal") || n.Contains("pad") || n.Contains("underbelly")) return 3;
        if (n.Contains("iris") || n.Contains("eye") || n.Contains("cornea") || n.Contains("pupil")) return 4;
        if (n.Contains("keratin") || n.Contains("scute") || n.Contains("claw") || n.Contains("horn") || n.Contains("quill") || n.Contains("tooth") || n.Contains("teeth") || n.Contains("incisor") || n.Contains("ivory") || n.Contains("whisker") || n.Contains("vibrissae") || n.Contains("scale") || n.Contains("labial") || n.Contains("carapace") || n.Contains("armor") || n.Contains("shell") || n.Contains("hoof") || n.Contains("bill") || n.Contains("beak")) return 0;
        if (n.Contains("bristle") || n.Contains("plumage")) return 2;
        if (n.Contains("fur") || n.Contains("coat") || n.Contains("coati") || n.Contains("underfur") || n.Contains("underplumage") || n.Contains("crest") || n.Contains("contour") || n.Contains("buff") || n.Contains("flight") || n.Contains("streak")) return 1;
        if (n.Contains("skin") || n.Contains("pigment") || n.Contains("lip") || n.Contains("pbr") || n.Contains("facial")) return 3;
        return 3;
    }

    private static Color ResolveGuardianBaseColor(string name, Color sourceColor, bool hasAlbedoTexture, string? archetype)
    {
        string n = name.ToLowerInvariant();
        // Dedicated dark obsidian pupil meshes
        if (n.Contains("pupil") || n.Contains("glosseye") || n.Contains("wetpupilandmouth") || n.Contains("weteyepupil"))
            return new Color(0.01f, 0.01f, 0.012f, 1.0f);
        if (n.Contains("eye deep umber"))
            return new Color(0.02f, 0.015f, 0.01f, 1.0f);

        // Preserve ruffleback's golden-olive eye tint instead of forcing amber-brown
        if (archetype == "ruffleback" && n.Contains("eye iris"))
        {
            if (hasAlbedoTexture || sourceColor.R < 0.92f || sourceColor.G < 0.92f || sourceColor.B < 0.92f)
                return sourceColor;
            return new Color(0.38f, 0.42f, 0.12f, 1.0f);
        }

        // Corneal and iris eye meshes: return rich amber-gold iris tone (mode 4 shader builds dark pupil + radial fibers)
        if (n.Contains("saigaamberiris") || n.Contains("saigaeyecornea") || n.Contains("wetcornea") || n.Contains("amberiris")
            || n.Contains("iris amber brown") || n.Contains("eye iris") || n == "eye" || n.Contains("boaeyegold") || n.Contains("warmiris"))
            return new Color(0.52f, 0.30f, 0.09f, 1.0f);

        // Fernback coat relies on vertex color striping when no albedo texture is bound;
        // gate the ochre multiplier so textured fur is not double-darkened.
        if (!hasAlbedoTexture && n.Contains("fernback short coat"))
            return new Color(0.76f, 0.64f, 0.48f, 1.0f);

        // Multi-material glTF exports from Blender 5.2 drop COLOR_0 on secondary primitives,
        // leaving detail textures unmodulated white (1,1,1). Restore authored biological tints.
        if (sourceColor.R < 0.92f || sourceColor.G < 0.92f || sourceColor.B < 0.92f)
            return sourceColor;
        if (n.Contains("saigahoof")) return new Color(0.24f, 0.20f, 0.17f, sourceColor.A);
        if (n.Contains("dewhornamberhorn")) return new Color(0.76f, 0.53f, 0.26f, sourceColor.A);
        if (n.Contains("saiganasalskin")) return new Color(0.52f, 0.39f, 0.33f, sourceColor.A);
        if (n.Contains("saigaearskin")) return new Color(0.68f, 0.55f, 0.46f, sourceColor.A);
        if (n == "horn") return new Color(0.58f, 0.50f, 0.36f, sourceColor.A);
        if (n == "legskin") return new Color(0.30f, 0.31f, 0.33f, sourceColor.A);
        if (n.Contains("mata shell")) return new Color(0.44f, 0.32f, 0.21f, sourceColor.A);
        if (n.Contains("mata skin") || n.Contains("mata mottled")) return new Color(0.56f, 0.44f, 0.31f, sourceColor.A);
        return sourceColor;
    }

    private void ApplySurfaceMaterials(Node node)
    {
        ulong seed = _w?.Guardian?.Seed ?? 0UL;
        string variant = _w?.Guardian?.VisualVariant ?? "default";
        ulong h = seed ^ (ulong)variant.GetHashCode();
        h = h * 6364136223846793005UL + 1442695040888963407UL;
        float rWarmth = ((float)((h >> 16) & 0xFFFF) / 65535f - 0.5f) * 0.12f; // ±6%
        h = h * 6364136223846793005UL + 1442695040888963407UL;
        float rValue = ((float)((h >> 16) & 0xFFFF) / 65535f - 0.5f) * 0.12f;  // ±6%
        h = h * 6364136223846793005UL + 1442695040888963407UL;
        float rRough = ((float)((h >> 16) & 0xFFFF) / 65535f - 0.5f) * 0.16f;  // ±8%

        if (node is MeshInstance3D mesh && mesh.Mesh != null)
        {
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.GetActiveMaterial(i) is not StandardMaterial3D source) continue;
                if (source.ResourceName.Equals("EyeHighlight", StringComparison.OrdinalIgnoreCase))
                {
                    // A painted catchlight is additive light, not a solid decal.
                    // Keep the authored highlight mesh so polished corneas retain
                    // their specular sparkle; the shader adds a canopy reflection
                    // underneath it (guardian_surface.gdshader, mode 4).
                    var highlight = new StandardMaterial3D
                    {
                        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                        AlbedoColor = new Color(1f, 0.98f, 0.94f, 0.55f)
                    };
                    if (source.AlbedoTexture != null) highlight.AlbedoTexture = source.AlbedoTexture;
                    // A dedicated highlight mesh is pure added light: it must not
                    // cast a solid shadow blob across the face.
                    if (mesh.Mesh.GetSurfaceCount() == 1)
                        mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                    mesh.SetSurfaceOverrideMaterial(i, highlight);
                    continue;
                }
                int mode = ModeFor(source.ResourceName);
                var material = new ShaderMaterial
                {
                    Shader = mode == 5 ? GuardianDewdropShader : GuardianShader,
                    ResourceName = source.ResourceName
                };
                material.SetShaderParameter("mode", mode);
                if (mode == 5 && mesh.Mesh.GetSurfaceCount() == 1)
                    mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

                Color baseColor = ResolveGuardianBaseColor(source.ResourceName, source.AlbedoColor, source.AlbedoTexture != null, _def?.Archetype);
                float roughness = Math.Clamp(source.Roughness <= 0 ? 1f : source.Roughness, 0.05f, 1f);

                // Apply subtle individual variation to non-corneal, non-water surfaces
                if (mode != 4 && mode != 5)
                {
                    float rMul = Math.Clamp(1.0f + rWarmth + rValue, 0.85f, 1.15f);
                    float gMul = Math.Clamp(1.0f + (rWarmth * 0.5f) + rValue, 0.85f, 1.15f);
                    float bMul = Math.Clamp(1.0f - rWarmth + rValue, 0.85f, 1.15f);
                    baseColor = new Color(
                        Math.Clamp(baseColor.R * rMul, 0f, 1f),
                        Math.Clamp(baseColor.G * gMul, 0f, 1f),
                        Math.Clamp(baseColor.B * bMul, 0f, 1f),
                        baseColor.A);
                    roughness = Math.Clamp(roughness * (1.0f + rRough), 0.04f, 1f);
                }

                material.SetShaderParameter("base_color", baseColor);
                material.SetShaderParameter("roughness_mul", roughness);
                material.SetShaderParameter("metallic", 0f);
                material.SetShaderParameter("specular", 0.5f);
                if (source.AlbedoTexture != null)
                {
                    material.SetShaderParameter("albedo_texture", source.AlbedoTexture);
                    material.SetShaderParameter("has_albedo_texture", true);
                }
                if (source.NormalTexture != null)
                {
                    material.SetShaderParameter("normal_texture", source.NormalTexture);
                    material.SetShaderParameter("has_normal_texture", true);
                }
                if (source.RoughnessTexture != null)
                {
                    material.SetShaderParameter("roughness_texture", source.RoughnessTexture);
                    material.SetShaderParameter("has_roughness_texture", true);
                }
                // Same channel contract as the imported material: AO darkens cavity
                // interiors and an emission map (eye rim, bioluminescent markings)
                // rides on top without changing the albedo response.
                if (source.AOEnabled && source.AOTexture != null)
                {
                    material.SetShaderParameter("ao_texture", source.AOTexture);
                    material.SetShaderParameter("has_ao_texture", true);
                }
                if (source.EmissionEnabled && source.EmissionTexture != null)
                {
                    material.SetShaderParameter("emission_texture", source.EmissionTexture);
                    material.SetShaderParameter("has_emission_texture", true);
                    material.SetShaderParameter("emission_energy", source.EmissionEnergyMultiplier);
                }
                mesh.SetSurfaceOverrideMaterial(i, material);
                _guardianMaterials.Add(material);
            }
        }
        foreach (var child in node.GetChildren()) ApplySurfaceMaterials(child);
    }

    private static float LowestPoint(Node3D node, Transform3D parent)
    {
        var transform = parent * node.Transform;
        float lowest = float.PositiveInfinity;
        if (node is MeshInstance3D mesh && mesh.Mesh != null)
        {
            var box = mesh.Mesh.GetAabb();
            for (int i = 0; i < 8; i++) lowest = Math.Min(lowest, (transform * box.GetEndpoint(i)).Y);
        }
        foreach (var child in node.GetChildren())
            if (child is Node3D spatial) lowest = Math.Min(lowest, LowestPoint(spatial, transform));
        return float.IsFinite(lowest) ? lowest : 0;
    }

    private static Node3D CreateFallbackMesh(GuardianDef def)
    {
        var root = new Node3D { Name = "GuardianFallback" };
        var mi = new MeshInstance3D { Name = "BodyMesh" };

        var box = new BoxMesh
        {
            Size = new Vector3(
                (float)(0.35 * def.VisualScale),
                (float)(0.25 * def.VisualScale),
                (float)(0.90 * def.VisualScale)
            )
        };
        var mat = new StandardMaterial3D
        {
            AlbedoColor = Bridge.C(new[] { def.BaseColor.X, def.BaseColor.Y, def.BaseColor.Z }),
            Roughness = 0.6f
        };
        mi.Mesh = box;
        mi.MaterialOverride = mat;
        root.AddChild(mi);
        return root;
    }

    public override void _Process(double delta)
    {
        using var timing=Vivarium.Game.App.FrameProfiler.Measure("Guardian");
        if (_w == null || _w.Guardian == null || _instance == null) return;

        var g = _w.Guardian;
        var targetPos = Bridge.V(g.Position);
        double now = _w.Clock.SimSeconds;

        // Position & heading tracking
        if (now > _curT && (_curPos.DistanceSquaredTo(targetPos) > 1e-6 || Math.Abs(_curHeading - g.Heading) > 1e-5))
        {
            _prevPos = _curPos;
            _prevHeading = _curHeading;
            _prevT = _curT;
            _curPos = targetPos;
            _curHeading = (float)g.Heading;
            _curT = now;
        }

        double span = Math.Max(1e-4, _curT - _prevT);
        double renderTime = now + _w.Scheduler.TickFraction * Vivarium.Sim.Time.SimClock.FixedStepSeconds
            - VivariumWorld.Cadence.FaunaBehaviour * Vivarium.Sim.Time.SimClock.FixedStepSeconds;
        float alpha = (float)Math.Clamp((renderTime - _prevT) / span, 0.0, 1.0);

        _shownPos = _prevPos.Lerp(_curPos, alpha);
        _shownHeading = Mathf.LerpAngle(_prevHeading, _curHeading, alpha);

        // Frustum culling (disabled in headless mode where Camera projection is uninitialized)
        if (Camera != null && DisplayServer.GetName() != "headless")
        {
            var planes = Camera.GetFrustum();
            bool outside = false;
            foreach (var plane in planes)
            {
                // Long tails extend well past the body origin; a 2.5 m bound stops
                // the whole rig popping when only the tail tip leaves the frustum.
                if (plane.DistanceTo(_shownPos) > 2.5f)
                {
                    outside = true;
                    break;
                }
            }

            if (outside)
            {
                SetSkeletonModifiersActive(false);
                _instance.Visible = false;
                OffScreen = true;
                Drawn = false;
                return;
            }
        }

        SetSkeletonModifiersActive(true);
        _instance.Visible = true;
        Drawn = true;
        OffScreen = false;

        // Apply spatial transform
        // Orientation: Godot yaw is negated sim heading
        Basis rot = Bridge.Yaw(_shownHeading + Math.PI / 2);

        // Terrain normal tilt
        var p = new Vec2(_shownPos.X, _shownPos.Z);
        // Root shelves are part of the support surface, rather than bare terrain.
        const double sample = 0.18;
        var normal = new Vector3(
            (float)(_w.GroundHeight(p - new Vec2(sample, 0)) - _w.GroundHeight(p + new Vec2(sample, 0))),
            (float)(2 * sample),
            (float)(_w.GroundHeight(p - new Vec2(0, sample)) - _w.GroundHeight(p + new Vec2(0, sample)))).Normalized();
        normal = Vector3.Up.Lerp(normal, 0.45f).Normalized();
        if (ReviewSupportPlaneHeight.HasValue) normal = Vector3.Up;
        if (!IsClimbing) _shownPos.Y = SupportHeight(_shownPos);
        if (!IsClimbing && g.VerticalOffset > 1e-4) _shownPos += Vector3.Up * (float)g.VerticalOffset;
        if (normal.Y > 0.4f && normal.LengthSquared() > 0.01f)
        {
            Vector3 forward = -rot.Z;
            Vector3 up = normal.Normalized();
            Vector3 alignedForward = forward - up * forward.Dot(up);
            if (alignedForward.LengthSquared() > 1e-4f)
            {
                alignedForward = alignedForward.Normalized();
                Vector3 alignedRight = alignedForward.Cross(up);
                if (alignedRight.LengthSquared() > 1e-4f)
                {
                    alignedRight = alignedRight.Normalized();
                    rot = new Basis(alignedRight, up, -alignedForward);
                }
            }
        }

        if (IsClimbing)
        {
            var up = Bridge.V(g.ClimbNormal).Normalized();
            var forward = Bridge.V(g.ClimbDirection);
            forward -= up * forward.Dot(up);
            if (forward.LengthSquared() < 1e-6f) forward = -rot.Z - up * (-rot.Z).Dot(up);
            if (forward.LengthSquared() > 1e-6f)
            {
                forward = forward.Normalized();
                rot = new Basis(forward.Cross(up).Normalized(), up, -forward);
            }
        }
        GlobalTransform = new Transform3D(rot, _shownPos);
        BodyTrunkCorrection = 0;
        if (!IsClimbing && AppendageContact != null && _skeleton != null && !ReviewSupportPlaneHeight.HasValue && ReviewGroundSample == null && _w.PilotTree != null)
        {
            double treeDist = Vec2.Distance(new Vec2(_shownPos.X, _shownPos.Z), _w.PilotTree.Anchor);
            double treeReach = _w.PilotTree.Def.TrunkRadius + 3.0;
            // The old center-only .35 m simulation margin can put the long
            // muzzle into a trunk. Resolve the rendered body footprint too.
            EnsureBoneCache();
            for (int iteration = 0; iteration < 8; iteration++)
            {
                Vector3 correction = Vector3.Zero;
                for (int bi = 0; bi < BodyBoneNames.Length; bi++)
                {
                    string name = BodyBoneNames[bi];
                    int bone = _bodyBoneIdx[bi]; if (bone < 0) continue;
                    var body = _skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(bone).Origin;
                    if (name == "Snout" || (name == "Head" && _def?.Archetype == "great_ground"))
                        body += (_skeleton.GlobalBasis * _skeleton.GetBoneGlobalPose(bone).Basis.Y).Normalized()
                            * (name == "Snout" ? .245153f : .380526f) * _skeleton.GlobalBasis.Scale.X;
                    float radius = (name == "Snout" ? .04f : name == "Head" ? .09f : .14f) * _skeleton.GlobalBasis.Scale.X;
                    var hit = _w.PilotTree.Penetration(new Vec3(body.X, body.Y, body.Z), radius);
                    var push = ShrubContact == null ? Vector3.Zero : ShrubContact.Resolve(body, radius, true) - body;
                    if (hit.Depth > 0 && hit.Normal.Y < .5f) push += Bridge.V(hit.Normal) * (float)hit.Depth;
                    if (push.LengthSquared() > correction.LengthSquared()) correction = push;
                }
                // A pinned appendage cannot escape a woody core by bending
                // distal joints. Include its attachment in root avoidance so
                // contact does not stretch the first segment against the tree.
                int attachment = _attachmentBoneIdx;
                if (attachment >= 0)
                {
                    var point = _skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(attachment).Origin;
                    float radius = AppendageContact.RootRadius * _skeleton.GlobalBasis.Scale.X;
                    var hit = _w.PilotTree.Penetration(new Vec3(point.X, point.Y, point.Z), radius);
                    var push = ShrubContact == null ? Vector3.Zero : ShrubContact.Resolve(point, radius, true) - point;
                    if (hit.Depth > 0 && hit.Normal.Y < .5f) push += Bridge.V(hit.Normal) * (float)hit.Depth;
                    if (push.LengthSquared() > correction.LengthSquared()) correction = push;
                }
                // Wide paws and curved claws can cross a trunk while the
                // ankle and torso centers remain outside. Include evaluated
                // contact vertices before solving reachable ground targets.
                if (SkinContact?.Valid == true && treeDist < treeReach)
                    foreach (string region in LimbContactBones)
                    {
                        // The lowest point by ground clearance, measured the way
                        // the full evaluation measures it, without asking the
                        // ground about every sample.
                        if (!SkinContact.TryLowestPoint(region, SupportHeight, out var point)) continue;
                        var hit = _w.PilotTree.Penetration(new Vec3(point.X, point.Y, point.Z), .025f);
                        if (hit.Depth > 0 && hit.Normal.Y < .5f)
                        {
                            var push = Bridge.V(hit.Normal) * ((float)hit.Depth + .005f);
                            if (push.LengthSquared() > correction.LengthSquared()) correction = push;
                        }
                    }
                if (correction.LengthSquared() < 1e-8f) break;
                GlobalPosition += correction;
                GlobalPosition = new Vector3(GlobalPosition.X, SupportHeight(GlobalPosition), GlobalPosition.Z);
                // Avoidance can move the body onto a different root shelf.
                // Re-sample its tilt there before fitting short limbs, rather
                // than retaining the normal at the simulation position.
                GlobalBasis = TerrainBasis(GlobalPosition, Bridge.Yaw(_shownHeading + Math.PI / 2));
                BodyTrunkCorrection += correction.Length();
            }
        }
        if (ShrubContact != null) { ShrubContact.Focus = GlobalPosition; ShrubContact.Flora = Vegetation; }

        // Sample the animated feet against the same root/prop support as the sim.
        // A single height at the pelvis lets feet disappear on uneven buttresses.
        if (!IsClimbing && _skeleton != null && LegContact == null)
        {
            float lift = 0;
            EnsureBoneCache();
            foreach (int bone in _handFootBoneIdx)
            {
                var rest = _skeleton.GlobalTransform * _skeleton.GetBoneGlobalRest(bone).Origin;
                var foot = _skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(bone).Origin;
                // The ankle-to-sole distance is measured in the neutral mesh pose.
                foot.Y -= Math.Max(0, rest.Y - GlobalPosition.Y);
                var xz = new Vec2(foot.X, foot.Z);
                if (_w.PilotTree?.BlocksTrunk(xz) == true) continue;
                lift = Math.Max(lift, SupportHeight(foot) - foot.Y);
            }
            GlobalPosition += Vector3.Up * Math.Min(lift, 0.4f);
        }

        // Update procedural modifiers
        if (BreathingModifier != null)
            BreathingModifier.Activity = g.Activity;

        if (HeadTracker != null)
        {
            Vector3? targetLookPoint = IsClimbing ? GlobalPosition + Bridge.V(g.ClimbDirection) : ResolveInterestPoint(g);
            bool fast = g.Activity == GuardianActivity.Retreat || (g.Activity is GuardianActivity.Forage or GuardianActivity.Explore && _curPos.DistanceTo(_prevPos) > 1.5f);
            HeadTracker.SetTarget(targetLookPoint, g.Activity, fast);
        }

        float headingDelta = Mathf.AngleDifference(_prevShownHeading, _shownHeading);
        float angularVelocity = delta > 1e-5 ? (float)(headingDelta / delta) : 0f;
        _prevShownHeading = _shownHeading;
        if (SecondaryMotion != null)
            SecondaryMotion.AngularVelocity = angularVelocity;

        WaterContact?.UpdateContact(delta);

        // Wetness is gated by the per-fragment waterline. Drying retains the
        // highest contacted line rather than painting the whole animal wet.
        float wetness = WaterContact?.Wetness ?? 0f;
        float waterLevel = WaterContact?.WetHeightWorld ?? -10000f;
        // Skeletal breathing already moves the imported skin and its samplers.
        // Do not add a second uniform pulse to every vertex.
        Vector3 contactSphere = Vector3.Zero;
        float contactRadius = 0f;
        if (!IsClimbing && SkinContact is { Valid: true, GpuDeformationEnabled: true })
        {
            // One actual evaluated underside contact patch. Never inflate the
            // entire body to hide a bad foothold or an unreachable nasal target.
            var underside = SkinContact.Evaluate("Body", SupportHeight);
            if (underside.Valid && underside.Minimum < 0.015f && underside.Minimum > -0.04f)
            {
                contactRadius = 0.035f;
                contactSphere = new Vector3(underside.LowestPoint.X,
                    SupportHeight(underside.LowestPoint) - 0.025f, underside.LowestPoint.Z);
            }
        }
        float daylight = EnvironmentRig.Instance?.Sun is { } sun
            ? Math.Clamp(sun.LightEnergy / 1.2f, 0f, 1f) : 1f;
        // Only re-upload what changed. Wetness, the water line, the contact sphere
        // and daylight are constant on most frames, and this loop runs over every
        // guardian material.
        bool wetDirty = Mathf.Abs(wetness - _lastWetness) > 0.0005f;
        bool levelDirty = Mathf.Abs(waterLevel - _lastWaterLevel) > 0.0005f;
        bool sphereDirty = _lastContactSphere.DistanceSquaredTo(contactSphere) > 2.5e-7f;
        bool radiusDirty = Mathf.Abs(contactRadius - _lastContactRadius) > 0.0005f;
        bool displacementDirty = Mathf.Abs(GuardianSkinContact.MaximumGpuCoatDisplacement - _lastContactDisplacement) > 0.0005f;
        bool dayDirty = Mathf.Abs(daylight - _lastDayNight) > 0.0005f;
        if (!_shaderParametersPrimed || wetDirty || levelDirty || sphereDirty || radiusDirty || displacementDirty || dayDirty)
        {
            foreach (var mat in _guardianMaterials)
            {
                if (!_shaderParametersPrimed || wetDirty) mat.SetShaderParameter("wetness", wetness);
                if (!_shaderParametersPrimed || levelDirty) mat.SetShaderParameter("water_level", waterLevel);
                if (!_shaderParametersPrimed || sphereDirty) mat.SetShaderParameter("contact_sphere", contactSphere);
                if (!_shaderParametersPrimed || radiusDirty) mat.SetShaderParameter("contact_radius", contactRadius);
                if (!_shaderParametersPrimed || displacementDirty)
                    mat.SetShaderParameter("contact_max_displacement", GuardianSkinContact.MaximumGpuCoatDisplacement);
                if (!_shaderParametersPrimed || dayDirty) mat.SetShaderParameter("day_night", daylight);
            }
            _lastWetness = wetness;
            _lastWaterLevel = waterLevel;
            _lastContactSphere = contactSphere;
            _lastContactRadius = contactRadius;
            _lastContactDisplacement = GuardianSkinContact.MaximumGpuCoatDisplacement;
            _lastDayNight = daylight;
            _shaderParametersPrimed = true;
        }

        // Manage animation state
        if (_instance is GuardianStarterModel starter)
            starter.UpdatePose(_w.Clock.Paused ? 0 : delta * _w.Clock.SpeedMultiplier, g.Activity);
        UpdateAnimationState(g);
    }

    private Vector3? ResolveInterestPoint(GuardianIndividual g)
    {
        var pos = Bridge.V(g.Position);
        var target = Bridge.V(g.TargetPosition);

        if (g.Activity is GuardianActivity.Investigate or GuardianActivity.Alert)
        {
            if (target.DistanceSquaredTo(Vector3.Zero) > 1e-4f && target.DistanceSquaredTo(pos) > 0.01f)
                return target;
            return pos - GlobalBasis.Z.Normalized() * 2.0f;
        }

        if (g.Activity is GuardianActivity.Feed or GuardianActivity.Drink)
        {
            if (target.DistanceSquaredTo(Vector3.Zero) > 1e-4f)
                return target;
            return pos - GlobalBasis.Z.Normalized() * 0.5f;
        }

        if (g.Activity is GuardianActivity.Explore or GuardianActivity.Rest)
        {
            if (target.DistanceSquaredTo(Vector3.Zero) > 1e-4f && target.DistanceSquaredTo(pos) > 0.04f)
                return target;
        }

        return null;
    }

    private string ResolvePlayAnim(GuardianIndividual g)
    {
        if (_animPlayer == null) return "idle";
        foreach (string name in new[] { "play_object", "play_sprint", "play_roll", "play_flutter", "play_hang", "play_strike", "play" })
        {
            if (_animPlayer.HasAnimation(name)) return name;
        }
        return "idle";
    }

    private string ResolveInvestigateAnim(GuardianIndividual g)
    {
        if (_animPlayer == null) return "idle";
        foreach (string name in new[] { "investigate_sniff", "investigate_tongue", "investigate_dig", "investigate_scan", "investigate_look", "investigate" })
        {
            if (_animPlayer.HasAnimation(name)) return name;
        }
        return "idle";
    }

    private Basis TerrainBasis(Vector3 point, Basis yaw)
    {
        if (_w == null || ReviewSupportPlaneHeight.HasValue) return yaw;
        const float sample = .18f;
        var normal = new Vector3(SupportHeight(point - Vector3.Right * sample) - SupportHeight(point + Vector3.Right * sample),
            2 * sample, SupportHeight(point - Vector3.Back * sample) - SupportHeight(point + Vector3.Back * sample)).Normalized();
        var up = Vector3.Up.Lerp(normal, .45f).Normalized();
        if (up.Y <= .4f || up.LengthSquared() < .01f) return yaw;
        var forward = -yaw.Z; forward -= up * forward.Dot(up);
        if (forward.LengthSquared() < 1e-4f) return yaw;
        forward = forward.Normalized(); var right = forward.Cross(up).Normalized();
        return new Basis(right, up, -forward);
    }

    private void UpdateAnimationState(GuardianIndividual g)
    {
        if (_animPlayer == null) return;

        bool HasAnim(string name) => _animPlayer.HasAnimation(name);

        string targetAnim = g.Activity switch
        {
            GuardianActivity.Rest => "rest",
            GuardianActivity.Sleep => HasAnim("sleep") ? "sleep" : "rest",
            GuardianActivity.Settle => HasAnim("settle") ? "settle" : "idle",
            GuardianActivity.Stretch => HasAnim("stretch") ? "stretch" : (HasAnim("bow") ? "bow" : "idle"),
            GuardianActivity.Feed => "feed",
            GuardianActivity.Drink => HasAnim("drink") ? "drink" : (HasAnim("feed") ? "feed" : "idle"),
            GuardianActivity.Bathe => HasAnim("bathe") ? "bathe" : "idle",
            GuardianActivity.ShakeOff => HasAnim("shake_off") ? "shake_off" : "idle",
            GuardianActivity.Bask => HasAnim("bask") ? "bask" : "rest",
            GuardianActivity.Dig => HasAnim("dig") ? "dig" : "feed",
            GuardianActivity.Groom => HasAnim("groom_detail") ? "groom_detail" : (HasAnim("groom") ? "groom" : "idle"),
            GuardianActivity.Yawn => HasAnim("yawn") ? "yawn" : "idle",
            GuardianActivity.Play => ResolvePlayAnim(g) is var p && p != "idle" ? p : (HasAnim("bow") ? "bow" : "idle"),
            GuardianActivity.Investigate => HasAnim("look") ? "look" : ResolveInvestigateAnim(g),
            GuardianActivity.Alert => HasAnim("alert") ? "alert" : "idle",
            GuardianActivity.ScentMark => HasAnim("scent_mark") ? "scent_mark" : (HasAnim("bow") ? "bow" : "idle"),
            GuardianActivity.Climb => HasAnim("climb") ? "climb" : "walk",
            GuardianActivity.Forage or GuardianActivity.Explore or GuardianActivity.ReturnHome => "walk",
            GuardianActivity.Retreat => HasAnim("run") ? "run" : "walk",
            _ => "idle"
        };

        if (targetAnim == "walk" && g.Locomotion == LocomotionMode.Serpentine && HasAnim("slither"))
            targetAnim = "slither";

        if (!HasAnim(targetAnim)) targetAnim = "idle";

        float strideScale = targetAnim is "walk" or "slither" or "run" ? (float)(1 / Math.Max(0.1, g.Scale)) : 1f;

        if (targetAnim is "walk" or "slither" or "run")
        {
            double curSpeed = g.CurrentSpeed;
            if (curSpeed <= 0.01)
            {
                double span = Math.Max(1e-4, _curT - _prevT);
                curSpeed = _curPos.DistanceTo(_prevPos) / span;
            }
            double authoredWalkSpeed = Math.Max(0.15, (_def?.WalkSpeed ?? 0.6) * GuardianDef.BodySizeMultiplier);
            float speedRatio = curSpeed > 0.01 ? (float)Math.Clamp(curSpeed / authoredWalkSpeed, 0.35, 1.65) : 1.0f;
            strideScale *= speedRatio;
        }

        float activitySpeed = g.Activity switch
        {
            GuardianActivity.Sleep => 0.4f,
            GuardianActivity.Bask => 0.3f,
            GuardianActivity.Settle => 0.7f,
            GuardianActivity.Retreat => 1.8f,
            GuardianActivity.Alert => 1.0f,
            _ => 1.0f
        };

        _animPlayer.SpeedScale = _w!.Clock.Paused ? 0 : (float)_w.Clock.SpeedMultiplier * activitySpeed * strideScale;

        if (targetAnim != _currentAnim && HasAnim(targetAnim))
        {
            float blend = targetAnim is "alert" or "shake_off" ? 0.1f : 0.35f;
            _animPlayer.Play(targetAnim, customBlend: blend);
            _currentAnim = targetAnim;
        }
    }
}
