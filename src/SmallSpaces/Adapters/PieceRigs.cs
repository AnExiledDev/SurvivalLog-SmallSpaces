using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Show;
using SmallSpaces.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SmallSpaces.Adapters;

/// <summary>
/// Moves the pieces in the world. The game has working fridge doors that it keeps switched off, and times them itself:
/// the doors of ours run on that, so they open while the player looks inside. The washer and the armchair follow the
/// state the game puts their model in when someone starts and stops using them.
/// </summary>
internal static class PieceRigs
{
    // The states the game puts a piece's model in (AgentModel.ApplyModelState).
    private static readonly string[] InUse = { PieceRows.InUseState, "StateB_Open" };
    private static readonly string[] Stopped = { PieceRows.IdleState, "StateD_Close" };

    private static readonly Dictionary<IntPtr, Rig> Rigs = new();
    private static Action<string> _log = _ => { };
    private static bool _hasFailed;
    private static bool _isRightCorner;

    /// <param name="log">For a hook that fails while the game runs; one that cannot be placed is logged by <paramref name="hooks"/>.</param>
    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string doorsShut = "the doors of the mini fridge, corner shelf and wall cabinet may stay shut";
        const string partsStill = "the washer's drum and the armchair's cushions may not move";

        _log = log;

        hooks.Patch(typeof(PieceRigs), typeof(AgentModel), "InitFridgeDoor", prefix: nameof(BeforeDoorSetup), postfix: nameof(AfterDoorSetup), consequence: doorsShut);
        hooks.Patch(typeof(PieceRigs), typeof(AgentModel), "ApplyFridgeDoorRatio", postfix: nameof(AfterDoorMoved), consequence: doorsShut);
        hooks.Patch(typeof(PieceRigs), typeof(AgentModel), "PlayFridgeDoorSfx", prefix: nameof(BeforeDoorSound), consequence: "the corner shelf and wall cabinet may sound like a fridge");
        hooks.Patch(typeof(PieceRigs), typeof(AgentModel), "ApplyModelState", postfix: nameof(AfterState), consequence: partsStill);
        hooks.Patch(typeof(PieceRigs), typeof(AgentModel), "OnDestroy", prefix: nameof(BeforeDestroy), consequence: "a piece may start out open or moving");
    }

    /// <summary>Which corner the shelves fit: turned a quarter they fit one on the right. Changes the ones already placed.</summary>
    public static void SetCorner(bool isRight)
    {
        _isRightCorner = isRight;

        foreach (var rig in Rigs.Values)
            if (!rig.IsGone) rig.FaceCorner(isRight);
    }

    // The switch is only on while one of our pieces is set up, so every other fridge stays as it is.
    private static void BeforeDoorSetup(AgentModel __instance, ref bool __state)
    {
        try
        {
            __state = false;

            if (KindOf(__instance) is not { } kind || PieceParts.Doors(kind).Count == 0 || AgentModel.FridgeDoorFeatureEnabled) return;

            AgentModel.FridgeDoorFeatureEnabled = true;
            __state = true;
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static void AfterDoorSetup(AgentModel __instance, bool __state)
    {
        if (__state) AgentModel.FridgeDoorFeatureEnabled = false;

        On(__instance, rig => rig.Rest());
    }

    private static void AfterDoorMoved(AgentModel __instance) => On(__instance, rig => rig.OpenDoors(DoorSwing.Open(__instance._fridgeDoorRatio)));

    // A shelf does not hum.
    private static bool BeforeDoorSound(AgentModel __instance) => KindOf(__instance) is not { IsFridge: false };

    private static void AfterState(AgentModel __instance, string __0)
    {
        if (KindOf(__instance) == null) return;

        if (InUse.Contains(__0)) On(__instance, rig => rig.Use(true));
        else if (Stopped.Contains(__0)) On(__instance, rig => rig.Use(false));
    }

    // The game may use the model again for another piece, so it goes back to rest.
    private static void BeforeDestroy(AgentModel __instance) => On(__instance, rig => rig.Rest(), makes: false);

    private static PieceKind? KindOf(AgentModel? model) => model is null ? null : PieceRows.OfFurniture(model.configId);

    private static void On(AgentModel model, Action<Rig> act, bool makes = true)
    {
        try
        {
            if (KindOf(model) is { } kind && RigOf(model, kind, makes) is { } rig) act(rig);
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static void Fail(Exception ex)
    {
        if (!_hasFailed) _log("a piece could not move with the game: " + ex);

        _hasFailed = true;
    }

    private static Rig? RigOf(AgentModel model, PieceKind kind, bool makes)
    {
        var body = model.Obj;

        if (body == null) return null;

        if (Rigs.TryGetValue(body.Pointer, out var rig))
        {
            if (!rig.IsGone) return rig;

            rig.Drop();
            Rigs.Remove(body.Pointer);
        }

        // The piece has the stock look when its own could not be built, and nothing to move then.
        var ours = makes ? body.transform.Find(PieceModel.ModelName) : null;

        if (ours == null) return null;

        rig = Rigs[body.Pointer] = new Rig(ours, kind);
        rig.FaceCorner(_isRightCorner);

        return rig;
    }

    /// <summary>
    /// Called every frame on the main thread. Returns at once when there is no piece, and passes over one nobody is
    /// using. The drum and the cushions move smoothly between the game's start and stop, and no game event fires per
    /// frame, so this has to.
    /// </summary>
    public static void Animate()
    {
        if (Rigs.Count == 0) return;

        var seconds = Time.deltaTime;
        List<IntPtr>? gone = null;

        foreach (var pair in Rigs)
        {
            if (pair.Value.IsGone) (gone ??= new List<IntPtr>()).Add(pair.Key);
            else pair.Value.Step(seconds);
        }

        if (gone == null) return;

        foreach (var key in gone)
        {
            Rigs[key].Drop();
            Rigs.Remove(key);
        }
    }

    /// <summary>One piece in the world: its moving parts, and glowing materials of its own so two pieces can differ.</summary>
    private sealed class Rig
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly Color LampWhite = new Color32(0xff, 0xf0, 0xcf, 0xff);
        private static readonly Color LedGreen = new Color32(0x58, 0xff, 0x9a, 0xff);

        private readonly Transform _body;
        private readonly Vector3 _place;
        private readonly PieceKind _kind;
        private readonly Dictionary<string, Material> _glows = new();
        private readonly (Transform Part, float Angle)[] _doors;
        private readonly PieceMotion? _motion;
        private readonly Dictionary<string, Transform> _parts = new();

        public Rig(Transform body, PieceKind kind)
        {
            _body = body;
            _place = body.localPosition;
            _kind = kind;

            foreach (var name in PieceParts.MoversOf(kind)) _parts[name] = body.Find(name);

            _doors = PieceParts.Doors(kind).Select(door => (_parts[door.Part], door.OpenAngle)).ToArray();
            _motion = kind == PieceRows.Armchair ? new ArmchairMotion() : kind == PieceRows.SlimWasher ? new WasherMotion() : null;

            foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>(true)) OwnGlow(renderer);
        }

        // Unity's == null asks the game every frame; a zero cached pointer gives the same answer without the call.
        public bool IsGone => _body is null || _body.WasCollected || _body.m_CachedPtr == IntPtr.Zero;

        private void OwnGlow(MeshRenderer renderer)
        {
            var shared = renderer.sharedMaterial;

            if (shared == null || PieceModel.GlowOf(shared.name) is not { } glow) return;

            if (!_glows.TryGetValue(glow, out var own)) _glows[glow] = own = new Material(shared);

            renderer.sharedMaterial = own;
        }

        public void Use(bool isInUse)
        {
            if (_motion != null) _motion.IsInUse = isInUse;
        }

        public void Step(float seconds)
        {
            if (_motion != null && _motion.Step(seconds)) Draw();
        }

        public void Rest()
        {
            OpenDoors(0f);
            _motion?.Reset();
            Draw();
        }

        public void OpenDoors(float open)
        {
            foreach (var (part, angle) in _doors) part.localRotation = Quaternion.AngleAxis(angle * open, Vector3.up);

            Glow(PieceParts.Lamp, LampWhite, open > 0.03f ? 2.2f : 0f);
        }

        public void FaceCorner(bool isRight)
        {
            if (_kind == PieceRows.CornerShelf) _body.localRotation = Quaternion.AngleAxis(isRight ? 90f : 0f, Vector3.up);
        }

        private void Draw()
        {
            if (_motion is ArmchairMotion chair)
            {
                _parts[PieceParts.Cushion].localScale = new Vector3(1f, chair.SeatHeight, 1f);
                _parts[PieceParts.BackCushion].localScale = new Vector3(1f, 1f, chair.BackThickness);
            }
            else if (_motion is WasherMotion washer) DrawWasher(washer);
        }

        private void DrawWasher(WasherMotion washer)
        {
            var (shakeX, shakeY) = washer.Shake;

            _body.localPosition = _place + new Vector3(shakeX, shakeY, 0f);
            _parts[PieceParts.Drum].localRotation = Quaternion.AngleAxis(washer.DrumAngle, Vector3.forward);
            _parts[PieceParts.Dial].localRotation = Quaternion.AngleAxis(washer.DialAngle, Vector3.forward);

            for (var i = 0; i < PieceParts.Clothes.Count; i++)
            {
                var (x, y, z, angle) = washer.Cloth(i);
                var cloth = _parts[PieceParts.Clothes[i]];

                cloth.localPosition = new Vector3(x, y, z);
                cloth.localRotation = Quaternion.AngleAxis(angle, Vector3.forward);
            }

            for (var i = 0; i < PieceParts.Leds.Count; i++)
            {
                var led = _parts[PieceParts.Leds[i]].gameObject;
                var isLit = washer.IsLit(i);

                if (led.activeSelf != isLit) led.SetActive(isLit);
            }

            Glow(PieceParts.Led, LedGreen, washer.IsInUse ? 1.8f : 0f);
        }

        private void Glow(string material, Color colour, float strength)
        {
            if (_glows.TryGetValue(material, out var own)) own.SetColor(EmissionColor, colour * strength);
        }

        public void Drop()
        {
            foreach (var material in _glows.Values)
                if (material != null) Object.Destroy(material);
        }
    }
}
