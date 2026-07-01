using UnityEngine;

/// <summary>
/// Visual asset bundle for one unit type, sourced from PixelLab.ai 8-direction exports
/// (Assets/Characters/&lt;unit&gt;/&lt;unit&gt;/rotations + animations/&lt;AnimName&gt;).
/// Built by Editor/UnitVisualImporter.cs into Assets/Resources/UnitVisuals/&lt;Name&gt;.asset
/// so it can be loaded at runtime via Resources.Load and applied with Unit.SetVisualSet.
/// </summary>
[CreateAssetMenu(fileName = "UnitVisualSet", menuName = "Citadel/Unit Visual Set")]
public class UnitVisualSet : ScriptableObject
{
    /// <summary>
    /// 8-way facing, indexed to match world-space movement angle sectors (0deg=E, 45deg=NE, ...).
    /// PixelLab direction names map 1:1: E=east, NE=north-east, N=north, NW=north-west,
    /// W=west, SW=south-west, S=south, SE=south-east.
    /// </summary>
    public enum Direction8 { E, NE, N, NW, W, SW, S, SE }

    [System.Serializable]
    public class DirAnim
    {
        public Sprite[] frames;
    }

    [Tooltip("Idle sprite per direction (rotations/), indexed by Direction8.")]
    public Sprite[] idle = new Sprite[8];

    [Tooltip("Walk/run animation frames per direction (animations/<Name>/), indexed by Direction8.")]
    public DirAnim[] walk = new DirAnim[8];

    [Tooltip("Animation playback speed in frames per second.")]
    public float frameRate = 8f;

    [Tooltip("Attack animation frames per direction (optional - empty array if the unit has none).")]
    public DirAnim[] attack = new DirAnim[8];

    [Tooltip("Attack animation playback speed in frames per second.")]
    public float attackFrameRate = 10f;

    public Sprite GetIdle(Direction8 dir)
    {
        if (idle == null || idle.Length != 8) return null;
        return idle[(int)dir];
    }

    public Sprite GetWalkFrame(Direction8 dir, int frameIndex)
    {
        if (walk == null || walk.Length != 8) return null;
        var anim = walk[(int)dir];
        if (anim?.frames == null || anim.frames.Length == 0) return null;
        return anim.frames[frameIndex % anim.frames.Length];
    }

    /// <summary>Number of attack-animation frames available for this direction (0 = no attack visual).</summary>
    public int GetAttackFrameCount(Direction8 dir)
    {
        if (attack == null || attack.Length != 8) return 0;
        return attack[(int)dir]?.frames?.Length ?? 0;
    }

    /// <summary>frameIndex is clamped to the last frame (holds the final pose if it overruns).</summary>
    public Sprite GetAttackFrame(Direction8 dir, int frameIndex)
    {
        int count = GetAttackFrameCount(dir);
        if (count == 0) return null;
        return attack[(int)dir].frames[Mathf.Clamp(frameIndex, 0, count - 1)];
    }

    /// <summary>
    /// Bucket a world-space movement vector into one of 8 sectors of 45deg, matching the
    /// isometric (2:1) projection used by GridManager.GridToWorld: a step that moves the
    /// world position straight up corresponds to "north", straight right to "east", etc.
    /// </summary>
    public static Direction8 GetDirection8(Vector2 delta)
    {
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        if (angle < 0f) angle += 360f;
        int sector = Mathf.RoundToInt(angle / 45f) % 8;
        return (Direction8)sector;
    }
}
