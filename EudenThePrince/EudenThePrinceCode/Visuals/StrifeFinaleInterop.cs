using EudenThePrince.EudenThePrinceCode.Dragons;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// Called by ShionTheBruiser's Act 4 (Strife) finale through BaseLib's ModInterop (it has a stub when this mod is missing):
/// Euden's Finish This, "Exalted Glory". Visual only: <c>hit</c> shows one of the finale's damage numbers.
/// Keep the names and signatures: they're matched by name from the other mod.
/// </summary>
public static class StrifeFinaleInterop
{
    private const string Animation = "exalted_glory";

    /// <summary>The allies' own effect in it: tiny copies of the ones that stand here at their real size.</summary>
    private const string SummonEffect = "EFF_SWD_04s0304_001";

    /// <summary>Over the characters who stepped forward (20 in the finale).</summary>
    private const int EffectsZ = 25;

    /// <summary>The explosion on the Architect that every ally adds their colour to.</summary>
    private static readonly string ExplosionPath = Path.Join(MainFile.ResPath, "scenes", "vfx", "exalted_explosion.gd");

    /// <summary>Over the Architect, under the effects.</summary>
    private const int ExplosionZ = 22;

    // In seconds
    /// <summary>When Euden strikes in his animation.</summary>
    private const float StrikeAt = 1.867f;
    private const float BetweenAllies = 0.55f;
    /// <summary>From an ally's appearance to their colour leaving them.</summary>
    private const float AllyStrikes = 0.5f;
    /// <summary>The same as in scenes/vfx/exalted_explosion.gd.</summary>
    private const float ColorTravels = 0.16f;
    private const float FadeTime = 0.2f;
    /// <summary>When he strikes in all: just after the last ally's colour. His animation starts in time for it.</summary>
    private static float StrikeTime => BetweenAllies * (Allies.Length - 1) + AllyStrikes + ColorTravels + 0.25f;

    private const int FinalHits = 4;
    private const float BetweenFinalHits = 0.1f;

    private static readonly Color PrinceColor = new(1f, 0.4f, 0.15f);

    /// <summary>An ally. At: their feet from Euden's. Front: drawn over him. Speed: of their animation, for it to strike in time.</summary>
    private sealed record Ally(string Scene, string Animation, Vector2 At, bool Front, float Speed, Color Color);

    /// <summary>The same four as in Dragalia Lost, in the order they come, with the colour of their element.</summary>
    private static readonly Ally[] Allies =
    [
        new("elisanne_model", "hallowed_waters", new Vector2(-135f, -25f), false, 1.5f, new Color(0.15f, 0.55f, 1f)),
        new("ranzal_model", "tornado_bash", new Vector2(-230f, 50f), true, 1.3f, new Color(0.25f, 1f, 0.3f)),
        new("cleo_model", "elder_cure", new Vector2(-310f, -40f), false, 2f, new Color(0.7f, 0.2f, 1f)),
        new("luca_model", "radiant_bonds", new Vector2(140f, -40f), false, 2.4f, new Color(1f, 0.85f, 0.15f)),
    ];

