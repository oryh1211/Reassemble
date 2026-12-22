using System;
using UnityEngine;

internal sealed class LinkSpriteAnimation2D
{
    private const int CellsWide = 16;
    private const int BaseRows = 22;
    private const int HeadlessRows = 12;
    private const int CellsHigh = BaseRows + HeadlessRows;
    private const int Cell = 112;
    private const int Frames = 8;
    private const float PixelsPerUnit = 50f;
    private const float GroundPivot = 9f / Cell;
    private const int PoseRowCount = 41;

    private enum AtlasSheet { Base, Poses }

    private readonly struct PoseEntry : IEquatable<PoseEntry>
    {
        public readonly bool Valid;
        public readonly AtlasSheet Sheet;
        public readonly int Strip;
        public readonly LinkHeadAnchorSlot HeadSlot;
        public readonly bool IsJump;
        public readonly float PreviewLiftHeight;
        public readonly bool IsIdle;

        private PoseEntry(AtlasSheet sheet, int strip, LinkHeadAnchorSlot headSlot, bool isJump, float previewLiftHeight, bool isIdle)
        {
            Valid = true;
            Sheet = sheet;
            Strip = strip;
            HeadSlot = headSlot;
            IsJump = isJump;
            PreviewLiftHeight = previewLiftHeight;
            IsIdle = isIdle;
        }

        public static PoseEntry Base(int strip, LinkHeadAnchorSlot headSlot, bool isJump = false, float liftHeight = 13f, bool isIdle = false) =>
            new PoseEntry(AtlasSheet.Base, strip, headSlot, isJump, isJump ? liftHeight : 0f, isIdle);

        public static PoseEntry Poses(int row, LinkHeadAnchorSlot headSlot, bool isJump = false, float liftHeight = 13f) =>
            new PoseEntry(AtlasSheet.Poses, row, headSlot, isJump, isJump ? liftHeight : 0f, false);

        public bool Equals(PoseEntry other) => Valid == other.Valid && Sheet == other.Sheet && Strip == other.Strip;
        public override bool Equals(object obj) => obj is PoseEntry other && Equals(other);
        public override int GetHashCode() => ((int)Sheet << 16) ^ Strip ^ (Valid ? 1 << 24 : 0);
        public static bool operator ==(PoseEntry a, PoseEntry b) => a.Equals(b);
        public static bool operator !=(PoseEntry a, PoseEntry b) => !a.Equals(b);
    }

    // Named base-atlas poses (Link_Sprite_Atlas.png).
    private static readonly PoseEntry IdlePose = PoseEntry.Base(0, LinkHeadAnchorSlot.Idle, isIdle: true);
    private static readonly PoseEntry WalkPose = PoseEntry.Base(1, LinkHeadAnchorSlot.Walk);
    private static readonly PoseEntry NoLeftArmPose = PoseEntry.Base(2, LinkHeadAnchorSlot.NoLeftArm);
    private static readonly PoseEntry NoRightArmPose = PoseEntry.Base(3, LinkHeadAnchorSlot.NoRightArm);
    private static readonly PoseEntry NoArmsPose = PoseEntry.Base(4, LinkHeadAnchorSlot.NoArms);
    private static readonly PoseEntry HandsPose = PoseEntry.Base(9, LinkHeadAnchorSlot.Hands);
    private static readonly PoseEntry LeftHandPose = PoseEntry.Base(10, LinkHeadAnchorSlot.LeftHand);
    private static readonly PoseEntry RightHandPose = PoseEntry.Base(11, LinkHeadAnchorSlot.RightHand);

    private static readonly PoseEntry TopWalkPose = PoseEntry.Base(12, LinkHeadAnchorSlot.TopWalk);
    private static readonly PoseEntry TopLeftWalkPose = PoseEntry.Base(13, LinkHeadAnchorSlot.TopLeftWalk);
    private static readonly PoseEntry TopRightWalkPose = PoseEntry.Base(14, LinkHeadAnchorSlot.TopRightWalk);
    private static readonly PoseEntry TopJumpPose = PoseEntry.Base(15, LinkHeadAnchorSlot.TopJump, isJump: true);
    private static readonly PoseEntry TopLeftJumpPose = PoseEntry.Base(36, LinkHeadAnchorSlot.TopLeftJump, isJump: true);
    private static readonly PoseEntry TopRightJumpPose = PoseEntry.Base(37, LinkHeadAnchorSlot.TopRightJump, isJump: true);
    private static readonly PoseEntry TopDuckPose = PoseEntry.Base(38, LinkHeadAnchorSlot.TopDuck);

