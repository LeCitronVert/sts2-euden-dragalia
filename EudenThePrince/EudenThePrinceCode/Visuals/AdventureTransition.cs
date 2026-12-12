using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Nodes;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// The Prince's start-of-run transition: the screen goes black, except for a circle in which he runs from left to right
/// with Notte flying around his head, to "The adventure continues!".
/// </summary>
public static class AdventureTransition
{
    /// <summary>
    /// How <see cref="Patches.AdventureTransitionPatch"/> recognizes the Prince's transition. The game loads it too: a plain
    /// fade to black.
    /// </summary>
    public static readonly string MaterialPath = ScenePath("materials", "euden_transition_mat.tres");

    /// <summary>
    /// The voice line. It's his CharacterTransitionSfx, but the game plays that too early: the patch holds it back, and it's
    /// played here when the circle opens.
    /// </summary>
    public static readonly string VoicePath = ScenePath("audio", "the_adventure_continues.ogg");

    private const float FadeToBlack = 0.25f;
    private const float RunDuration = 2.1f;
    /// <summary>At both ends of the run, the circle opens and closes.</summary>
    private const float IrisDuration = 0.3f;

    // Shares of the screen's width
    private const float RunStart = 0.12f;
    private const float RunEnd = 0.88f;

    // Shares of the screen's height
    private const float CircleRadius = 0.34f;
    private const float PrinceHeight = 0.37f;
    private const float NotteHeight = 0.13f;
    private const float BackgroundTop = -0.27f;
    private const float GroundTop = 0.65f;
    private const float PrinceFeet = 0.705f;
    private static readonly Vector2 ShadowSize = new(0.18f, 0.034f);

    // Notte's flight around his head, also in shares of the screen's height: an ellipse, lower when she's in front of him
    private const float OrbitHeight = 0.32f;
    private static readonly Vector2 OrbitRadius = new(0.125f, 0.03f);
    private const float OrbitTurns = 1.5f;
    /// <summary>How much larger she gets in front, and smaller behind.</summary>
    private const float OrbitDepth = 0.12f;

    // The models: pixels per unit in their viewport, height in units, the middle of Notte's body, and how far he runs in a second
    private const float PrincePixels = 541f;
    private const float NottePixels = 325f;
    private const float ModelHeight = 1.02f;
    private const float NotteMiddle = 0.67f;
    private const float RunSpeed = 3.57f;
    /// <summary>He holds his sword out to his side: any closer to a profile, and it can't be seen.</summary>
    private const float PrinceYaw = 35f;

    /// <summary>Over all of the game's interface.</summary>
    private const int Layer = 100;

    private static string ScenePath(string folder, string file) => Path.Join(MainFile.ResPath, folder, file);

    /// <summary>Leaves the screen black, like the game's own.</summary>
    public static async Task Play(NTransition transition, CancellationToken? cancelToken)
    {
        await transition.FadeOut(FadeToBlack, cancelToken: cancelToken);
        if (cancelToken is { IsCancellationRequested: true }) return;

        CanvasLayer? layer = null;
        try
        {
            layer = new CanvasLayer { Layer = Layer };
            var move = Build(layer, transition.GetViewportRect().Size);
            var voice = new ModSound(VoicePath);
            voice.GetOrLoadStream();
            transition.AddChild(layer);
            // Everything is loaded and drawn a first time behind the black, so nothing delays the run once the voice starts
            for (var i = 0; i < 2; i++) await layer.ToSignal(layer.GetTree(), SceneTree.SignalName.ProcessFrame);

            ModAudio.PlaySoundGlobal(voice);
            var tween = layer.CreateTween();
            tween.TweenMethod(Callable.From(move), 0f, 1f, RunDuration);
            await layer.ToSignal(tween, Tween.SignalName.Finished);
        }
        catch (Exception e)
        {
            // The run has to start anyway
            MainFile.Logger.Error($"The start-of-run transition failed: {e}");
        }
        finally
        {
            layer?.QueueFree();
        }
    }

