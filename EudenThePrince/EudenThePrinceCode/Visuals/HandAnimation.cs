using EudenThePrince.EudenThePrinceCode.Extensions;
using Godot;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// The Prince's hand in the multiplayer relic fights. The game swaps between still images: his opens from the fist to the new
/// pose, or closes back, through the frames drawn by tools/render_rps_hands.gd.
/// </summary>
public static class HandAnimation
{
    private const int Frames = 4;
    private const float FrameTime = 0.03f;

    public static readonly string PointPath = Pose("point");
    public static readonly string RockPath = Pose("rock");
    public static readonly string PaperPath = Pose("paper");
    public static readonly string ScissorsPath = Pose("scissors");

    /// <summary>Call it once the hand shows its new pose.</summary>
    public static void Play(TextureRect hand, Texture2D? previous)
    {
        var pose = hand.Texture;
        if (pose == null || previous == null || pose == previous) return;
        var closes = pose.ResourcePath == RockPath;
        var sheetPath = (closes ? previous : pose).ResourcePath.Replace(".png", "_opening.png");
        if (!ResourceLoader.Exists(sheetPath)) return;

        var sheet = ResourceLoader.Load<Texture2D>(sheetPath);
        var size = new Vector2(sheet.GetWidth() / (float)Frames, sheet.GetHeight());
        var shown = pose;
        var tween = hand.CreateTween();
        for (var i = 0; i < Frames; i++)
        {
            var column = closes ? Frames - 1 - i : i;
            var frame = new AtlasTexture { Atlas = sheet, Region = new Rect2(new Vector2(size.X * column, 0f), size) };
            if (i == 0) Show(frame);
            else tween.TweenCallback(Callable.From(() => Show(frame)));
            tween.TweenInterval(FrameTime);
        }
        tween.TweenCallback(Callable.From(() => Show(pose)));
        return;

        // Unless the game changed the pose again meanwhile
        void Show(Texture2D texture)
        {
            if (hand.Texture != shown) return;
            hand.Texture = shown = texture;
        }
    }

    private static string Pose(string name) => $"hands/{name}.png".ImagePath();
}