    private static readonly PoseEntry BottomWalkPose = PoseEntry.Base(16, LinkHeadAnchorSlot.None);
    private static readonly PoseEntry BottomJumpPose = PoseEntry.Base(17, LinkHeadAnchorSlot.None, isJump: true);
    private static readonly PoseEntry BottomLeftHopPose = PoseEntry.Base(18, LinkHeadAnchorSlot.None, isJump: true, liftHeight: 15f);
    private static readonly PoseEntry BottomRightHopPose = PoseEntry.Base(19, LinkHeadAnchorSlot.None, isJump: true, liftHeight: 15f);
    private static readonly PoseEntry BottomDuckPose = PoseEntry.Base(39, LinkHeadAnchorSlot.None);

    private static readonly PoseEntry LeftCrawlPose = PoseEntry.Base(20, LinkHeadAnchorSlot.LeftCrawl);
    private static readonly PoseEntry RightCrawlPose = PoseEntry.Base(21, LinkHeadAnchorSlot.None);
    private static readonly PoseEntry LeftSplitHopPose = PoseEntry.Base(22, LinkHeadAnchorSlot.LeftSplitHop, isJump: true);
    private static readonly PoseEntry RightSplitHopPose = PoseEntry.Base(23, LinkHeadAnchorSlot.None, isJump: true);
    private static readonly PoseEntry LeftDragPose = PoseEntry.Base(24, LinkHeadAnchorSlot.LeftDrag);
    private static readonly PoseEntry RightDragPose = PoseEntry.Base(25, LinkHeadAnchorSlot.None);
    private static readonly PoseEntry LeftDuckPose = PoseEntry.Base(40, LinkHeadAnchorSlot.LeftDuck);
    private static readonly PoseEntry RightDuckPose = PoseEntry.Base(41, LinkHeadAnchorSlot.None);

    // Structured lookup tables:
    // armsMask / legsMask: 0=None, 1=Left, 2=Right, 3=Both
    // postureState:        0=Normal, 1=Low, 2=Airborne, 3=Low+Airborne
    private static readonly PoseEntry[] WholeWalkByArms =
    {
        NoArmsPose, NoRightArmPose, NoLeftArmPose, WalkPose
    };

    private static readonly PoseEntry[,] WholeNoLegsTable =
    {
        { PoseEntry.Poses(24, LinkHeadAnchorSlot.ProneTorso), PoseEntry.Poses(25, LinkHeadAnchorSlot.ProneTorso) },
        { LeftHandPose, LeftHandPose },
        { RightHandPose, RightHandPose },
        { HandsPose, HandsPose }
    };

    // Rows 0..11: Whole airborne / single-leg hop variants; Rows 12..23: Whole crouch variants.
    private static readonly PoseEntry[] WholePoseSheet = BuildWholePoseSheet();

    private static readonly PoseEntry[,] WaistUpperTable =
    {
        // arms=0: None
        { PoseEntry.Poses(26, LinkHeadAnchorSlot.ProneTorso), PoseEntry.Poses(27, LinkHeadAnchorSlot.ProneTorso),
          PoseEntry.Poses(26, LinkHeadAnchorSlot.ProneTorso), PoseEntry.Poses(27, LinkHeadAnchorSlot.ProneTorso) },
        // arms=1: Left only
        { TopLeftWalkPose, PoseEntry.Poses(28, LinkHeadAnchorSlot.TopDuck), TopLeftJumpPose, PoseEntry.Poses(28, LinkHeadAnchorSlot.TopDuck) },
        // arms=2: Right only
        { TopRightWalkPose, PoseEntry.Poses(29, LinkHeadAnchorSlot.TopDuck), TopRightJumpPose, PoseEntry.Poses(29, LinkHeadAnchorSlot.TopDuck) },
        // arms=3: Both
        { TopWalkPose, TopDuckPose, TopJumpPose, TopJumpPose }
    };