    /// <summary>Fills the layer, and returns what to call with how far the run is (0 to 1).</summary>
    private static Action<float> Build(CanvasLayer layer, Vector2 screen)
    {
        var background = new Sprite2D
        {
            Texture = GD.Load<Texture2D>(ScenePath("images/char_select", "background.png")),
            Centered = false,
        };
        var pictureSize = background.Texture.GetSize();
        var zoom = Math.Max(screen.X / pictureSize.X, screen.Y / pictureSize.Y);
        background.Scale = new Vector2(zoom, zoom);
        // Its sky and castle, above the ground
        background.Position = new Vector2((screen.X - pictureSize.X * zoom) / 2f, BackgroundTop * screen.Y);
        layer.AddChild(background);

        // Twice, the second one mirrored so that they join: the ground moves under him
        var ground = new Control();
        for (var i = 0; i < 2; i++)
        {
            ground.AddChild(new TextureRect
            {
                Texture = GD.Load<Texture2D>(ScenePath("images/transition", "ground.png")),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                FlipH = i == 1,
                Position = new Vector2(i * screen.X, GroundTop * screen.Y),
                Size = new Vector2(screen.X, (1f - GroundTop) * screen.Y),
            });
        }
        layer.AddChild(ground);

        var shadowSize = ShadowSize * screen.Y;
        var shadow = new TextureRect
        {
            Texture = new GradientTexture2D
            {
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f),
                FillTo = new Vector2(1f, 0.5f),
                Gradient = new Gradient
                {
                    Offsets = [0.5f, 1f],
                    Colors = [new Color(0.04f, 0.16f, 0.08f, 0.5f), new Color(0.04f, 0.16f, 0.08f, 0f)],
                },
            },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = shadowSize,
        };
        layer.AddChild(shadow);

        var prince = LoadModel("prince_model.tscn");
        prince.Set("default_animation", "run");
        prince.GetNode<Node3D>("Viewport/Model").RotationDegrees = new Vector3(0f, PrinceYaw, 0f);
        var princeScale = PrinceHeight * screen.Y / (ModelHeight * PrincePixels);
        // He runs further than he moves on screen. The ground makes up for the rest, so his feet don't slide
        var runDistance = RunSpeed * RunDuration * Mathf.Sin(Mathf.DegToRad(PrinceYaw)) * PrincePixels * princeScale;
        var groundDistance = Math.Clamp(runDistance - (RunEnd - RunStart) * screen.X, 0f, screen.X);

        var notte = LoadModel("notte_model.tscn");
        var notteScale = NotteHeight * screen.Y / (ModelHeight * NottePixels);

        // Notte goes from 0 to 2, behind and in front of him
        prince.ZIndex = 1;
        layer.AddChild(prince);
        layer.AddChild(notte);

        var spotlight = new ShaderMaterial { Shader = GD.Load<Shader>(ScenePath("shaders", "spotlight.gdshader")) };
        spotlight.SetShaderParameter("size", screen);
        // Also keeps the mouse off the screen behind
        layer.AddChild(new ColorRect { Color = Colors.Black, Size = screen, Material = spotlight, ZIndex = 3 });

        Move(0f);
        return Move;

        void Move(float progress)
        {
            var center = new Vector2(Mathf.Lerp(RunStart, RunEnd, progress) * screen.X, screen.Y / 2f);
            var feet = new Vector2(center.X, PrinceFeet * screen.Y);
            Place(prince, princeScale, feet);
            ground.Position = new Vector2(-groundDistance * progress, 0f);
            shadow.Position = feet - shadowSize / 2f;

            // From behind his back to ahead of him. She faces right, so she's in front when she flies that way
            var angle = Mathf.Pi - Mathf.Tau * OrbitTurns * progress;
            var depth = Mathf.Sin(angle);
            var scale = notteScale * (1f + OrbitDepth * depth);
            var middle = new Vector2(center.X + OrbitRadius.X * screen.Y * Mathf.Cos(angle),
                (OrbitHeight + OrbitRadius.Y * depth) * screen.Y);
            Place(notte, scale, middle + new Vector2(0f, NotteMiddle * NottePixels * scale));
            notte.ZIndex = depth < 0f ? 0 : 2;

            var time = progress * RunDuration;
            var open = Math.Clamp(Math.Min(time, RunDuration - time) / IrisDuration, 0f, 1f);
            spotlight.SetShaderParameter("center", center);
            spotlight.SetShaderParameter("radius", Mathf.SmoothStep(0f, 1f, open) * CircleRadius * screen.Y);
        }
    }

    private static Sprite2D LoadModel(string scene) =>
        GD.Load<PackedScene>(ScenePath("scenes", scene)).Instantiate<Sprite2D>();

    /// <summary>Puts a model's feet somewhere (scenes/dl_model_sprite.gd).</summary>
    private static void Place(Sprite2D model, float scale, Vector2 feet)
    {
        model.Scale = new Vector2(scale, scale);
        // It needs its camera, so only once it's on screen
        if (model.IsInsideTree()) model.Position = feet - model.Call("feet_position").AsVector2() * scale;
    }
}
