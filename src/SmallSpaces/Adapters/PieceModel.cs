using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using ExiledToolkit.Game;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using SmallSpaces.Core;
using Numerics = System.Numerics;
using Object = UnityEngine.Object;

namespace SmallSpaces.Adapters;

/// <summary>
/// Gives each piece its own model. Its furniture row names a prefab the game does not have; when the game asks for it, it
/// gets a copy of a stock piece's prefab, so every part the game looks for is there: the collider, the bar over the
/// piece, the spot to sit on, the washer's sound. The stock meshes are swapped for the piece's, built from the model file
/// inside the DLL, and its painted parts use the stock material with our pictures. The model starts at rest;
/// <see cref="PieceRigs"/> moves it. The stock dye palette gets our grey pictures and mask on the game's dye shader. If a
/// model cannot be built, the game gets the stock prefab, so the piece still works.
/// </summary>
internal static class PieceModel
{
    private const string Folder = "Assets/RuntimeAssets/Prefabs/Furniture/";
    internal const string ModelName = "ModPiece";
    private const string MaterialPrefix = ModelName + "_";

    /// <summary>How far the bar over the piece floats above its top, in metres.</summary>
    private const float HeadBarAboveTop = 0.15f;

    /// <summary>The two hinges and the door light the game looks for on its fridge, under this part of the prefab.</summary>
    private const string FridgePart = "PC/G_Refrigerator_002_S1_P01";
    private static readonly string[] HingeNames = { "FridgeDoorHinge_L", "FridgeDoorHinge_R" };

    // Where things go, in metres from the middle of the piece at floor height.
    private static readonly UnityEngine.Vector3 FridgeLight = new(0f, 0.72f, -0.12f);
    private const float FridgeLightRange = 1.2f;
    private static readonly UnityEngine.Vector3 DrawerSteam = new(-0.215f, 0.9f, -0.38f);
    private static readonly UnityEngine.Vector3 WasherTop = new(0f, 0.98f, 0f);

    // The chair is shallower than the stock sofa, so the person sits and stands closer to its middle.
    private static readonly UnityEngine.Vector3 Seat = new(0f, 0.405f, -0.45f);
    private static readonly UnityEngine.Vector3 ChairStand = new(0f, 0f, -0.55f);
    private static readonly UnityEngine.Vector3 PetSeat = new(0f, 0.405f, -0.12f);

    /// <summary>Materials that change while a piece is used, so each piece needs its own copy.</summary>
    private static readonly string[] Glowing = { PieceParts.Lamp, PieceParts.Led };

    private static readonly Look[] Looks = PieceRows.All.Select(kind => new Look(kind)).ToArray();

    private static Action<string> _log = _ => { };
    private static GameObject? _holder;

    /// <param name="log">For the model's own lines; a hook that cannot be placed is logged by <paramref name="hooks"/>.</param>
    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string ifMissed = "a piece may look like the stock piece it is based on";

        _log = log;