    private static readonly PoseEntry[,] WaistLowerTable =
    {
        // legs=0: None
        { PoseEntry.Poses(30, LinkHeadAnchorSlot.None), PoseEntry.Poses(30, LinkHeadAnchorSlot.None),
          PoseEntry.Poses(30, LinkHeadAnchorSlot.None), PoseEntry.Poses(30, LinkHeadAnchorSlot.None) },
        // legs=1: Left only
        { BottomLeftHopPose, PoseEntry.Poses(31, LinkHeadAnchorSlot.None), BottomLeftHopPose, PoseEntry.Poses(31, LinkHeadAnchorSlot.None) },
        // legs=2: Right only
        { BottomRightHopPose, PoseEntry.Poses(32, LinkHeadAnchorSlot.None), BottomRightHopPose, PoseEntry.Poses(32, LinkHeadAnchorSlot.None) },
        // legs=3: Both
        { BottomWalkPose, BottomDuckPose, BottomJumpPose, BottomJumpPose }
    };

    // [owner: 0=Left, 1=Right][limbMask: (arm?1:0)|(leg?2:0)][low: 0=Stand, 1=Low]
    private static readonly PoseEntry[,,] VerticalHalfTable =
    {
        {
            { PoseEntry.Poses(33, LinkHeadAnchorSlot.LeftCrawl), PoseEntry.Poses(34, LinkHeadAnchorSlot.LeftDuck) },
            { LeftDragPose, PoseEntry.Poses(36, LinkHeadAnchorSlot.LeftDuck) },
            { LeftSplitHopPose, PoseEntry.Poses(35, LinkHeadAnchorSlot.LeftDuck) },
            { LeftCrawlPose, LeftDuckPose }
        },
        {
            { PoseEntry.Poses(37, LinkHeadAnchorSlot.None), PoseEntry.Poses(38, LinkHeadAnchorSlot.None) },
            { RightDragPose, PoseEntry.Poses(40, LinkHeadAnchorSlot.None) },
            { RightSplitHopPose, PoseEntry.Poses(39, LinkHeadAnchorSlot.None) },
            { RightCrawlPose, RightDuckPose }
        }
    };

    private static readonly Rect[] ProjectileRects =
    {
        new Rect(1061, 714, 6, 28),
        new Rect(1173, 714, 6, 28),
        new Rect(1284, 707, 8, 41),
        new Rect(1396, 707, 8, 41)
    };

    private static PoseEntry[] BuildWholePoseSheet()
    {
        var table = new PoseEntry[24];
        for (int row = 0; row < 24; row++)
        {
            bool isJump = row < 12;
            LinkHeadAnchorSlot headSlot = row < 4 ? LinkHeadAnchorSlot.LeftHop
                : row < 8 ? LinkHeadAnchorSlot.RightHop
                : row < 12 ? LinkHeadAnchorSlot.Jump
                : LinkHeadAnchorSlot.Duck;
            float liftHeight = row < 8 ? 15f : 13f;
            table[row] = PoseEntry.Poses(row, headSlot, isJump, liftHeight);
        }
        return table;
    }

    private readonly Texture2D texture;
    private readonly Texture2D poses;
    private readonly Sprite[] poseCells = new Sprite[PoseRowCount * Frames];
    private readonly Sprite[] cells = new Sprite[CellsWide * CellsHigh];
    private readonly bool[] ownsCell = new bool[CellsWide * CellsHigh];
    private readonly Sprite[] limbProjectiles = new Sprite[LinkTethers2D.Count - 1];
    private readonly SpriteRenderer[] renderers = new SpriteRenderer[2];
    private readonly PoseEntry[] last = new PoseEntry[2];
    private readonly float[] phase = new float[2];
    private readonly int[] shownFrame = new int[2];
    private readonly float[] stepClock = new float[2];
    private readonly bool[] hasShown = new bool[2];
    public Vector2? SeatedHeadPosition { get; private set; }