    /// <summary>
    /// Exalted Glory on Euden's visuals (a player's, or the ones the finale spawned: NCreatureVisuals). His allies come one
    /// after the other, each adding their colour to an explosion on the target, then he sets it off.
    /// <paramref name="hit"/> is called 8 times. False if it couldn't play (the finale then plays its generic attack).
    /// </summary>
    public static async Task<bool> ExaltedGlory(Node2D visuals, Creature target, Func<Task> hit)
    {
        if (visuals is not NCreatureVisuals || ShapeshiftVisuals.FindModel(visuals) is not Sprite2D prince) return false;
        if (NCombatRoom.Instance is not { } room || room.GetCreatureNode(target) is not { } targetNode) return false;

        // Himself again, if he was a dragon
        prince.Call("revert", true);
        ModelEffects.AimAt(target, prince);
        var effects = prince.Get("effects").As<Node2D>();
        effects.Set("without", new Godot.Collections.Array { SummonEffect });
        effects.ZIndex = EffectsZ;
        var explosion = new Node2D { ZIndex = ExplosionZ };
        var explosionId = explosion.GetInstanceId();
        explosion.SetScript(GD.Load<Script>(ExplosionPath));
        // The script replaced the C# side of it
        explosion = (Node2D)GodotObject.InstanceFromId(explosionId)!;
        room.CombatVfxContainer.AddChild(explosion);
        explosion.GlobalPosition = targetNode.Visuals.Bounds.GetGlobalRect().GetCenter();

        var animations = prince.Get("animations").As<AnimationPlayer>();
        SfxCmd.Play(ModelDb.Character<Character.EudenThePrince>().CastSfx);
        // Their own clocks, since an ally strikes while the next one appears
        var allies = new List<Sprite2D>();
        var moments = new List<(float At, Func<Task> Do)>();
        for (var i = 0; i < Allies.Length; i++)
        {
            var ally = Allies[i];
            var comes = i * BetweenAllies;
            moments.Add((comes, Now(() => { if (Summon(visuals, ally, target) is { } model) allies.Add(model); })));
            moments.Add((comes + AllyStrikes, Now(() => AddColor(explosion, visuals, ally))));
            moments.Add((comes + AllyStrikes + ColorTravels, hit));
        }
        moments.Add((StrikeTime - StrikeAt, Now(() => { if (GodotObject.IsInstanceValid(animations)) animations.Play(Animation); })));
        var now = 0f;
        foreach (var (at, act) in moments.OrderBy(moment => moment.At))
        {
            await Wait(at - now);
            now = at;
            await act();
        }
        await Wait(StrikeTime - now);
        if (GodotObject.IsInstanceValid(explosion)) explosion.Call("burst", PrinceColor);
        for (var i = 0; i < FinalHits; i++)
        {
            await hit();
            await Wait(BetweenFinalHits);
        }
        await Wait(0.5f);
        foreach (var model in allies.Where(GodotObject.IsInstanceValid)) Leave(model);
        await Wait(FadeTime);
        if (GodotObject.IsInstanceValid(effects))
        {
            effects.Set("without", new Godot.Collections.Array());
            effects.ZIndex = 0;
        }
        return true;
    }

    private static Func<Task> Now(Action action) => () =>
    {
        action();
        return Task.CompletedTask;
    };

    private static Sprite2D? Summon(Node2D visuals, Ally ally, Creature target)
    {
        if (!GodotObject.IsInstanceValid(visuals)) return null;
        var model = DragonPreloader.Get(Path.Join(MainFile.ResPath, "scenes", ally.Scene + ".tscn")).Instantiate<Sprite2D>();
        model.SelfModulate = Colors.White with { A = 0f };
        visuals.AddChild(model);
        if (!ally.Front) visuals.MoveChild(model, 0);
        model.Position = ally.At - model.Call("feet_position").AsVector2() * model.Scale;
        ModelEffects.AimAt(target, model);
        model.Get("effects").As<Node2D>().ZIndex = EffectsZ;
        model.Get("animations").As<AnimationPlayer>().Play(ally.Animation, customSpeed: ally.Speed);
        model.CreateTween().TweenProperty(model, "self_modulate:a", 1f, FadeTime);
        return model;
    }

    private static void Leave(Sprite2D model)
    {
        var tween = model.CreateTween();
        tween.TweenProperty(model, "self_modulate:a", 0f, FadeTime);
        tween.TweenCallback(Callable.From(model.QueueFree));
    }

    private static void AddColor(Node2D explosion, Node2D visuals, Ally ally)
    {
        if (!GodotObject.IsInstanceValid(explosion) || !GodotObject.IsInstanceValid(visuals)) return;
        // From their hands, about
        explosion.Call("add_color", ally.Color, visuals.ToGlobal(ally.At + new Vector2(40f, -90f)));
    }

    /// <summary>Not cut short by the fight ending.</summary>
    private static Task Wait(float seconds) => Cmd.Wait(seconds, ignoreCombatEnd: true);
}