        hooks.Patch(typeof(PieceModel), typeof(BattleResource), "LoadOfficialPrefab", new[] { typeof(string) }, prefix: nameof(GiveOurModel), consequence: ifMissed);
        hooks.Patch(typeof(PieceModel), typeof(PreLoaderDataExtension), "AddChild", prefix: nameof(SkipPreloadingOurModel), consequence: ifMissed);
    }

    /// <summary>The piece whose prefab is at <paramref name="path"/>, or null.</summary>
    private static Look? LookAt(string? path)
    {
        for (var i = 0; i < Looks.Length; i++)
            if (Looks[i].Path == path) return Looks[i];

        return null;
    }

    /// <summary>The glowing material this name belongs to, or null. Unity adds " (Instance)" to a copy it makes itself.</summary>
    internal static string? GlowOf(string material) => Glowing.FirstOrDefault(name => material.StartsWith(MaterialPrefix + name, StringComparison.Ordinal));

    private static bool GiveOurModel(string __0, ref GameObject __result)
    {
        if (LookAt(__0) is not { } look) return true;

        try
        {
            __result = Template(look) ?? BattleResource.LoadPrefabWithFallback(look.StockPath);
        }
        catch (Exception ex)
        {
            if (!look.HasFailed) _log($"the {look.Name}'s model could not be built, so it has the game's look: {ex}");

            look.HasFailed = true;
            __result = BattleResource.LoadPrefabWithFallback(look.StockPath);
        }

        return false;
    }

    /// <summary>The game preloads every furniture prefab a level uses from its asset bundles, and ours are in none.</summary>
    private static bool SkipPreloadingOurModel(string __1) => LookAt(__1) == null;

    private static GameObject? Template(Look look)
    {
        if (look.Template != null && !look.Template.WasCollected) return look.Template;

        if (look.HasFailed) return null;

        var stock = BattleResource.LoadPrefabWithFallback(look.StockPath);

        if (stock == null)
        {
            _log($"the prefab {look.StockPath} is missing, so the {look.Name} has no model");
            look.HasFailed = true;

            return null;
        }

        look.Model ??= Glb.Read(Resource(look.Kind.ModelFile), PieceParts.Movers(look.Kind));

        if (_holder == null || _holder.WasCollected)
        {
            _holder = new GameObject("SmallSpaces models");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
        }

        var copy = Object.Instantiate(stock, _holder.transform);

        copy.name = look.ResName;
        Build(copy, look, look.Model);
        look.Template = copy;

        return copy;
    }

    private static void Build(GameObject copy, Look look, Model model)
    {
        var root = copy.transform;
        var renderers = copy.GetComponentsInChildren<MeshRenderer>(true);
        var stockMaterial = renderers.Where(renderer => renderer.name.StartsWith(look.StockPart, StringComparison.Ordinal)).Concat(renderers).Select(renderer => renderer.sharedMaterial).FirstOrDefault(material => material != null);
        var layer = renderers.Length > 0 ? renderers[0].gameObject.layer : copy.layer;

        _log($"building the {look.Name} on {look.StockPath}: {renderers.Length} mesh renderers, layer {layer}, shader {(stockMaterial == null ? "none" : stockMaterial.shader.name)}");

        if (stockMaterial == null) throw new InvalidOperationException("the stock prefab has no material to copy");

        // Only the stock meshes go; everything else on the prefab stays, so the game finds what it looks for.
        foreach (var renderer in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(renderer);

        foreach (var renderer in renderers) Object.DestroyImmediate(renderer);

        foreach (var filter in copy.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(filter);

        var normals = LoadPicture(look.Picture("N"), linear: true, isSmall: false);
        var painted = PutPictures(new Material(stockMaterial), look.Picture("D"), look.Picture("M1"), normals);

        painted.name = MaterialPrefix + PieceParts.Painted;

        var materials = model.Materials.Select(material => material.Name == PieceParts.Painted ? painted : MakeMaterial(stockMaterial, material, model.Images)).ToArray();
        var ours = new GameObject(ModelName);
        var scale = root.lossyScale;

        ours.layer = layer;
        ours.transform.SetParent(root, false);
        ours.transform.localRotation = Quaternion.identity;
        ours.transform.localScale = new UnityEngine.Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

        var made = new List<MeshRenderer>();
        var holders = Pivots(ours.transform, model, layer);

        foreach (var part in model.Parts)
            for (var i = 0; i < part.Meshes.Count; i++) made.Add(MakeMesh(holders[part.Name], $"{part.Name}_{i}", part.Meshes[i], materials[part.Meshes[i].Material], layer));

        // A floor piece stands on its spot. A wall piece hangs with its middle on it and its back to the wall, as the
        // game's wall furniture does.
        var (min, max) = model.Bounds();
        var lift = look.Kind.SlotType == PieceRows.WallSlot ? -(min.Y + max.Y) / 2f : -min.Y;

        ours.transform.localPosition = Divide(new UnityEngine.Vector3(0f, lift, 0f), scale);

        var worldMin = ours.transform.TransformPoint(Unity(min));
        var worldMax = ours.transform.TransformPoint(Unity(max));

        foreach (var collider in copy.GetComponentsInChildren<BoxCollider>(true)) (collider.center, collider.size) = Fit(collider.transform, worldMin, worldMax);

        // People walk around this one, and the stock piece is a different size.
        foreach (var obstacle in copy.GetComponentsInChildren<NavMeshObstacle>(true)) (obstacle.center, obstacle.size) = Fit(obstacle.transform, worldMin, worldMax);

        if (root.Find("HeadBar") is { } bar && bar != null) bar.position = new UnityEngine.Vector3(bar.position.x, Math.Max(worldMin.y, worldMax.y) + HeadBarAboveTop, bar.position.z);

        if (root.Find("CenterPoint") is { } centre && centre != null) centre.position = (worldMin + worldMax) / 2f;

        Fit(look.Kind, root, ours.transform, holders);

        var animator = copy.GetComponent<ModelAnimator>();

        if (animator != null)
        {
            var list = new Il2CppSystem.Collections.Generic.List<MeshRenderer>();

            foreach (var renderer in made) list.Add(renderer);

            animator.Renderers = list;
            animator.Skinneds = new Il2CppSystem.Collections.Generic.List<SkinnedMeshRenderer>();
        }
        else
        {
            _log($"the stock prefab has no model animator; the {look.Name} may not light up when picked");
        }

        SetDyes(copy, look, painted, made);

        _log($"{look.Name} model built: {model.TriangleCount} triangles, {made.Count} meshes, {model.Materials.Count} materials");
    }

    /// <summary>Puts what the stock prefab carries besides its meshes where our piece needs it.</summary>
    private static void Fit(PieceKind kind, Transform root, Transform ours, Dictionary<string, Transform> holders)
    {
        if (PieceParts.Doors(kind).Count > 0) AddHinges(root, ours.gameObject.layer);

        if (kind == PieceRows.MiniFridge) FitFridge(root, ours);
        else if (kind == PieceRows.SlimWasher) FitWasher(root, ours, holders);
        else if (kind == PieceRows.Armchair) FitArmchair(root, ours, holders);
    }

    /// <summary>The game times a door only on a prefab with these two hinges. Ours are empty: the mod turns our doors along with them.</summary>
    private static void AddHinges(Transform root, int layer)
    {
        var at = root;

        foreach (var name in FridgePart.Split('/')) at = ChildOf(at, name, layer);

        foreach (var name in HingeNames) ChildOf(at, name, layer);
    }

    private static Transform ChildOf(Transform parent, string name, int layer)
    {
        if (parent.Find(name) is { } found && found != null) return found;

        var made = new GameObject(name) { layer = layer };

        made.transform.SetParent(parent, false);

        return made.transform;
    }

    /// <summary>The stock light is switched on with the door. It moves inside ours; the cold mist is made for a much bigger fridge and goes.</summary>
    private static void FitFridge(Transform root, Transform ours)
    {
        if (root.GetComponentInChildren<ParticleSystem>(true) is { } mist && mist != null) Object.DestroyImmediate(mist.gameObject);

        if (root.GetComponentInChildren<Light>(true) is { } light && light != null)
        {
            light.transform.position = ours.TransformPoint(FridgeLight);
            light.range = Math.Min(light.range, FridgeLightRange);
        }
        else _log("the stock fridge has no light, so the mini fridge lights nothing around it when open");
    }

    /// <summary>The stock washer's sound and steam stay. Its drum, its shaking and its blinking light go, because ours has its own.</summary>
    private static void FitWasher(Transform root, Transform ours, Dictionary<string, Transform> holders)
    {
        foreach (var part in root.GetComponentsInChildren<EmissionBreathe>(true)) Object.DestroyImmediate(part);

        foreach (var part in root.GetComponentsInChildren<ConstantRotate>(true)) Object.DestroyImmediate(part);

        foreach (var part in root.GetComponentsInChildren<RunShake>(true)) Object.DestroyImmediate(part);

        Place(root, "FX_DrawerSteam", ours, DrawerSteam);
        Place(root, "PetPoint", ours, WasherTop);

        foreach (var led in PieceParts.Leds) holders[led].gameObject.SetActive(false);
    }

    private static void FitArmchair(Transform root, Transform ours, Dictionary<string, Transform> holders)
    {
        Place(root, "SitPoint", ours, Seat);
        Place(root, PieceRows.SittingSpot, ours, ChairStand);
        Place(root, "PetPoint", ours, PetSeat);

        // The back cushion leans, and is squeezed along its lean: its holder leans and its meshes are turned back.
        var back = holders[PieceParts.BackCushion];
        var lean = Quaternion.Euler(PieceParts.BackLean, 0f, 0f);

        for (var i = 0; i < back.childCount; i++) back.GetChild(i).localRotation = Quaternion.Inverse(lean);

        back.localRotation = lean;
    }

    private static void Place(Transform root, string name, Transform ours, UnityEngine.Vector3 at)
    {
        var part = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

        if (part == null) _log($"the stock prefab has no {name}, so it is not moved to fit");
        else part.position = ours.TransformPoint(at);
    }

    /// <summary>The middle and size of a box between two world corners, as <paramref name="at"/> measures them.</summary>
    private static (UnityEngine.Vector3 Center, UnityEngine.Vector3 Size) Fit(Transform at, UnityEngine.Vector3 worldMin, UnityEngine.Vector3 worldMax)
    {
        var min = new UnityEngine.Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var max = new UnityEngine.Vector3(float.MinValue, float.MinValue, float.MinValue);

        for (var i = 0; i < 8; i++)
        {
            var corner = new UnityEngine.Vector3((i & 1) == 0 ? worldMin.x : worldMax.x, (i & 2) == 0 ? worldMin.y : worldMax.y, (i & 4) == 0 ? worldMin.z : worldMax.z);
            var point = at.InverseTransformPoint(corner);

            min = UnityEngine.Vector3.Min(min, point);
            max = UnityEngine.Vector3.Max(max, point);
        }

        return ((min + max) / 2f, max - min);
    }

    /// <summary>
    /// A holder for each separate part of the model (a door, the drum, a cushion) at its own origin, hung on the part it belongs to.
    /// The body's meshes hang straight on the model.
    /// </summary>
    private static Dictionary<string, Transform> Pivots(Transform model, Model source, int layer)
    {
        var holders = new Dictionary<string, Transform> { [Glb.BodyName] = model };

        foreach (var part in source.Parts.Where(part => part.Name != Glb.BodyName))
        {
            var pivot = new GameObject(part.Name) { layer = layer };

            pivot.transform.SetParent(model, false);
            pivot.transform.localPosition = Unity(part.Pivot);
            holders[part.Name] = pivot.transform;
        }

        foreach (var part in source.Parts)
            if (part.Parent != null && holders.TryGetValue(part.Parent, out var parent)) holders[part.Name].SetParent(parent, true);

        return holders;
    }

    private static MeshRenderer MakeMesh(Transform parent, string name, ModelMesh source, Material material, int layer)
    {
        var piece = new GameObject(name) { layer = layer };

        piece.transform.SetParent(parent, false);

        piece.AddComponent<MeshFilter>().sharedMesh = NewMesh(name, source);

        var renderer = piece.AddComponent<MeshRenderer>();

        renderer.sharedMaterial = material;

        return renderer;
    }

    private static Mesh NewMesh(string name, ModelMesh source)
    {
        var mesh = new Mesh { name = name };

        if (source.Positions.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;

        mesh.vertices = source.Positions.Select(Unity).ToArray();
        mesh.normals = source.Normals.Select(Unity).ToArray();
        mesh.uv = source.Uvs.Select(uv => new UnityEngine.Vector2(uv.X, uv.Y)).ToArray();
        mesh.triangles = source.Triangles;
        mesh.RecalculateBounds();

        // The painted parts have a normal map, which needs these.
        mesh.RecalculateTangents();
        mesh.UploadMeshData(true);

        return mesh;
    }

    /// <summary>
    /// Fills the stock dye palette with the piece's own. The painted parts get one copy per dye on the game's dye shader
    /// (SL/LitDye, taken from the stock dyed materials), sharing one set of grey pictures and one mask, so the game
    /// colours the piece the way it colours its own furniture. The game swaps them in when the player dyes it. The
    /// colours come from the stock palette.
    /// </summary>
    private static void SetDyes(GameObject copy, Look look, Material painted, List<MeshRenderer> made)
    {
        var name = look.Name;
        var palette = copy.GetComponent<FurnitureDyePalette>();
        var stock = palette?.Entries != null && palette.Entries.Length > 0 ? palette.Entries[0]?.Variants : null;
        var shader = stock != null && stock.Length > 0 ? stock[0]?.shader : null;

        if (palette == null || stock == null || shader == null)
        {
            _log($"the stock prefab has no dyed materials, so the {name} cannot be dyed");

            return;
        }

        var colours = new List<Color>();

        for (var i = 0; i < stock.Length; i++)
        {
            var stockDye = stock[i];

            if (stockDye == null || !stockDye.HasProperty("_DyeColor"))
            {
                _log($"the stock dye {i + 1} has no colour, so the {name} cannot be dyed");

                return;
            }

            colours.Add(stockDye.GetColor("_DyeColor"));
        }

        // Swapping the shader keeps every property both shaders share: our maps, colours and keywords.
        var grey = PutPictures(new Material(painted) { shader = shader }, look.Picture("dyed_D"), look.Picture("M1"), painted.GetTexture("_BumpMap"));
        var variants = new Il2CppReferenceArray<Material>(colours.Count);

        grey.SetTexture("_DyeMask", LoadPicture(look.Picture("dye_mask"), linear: true));

        for (var slot = 0; slot < colours.Count; slot++)
        {
            var variant = new Material(grey) { name = $"{painted.name}_Dye{slot + 1:00}" };

            variant.SetColor("_DyeColor", colours[slot]);
            variants[slot] = variant;
        }

        Object.DestroyImmediate(grey);

        palette.Entries = new Il2CppReferenceArray<FurnitureDyePalette.DyeEntry>(new[] { new FurnitureDyePalette.DyeEntry { BaseMaterial = painted, Variants = variants } });

        // Only the painted parts. The game puts back the materials it first saw on everything listed here, which would
        // take the glowing parts' own materials away from PieceRigs.
        var dyed = made.Where(renderer => renderer.sharedMaterial == painted).ToList();

        palette.Targets = new Il2CppReferenceArray<Renderer>(dyed.Count);

        for (var i = 0; i < dyed.Count; i++) palette.Targets[i] = dyed[i];

        _log($"{name} dyes: {colours.Count} colours on {shader.name}");
    }

    /// <summary>Puts our pictures on a copy of the stock piece's material, which keeps the look of the game's furniture.</summary>
    private static Material PutPictures(Material material, string colours, string surface, Texture normals)
    {
        var colour = LoadPicture(colours, linear: false);

        // One picture holds metal in red, gloss in green and shading in blue, as the game's furniture has it.
        var metal = LoadPicture(surface, linear: true);

        foreach (var (map, picture) in new (string, Texture)[] { ("_BaseMap", colour), ("_MainTex", colour), ("_MetallicGlossMap", metal), ("_OcclusionMap", metal), ("_BumpMap", normals) })
            if (material.HasProperty(map)) SetPicture(material, map, picture);

        return material;
    }

    // The stock material may repeat or shift its pictures, and ours fit the model as they are.
    private static void SetPicture(Material material, string map, Texture picture)
    {
        material.SetTexture(map, picture);
        material.SetTextureScale(map, UnityEngine.Vector2.one);
        material.SetTextureOffset(map, UnityEngine.Vector2.zero);
    }

    /// <summary>
    /// A jpg from the DLL. A picture made in DXT1 stays packed on the graphics card at an eighth of the size; the normal
    /// map is left unpacked, because packing shows as steps in the shine.
    /// </summary>
    private static Texture2D LoadPicture(string file, bool linear, bool isSmall = true)
    {
        // LoadImage gives the texture the jpg's size.
        var texture = new Texture2D(4, 4, isSmall ? TextureFormat.DXT1 : TextureFormat.RGB24, true, linear)
        {
            name = MaterialPrefix + file,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4,
        };

        if (!ImageConversion.LoadImage(texture, new Il2CppStructArray<byte>(Resource(file)), true)) throw new InvalidOperationException(file + " could not be read");

        return texture;
    }

    private static Material MakeMaterial(Material stock, ModelMaterial source, IReadOnlyList<byte[]> images)
    {
        var material = new Material(stock) { name = MaterialPrefix + source.Name };

        foreach (var map in new[] { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_EmissionMap", "_DetailAlbedoMap", "_DetailNormalMap", "_SpecGlossMap" })
            if (material.HasProperty(map)) material.SetTexture(map, null);

        foreach (var keyword in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_EMISSION", "_DETAIL_MULX2", "_SPECGLOSSMAP" }) material.DisableKeyword(keyword);

        Texture texture = source.Image is int image ? MakeTexture(source.Name, Png.Decode(images[image])) : Texture2D.whiteTexture;

        foreach (var map in new[] { "_BaseMap", "_MainTex" })
            if (material.HasProperty(map)) SetPicture(material, map, texture);

        // glTF colours are linear; Unity takes material colours as sRGB and converts them itself.
        var colour = new Color(source.BaseColor.X, source.BaseColor.Y, source.BaseColor.Z, source.BaseColor.W).gamma;

        foreach (var name in new[] { "_BaseColor", "_Color" })
            if (material.HasProperty(name)) material.SetColor(name, colour);

        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", source.Metallic);

        foreach (var name in new[] { "_Smoothness", "_Glossiness" })
            if (material.HasProperty(name)) material.SetFloat(name, 1f - source.Roughness);

        // The lights glow. glTF gives a linear colour times a strength; Unity wants the sRGB colour and converts it, so
        // the colour is converted at full brightness and then scaled. The ones that change start dark.
        var bright = Math.Max(source.Emissive.X, Math.Max(source.Emissive.Y, source.Emissive.Z));

        if (Glowing.Contains(source.Name) || bright > 0f)
        {
            var glow = Glowing.Contains(source.Name) ? Color.black : new Color(source.Emissive.X / bright, source.Emissive.Y / bright, source.Emissive.Z / bright).gamma * bright;

            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", glow);

            if (source.EmissiveImage is int lit) material.SetTexture("_EmissionMap", source.EmissiveImage == source.Image ? texture : MakeTexture(source.Name + "_Glow", Png.Decode(images[lit])));
        }

        if (source.Name == PieceParts.Glass) MakeClear(material);

        return material;
    }

    /// <summary>Sets the game's lit shader to draw see-through, as its material editor would.</summary>
    private static void MakeClear(Material material)
    {
        foreach (var (name, value) in new[] { ("_Surface", 1f), ("_Blend", 0f), ("_ZWrite", 0f), ("_SrcBlend", 1f), ("_DstBlend", 10f) })
            if (material.HasProperty(name)) material.SetFloat(name, value);

        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
    }

    /// <summary>
    /// Png rows run from the top down and Unity's from the bottom up, and glTF's uvs start at the top while Unity's
    /// start at the bottom: the two flips cancel, so the rows go in as they are.
    /// </summary>
    private static Texture2D MakeTexture(string name, Picture picture)
    {
        var texture = new Texture2D(picture.Width, picture.Height, TextureFormat.RGBA32, true)
        {
            name = MaterialPrefix + name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
        };
        var pixels = new Il2CppStructArray<Color32>(picture.Width * picture.Height);

        for (var p = 0; p < pixels.Length; p++)
            pixels[p] = new Color32(picture.Rgba[p * 4], picture.Rgba[p * 4 + 1], picture.Rgba[p * 4 + 2], picture.Rgba[p * 4 + 3]);

        texture.SetPixels32(pixels);
        texture.Apply(true, true);

        return texture;
    }

    private static UnityEngine.Vector3 Divide(UnityEngine.Vector3 v, UnityEngine.Vector3 by) => new(v.x / by.x, v.y / by.y, v.z / by.z);

    private static UnityEngine.Vector3 Unity(Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>One piece's model: where the game asks for it, the stock prefab it is built on, and the copy once built.</summary>
    private sealed class Look
    {
        public Look(PieceKind kind)
        {
            Kind = kind;
            Path = Folder + kind.ResName;
            StockPath = Folder + kind.Copied.Prefab;
            // P_Sofa_009_S1_M03 holds meshes named G_Sofa_009 and on.
            StockPart = "G_" + kind.Copied.Prefab.Substring(2, kind.Copied.Prefab.IndexOf("_S", StringComparison.Ordinal) - 2);
        }

        public PieceKind Kind { get; }

        public string Name => Kind.Name;

        public string ResName => Kind.ResName;

        public string StockPart { get; }

        public string Picture(string map) => $"{Kind.Part}_{map}.jpg";

        public string Path { get; }

        public string StockPath { get; }

        public GameObject? Template { get; set; }

        public Model? Model { get; set; }

        public bool HasFailed { get; set; }
    }

    internal static byte[] Resource(string name)
    {
        using var stream = typeof(PieceModel).Assembly.GetManifestResourceStream(name) ?? throw new FileNotFoundException("the mod's DLL is missing " + name);
        using var copy = new MemoryStream();

        stream.CopyTo(copy);

        return copy.ToArray();
    }
}