    public LinkSpriteAnimation2D(Transform root, Texture2D texture, Material material)
    {
        if (texture == null) texture = Resources.Load<Texture2D>("Link_Sprite_Atlas");
        poses = Resources.Load<Texture2D>("Link_Poses");
        if (!texture || texture.width != CellsWide * Cell || texture.height != CellsHigh * Cell ||
            !poses || poses.width != 16 * Cell || poses.height != 21 * Cell)
            throw new InvalidOperationException("Missing or resized Link atlas. Check Resources and Max Size (4096).");

        this.texture = texture;
        foreach (Sprite sprite in Resources.LoadAll<Sprite>("Link_Sprite_Atlas"))
        {
            Vector2 origin = sprite.rect.position;
            int col = Mathf.RoundToInt(origin.x / Cell);
            int row = Mathf.RoundToInt(origin.y / Cell);
            if (sprite.texture == texture && sprite.rect.width == Cell && sprite.rect.height == Cell &&
                row >= 0 && row < CellsHigh && col >= 0 && col < CellsWide)
                cells[row * CellsWide + col] = sprite;
        }

        // Build missing cells once so entering a new pose never creates sprites in Render.
        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i]) continue;
            cells[i] = MakeCell(texture, i % CellsWide, i / CellsWide);
            ownsCell[i] = true;
        }
        for (int i = 0; i < poseCells.Length; i++)
        {
            int strip = i / Frames;
            poseCells[i] = MakeCell(poses, strip / 21 * Frames + i % Frames, 20 - strip % 21);
        }

        for (int index = 0; index < renderers.Length; index++)
        {
            GameObject art = new GameObject("Sprite atlas body " + (index + 1));
            art.transform.SetParent(root, false);
            renderers[index] = art.AddComponent<SpriteRenderer>();
            renderers[index].sortingOrder = 3;
            if (material != null)
                renderers[index].sharedMaterial = material;
        }

        for (int index = 0; index < limbProjectiles.Length; index++)
        {
            limbProjectiles[index] = Sprite.Create(texture, ProjectileRects[index], Vector2.one * 0.5f,
                PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
    }

    public Sprite LimbProjectile(LinkPart kind) => limbProjectiles[(int)kind - 1];

    public void Render(LinkBody2D bodies, LinkTethers2D tethers, LinkMovement2D movement)
    {
        SeatedHeadPosition = null;
        if (texture == null)
            return;

        int armsMask = (tethers.IsOut(LinkPart.LeftArm) ? 0 : 1) | (tethers.IsOut(LinkPart.RightArm) ? 0 : 2);
        int legsMask = (tethers.IsOut(LinkPart.LeftLeg) ? 0 : 1) | (tethers.IsOut(LinkPart.RightLeg) ? 0 : 2);

        for (int index = 0; index < renderers.Length; index++)
        {
            SpriteRenderer renderer = renderers[index];
            if (index == 1 && !bodies.IsSplit)
            {
                renderer.enabled = false;
                last[index] = default;
                ResetStep(index);
                continue;
            }

            Rigidbody2D driver = bodies.Body(index);
            bool low = bodies.Scale(index) < 0.99f;
            bool airborne = driver.linearVelocity.y > 0.12f || !bodies.IsGrounded(index);
            float speed = Mathf.Abs(driver.linearVelocity.x);
            PoseEntry pose = Choose(bodies.Form, index, armsMask, legsMask, low, airborne, speed);
            renderer.enabled = true;
            bool poseChanged = last[index] != pose;
            if (poseChanged)
            {
                // Keep the jump clock when an arm leaves or returns in mid-air.
                if (!last[index].IsJump || !pose.IsJump) phase[index] = 0f;
                last[index] = pose;
            }

            int rawFrame = Advance(index, pose, speed, airborne, driver.linearVelocity.y);
            float stepInterval = LinkStylePlate.Current.StepInterval(index);
            if (stepInterval <= 0f || poseChanged || !hasShown[index] || (!pose.IsJump && !pose.IsIdle && speed < 0.08f))
            {
                shownFrame[index] = rawFrame;
                stepClock[index] = 0f;
                hasShown[index] = true;
            }
            else
            {
                stepClock[index] += Time.deltaTime;
                if (stepClock[index] >= stepInterval)
                {
                    stepClock[index] %= stepInterval;
                    shownFrame[index] = rawFrame;
                }
            }

            // The preview lift and seated head must follow the same held drawing.
            int frame = shownFrame[index];
            LinkHeadAnchorSlot headSlot = index == 0 ? pose.HeadSlot : LinkHeadAnchorSlot.None;
            renderer.sprite = Frame(pose, frame, headSlot);
            renderer.flipX = movement.Facing(index) < 0f && !pose.IsIdle;
            renderer.color = index == 0 ? LinkPrototypeView2D.Ink : LinkPalette.Cobalt;

            float floor = bodies.Form == LinkForm.Waist && index == 0 ? 0f : -LinkBody2D.LegHeight;
            // Physics already lifts the object. Cancel the artwork's small preview-only jump arc.
            if (airborne && pose.IsJump)
                floor -= PreviewLift(frame, pose.PreviewLiftHeight) / PixelsPerUnit;
            renderer.transform.position = driver.transform.position + new Vector3(bodies.LateralOffset(index), floor, 0f);
            if (headSlot != LinkHeadAnchorSlot.None)
            {
                Vector2 center = LinkHeadAnchors2D.Center(headSlot, frame);
                Vector2 offset = new Vector2(center.x, Cell - center.y) - renderer.sprite.pivot;
                if (renderer.flipX)
                    offset.x = -offset.x;
                SeatedHeadPosition = renderer.transform.TransformPoint(offset / renderer.sprite.pixelsPerUnit);
            }
        }
    }

    // The final half-row holds the single head sprite, shared by every pose.
    public Sprite CreateHead(float diameter) =>
        Sprite.Create(poses, new Rect(920, 24, 64, 64), Vector2.one * 0.5f,
            64f / diameter, 0, SpriteMeshType.FullRect);

    private int Advance(int index, PoseEntry pose, float speed, bool airborne, float verticalSpeed)
    {
        if (pose.IsJump)
        {
            if (!airborne)
                return 0;
            phase[index] += Time.deltaTime;
            if (verticalSpeed >= 0f)
                return Mathf.Clamp(2 + (int)(phase[index] * 8f), 2, 4);
            return verticalSpeed > -1f ? 4 : verticalSpeed > -3f ? 5 : 6;
        }

        if (speed < 0.08f && !pose.IsIdle)
            return 0;
        float rate = pose.IsIdle ? 4f : Mathf.Clamp(4.5f + speed * 1.6f, 4.5f, 18f);
        phase[index] = Mathf.Repeat(phase[index] + Time.deltaTime * rate, Frames);
        return (int)phase[index];
    }

    private static float PreviewLift(int frame, float height)
    {
        float factor = frame == 4 ? 1f : frame == 3 || frame == 5 ? 0.82f : 0.44f;
        return factor * height;
    }

    private static PoseEntry Choose(LinkForm form, int owner, int armsMask, int legsMask,
        bool low, bool airborne, float speed)
    {
        if (form == LinkForm.Vertical)
        {
            int bit = owner == 0 ? 1 : 2;
            int limbMask = ((armsMask & bit) != 0 ? 1 : 0) | ((legsMask & bit) != 0 ? 2 : 0);
            return VerticalHalfTable[owner, limbMask, low ? 1 : 0];
        }

        if (form == LinkForm.Waist)
        {
            int postureState = (low ? 1 : 0) | (airborne ? 2 : 0);
            return owner == 0
                ? WaistUpperTable[armsMask, postureState]
                : WaistLowerTable[legsMask, postureState];
        }

        if (legsMask == 0)
            return WholeNoLegsTable[armsMask, low ? 1 : 0];

        if (airborne || low || legsMask != 3)
        {
            int variant = (legsMask - 1) * 4 + armsMask;
            return WholePoseSheet[variant + (low && !airborne ? 12 : 0)];
        }

        return armsMask == 3 && speed < 0.08f ? IdlePose : WholeWalkByArms[armsMask];
    }

    private static Sprite MakeCell(Texture2D sheet, int col, int row) =>
        Sprite.Create(sheet, new Rect(col * Cell, row * Cell, Cell, Cell),
            new Vector2(0.5f, GroundPivot), PixelsPerUnit, 0, SpriteMeshType.FullRect);

    private Sprite Frame(PoseEntry pose, int frame, LinkHeadAnchorSlot headSlot)
    {
        if (pose.Sheet == AtlasSheet.Poses)
            return poseCells[pose.Strip * Frames + frame];

        bool useHeadless = headSlot != LinkHeadAnchorSlot.None;
        int slotIndex = (int)headSlot;
        int row = useHeadless ? BaseRows + slotIndex / 2 : BaseRows - 1 - (pose.Strip / 2);
        int strip = useHeadless ? slotIndex : pose.Strip;
        int col = (strip & 1) * Frames + frame;
        return cells[row * CellsWide + col];
    }

    private void ResetStep(int index)
    {
        shownFrame[index] = 0;
        stepClock[index] = 0f;
        hasShown[index] = false;
    }

    public void Reset()
    {
        for (int index = 0; index < phase.Length; index++)
        {
            last[index] = default;
            phase[index] = 0f;
            ResetStep(index);
        }
    }

    public void Dispose()
    {
        for (int index = 0; index < cells.Length; index++)
        {
            if (ownsCell[index])
                UnityEngine.Object.Destroy(cells[index]);
        }
        foreach (Sprite pose in poseCells) if (pose) UnityEngine.Object.Destroy(pose);
        foreach (Sprite projectile in limbProjectiles)
        {
            if (projectile != null)
                UnityEngine.Object.Destroy(projectile);
        }
    }
}
