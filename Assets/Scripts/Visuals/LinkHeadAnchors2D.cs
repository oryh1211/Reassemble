using UnityEngine;

// Named headless-strip / head-anchor slots matching Link_Sprite_Atlas paired rows (0..22) plus ProneTorso (23).
internal enum LinkHeadAnchorSlot
{
    None = -1,
    Idle = 0,
    Walk = 1,
    NoLeftArm = 2,
    NoRightArm = 3,
    NoArms = 4,
    Jump = 5,
    LeftHop = 6,
    RightHop = 7,
    Duck = 8,
    Hands = 9,
    LeftHand = 10,
    RightHand = 11,
    TopWalk = 12,
    TopLeftWalk = 13,
    TopRightWalk = 14,
    TopJump = 15,
    LeftCrawl = 16,
    LeftSplitHop = 17,
    LeftDrag = 18,
    TopLeftJump = 19,
    TopRightJump = 20,
    TopDuck = 21,
    LeftDuck = 22,
    ProneTorso = 23
}

internal static class LinkHeadAnchors2D
{
    private static readonly Vector2 ProneCenter = new Vector2(79f, 92f);

    // Head centers in pixels from the top-left of the 112x112 cell, ordered by LinkHeadAnchorSlot (0..22).
    private static readonly Vector2[,] Centers =
    {
        // Idle (Clip 0)
        { new Vector2(56f, 29.2999f), new Vector2(56f, 29.8091f), new Vector2(56f, 30.0199f), new Vector2(56f, 29.8091f), new Vector2(56f, 29.2999f), new Vector2(56f, 28.7908f), new Vector2(56f, 28.58f), new Vector2(56f, 28.7908f) },
        // Walk (Clip 1)
        { new Vector2(58.9f, 27.5399f), new Vector2(58.8999f, 28.22f), new Vector2(58.8999f, 28.8999f), new Vector2(58.8999f, 28.22f), new Vector2(58.8999f, 27.5399f), new Vector2(58.8999f, 28.22f), new Vector2(58.8999f, 28.8999f), new Vector2(58.8999f, 28.22f) },
        // NoLeftArm (Clip 2)
        { new Vector2(62.5f, 25.4399f), new Vector2(62.5f, 25.87f), new Vector2(62.5f, 28.8999f), new Vector2(62.5f, 27.1699f), new Vector2(62.5f, 25.4399f), new Vector2(62.5f, 25.87f), new Vector2(62.5f, 28.8999f), new Vector2(62.5f, 27.1699f) },
        // NoRightArm (Clip 3)
        { new Vector2(62.5f, 25.4399f), new Vector2(62.5f, 25.87f), new Vector2(62.5f, 28.8999f), new Vector2(62.5f, 27.1699f), new Vector2(62.5f, 25.4399f), new Vector2(62.5f, 25.87f), new Vector2(62.5f, 28.8999f), new Vector2(62.5f, 27.1699f) },
        // NoArms (Clip 4)
        { new Vector2(66.1f, 23.34f), new Vector2(66.1f, 23.5199f), new Vector2(66.1f, 28.8999f), new Vector2(66.1f, 26.12f), new Vector2(66.1f, 23.34f), new Vector2(66.1f, 23.5199f), new Vector2(66.1f, 28.8999f), new Vector2(66.1f, 26.12f) },
        // Jump (Clip 5)
        { new Vector2(62f, 29f), new Vector2(62f, 36f), new Vector2(64.1119f, 23.2799f), new Vector2(65.9359f, 18.34f), new Vector2(66.7999f, 16f), new Vector2(65.9359f, 18.34f), new Vector2(64.1119f, 23.2799f), new Vector2(62f, 36f) },
        // LeftHop (Clip 6)
        { new Vector2(60.7f, 29f), new Vector2(60.7f, 37f), new Vector2(62.9f, 22.4f), new Vector2(64.8f, 16.7f), new Vector2(65.7f, 14f), new Vector2(64.8f, 16.7f), new Vector2(62.9f, 22.4f), new Vector2(60.7f, 37f) },
        // RightHop (Clip 7)
        { new Vector2(60.7f, 29f), new Vector2(60.7f, 37f), new Vector2(62.8999f, 22.4f), new Vector2(64.7999f, 16.7f), new Vector2(65.7f, 14f), new Vector2(64.7999f, 16.7f), new Vector2(62.8999f, 22.4f), new Vector2(60.7f, 37f) },
        // Duck (Clip 8)
        { new Vector2(65.9f, 45.54f), new Vector2(65.9f, 46.22f), new Vector2(65.9f, 46.9f), new Vector2(65.9f, 46.22f), new Vector2(65.9f, 45.54f), new Vector2(65.9f, 46.22f), new Vector2(65.9f, 46.9f), new Vector2(65.9f, 46.22f) },
        // Hands (Clip 9)
        { new Vector2(75.5f, 75f), new Vector2(76.3485f, 75f), new Vector2(76.7f, 75f), new Vector2(76.3485f, 75f), new Vector2(75.5f, 75f), new Vector2(74.6514f, 75f), new Vector2(74.2999f, 75f), new Vector2(74.6514f, 75f) },
        // LeftHand (Clip 10)
        { new Vector2(75.5f, 75f), new Vector2(77.3385f, 75f), new Vector2(78.1f, 75f), new Vector2(77.3385f, 75f), new Vector2(75.5f, 75f), new Vector2(73.6615f, 75f), new Vector2(72.9f, 75f), new Vector2(73.6615f, 75f) },
        // RightHand (Clip 11)
        { new Vector2(75.5f, 75f), new Vector2(77.3384f, 75f), new Vector2(78.1f, 75f), new Vector2(77.3384f, 75f), new Vector2(75.5f, 75f), new Vector2(73.6615f, 75f), new Vector2(72.8999f, 75f), new Vector2(73.6615f, 75f) },
        // TopWalk (Clip 12)
        { new Vector2(61f, 59f), new Vector2(61.8485f, 59f), new Vector2(62.2f, 59f), new Vector2(61.8485f, 59f), new Vector2(61f, 59f), new Vector2(60.1514f, 59f), new Vector2(59.8f, 59f), new Vector2(60.1514f, 59f) },
        // TopLeftWalk (Clip 13)
        { new Vector2(61f, 59f), new Vector2(62.8384f, 59f), new Vector2(63.6f, 59f), new Vector2(62.8384f, 59f), new Vector2(61f, 59f), new Vector2(59.1615f, 59f), new Vector2(58.3999f, 59f), new Vector2(59.1615f, 59f) },
        // TopRightWalk (Clip 14)
        { new Vector2(61f, 59f), new Vector2(62.8385f, 59f), new Vector2(63.6f, 59f), new Vector2(62.8385f, 59f), new Vector2(61f, 59f), new Vector2(59.1615f, 59f), new Vector2(58.4f, 59f), new Vector2(59.1615f, 59f) },
        // TopJump (Clip 15)
        { new Vector2(61f, 59f), new Vector2(61.8485f, 59f), new Vector2(62.2f, 52.84f), new Vector2(61.8485f, 47.52f), new Vector2(61f, 45f), new Vector2(60.1514f, 47.52f), new Vector2(59.7999f, 52.84f), new Vector2(60.1514f, 59f) },
        // LeftCrawl (Clip 20)
        { new Vector2(71.2f, 68.1f), new Vector2(72.2607f, 68.1f), new Vector2(72.7f, 68.1f), new Vector2(72.2607f, 68.1f), new Vector2(71.2f, 68.1f), new Vector2(70.1393f, 68.1f), new Vector2(69.7f, 68.1f), new Vector2(70.1393f, 68.1f) },
        // LeftSplitHop (Clip 22)
        { new Vector2(71.2f, 60.5f), new Vector2(72.2606f, 64.5f), new Vector2(72.7f, 54.78f), new Vector2(72.2606f, 49.84f), new Vector2(71.2f, 47.5f), new Vector2(70.1393f, 49.84f), new Vector2(69.7f, 54.78f), new Vector2(70.1393f, 64.5f) },
        // LeftDrag (Clip 24)
        { new Vector2(71.2f, 68.1f), new Vector2(72.2607f, 68.1f), new Vector2(72.7f, 68.1f), new Vector2(72.2607f, 68.1f), new Vector2(71.2f, 68.1f), new Vector2(70.1393f, 68.1f), new Vector2(69.7f, 68.1f), new Vector2(70.1393f, 68.1f) },
        // TopLeftJump (Clip 36)
        { new Vector2(61f, 59f), new Vector2(62.8384f, 59f), new Vector2(63.6f, 52.84f), new Vector2(62.8384f, 47.52f), new Vector2(61f, 45f), new Vector2(59.1615f, 47.52f), new Vector2(58.3999f, 52.84f), new Vector2(59.1615f, 59f) },
        // TopRightJump (Clip 37)
        { new Vector2(61f, 59f), new Vector2(62.8385f, 59f), new Vector2(63.6f, 52.84f), new Vector2(62.8385f, 47.52f), new Vector2(61f, 45f), new Vector2(59.1615f, 47.52f), new Vector2(58.4f, 52.84f), new Vector2(59.1615f, 59f) },
        // TopDuck (Clip 38)
        { new Vector2(61f, 70.44f), new Vector2(61.8485f, 70.44f), new Vector2(62.2f, 70.44f), new Vector2(61.8485f, 70.44f), new Vector2(61f, 70.44f), new Vector2(60.1514f, 70.44f), new Vector2(59.7999f, 70.44f), new Vector2(60.1514f, 70.44f) },
        // LeftDuck (Clip 40)
        { new Vector2(71.2f, 77.174f), new Vector2(72.2607f, 77.174f), new Vector2(72.7f, 77.174f), new Vector2(72.2607f, 77.174f), new Vector2(71.2f, 77.174f), new Vector2(70.1393f, 77.174f), new Vector2(69.7f, 77.174f), new Vector2(70.1393f, 77.174f) },
    };

    public static Vector2 Center(LinkHeadAnchorSlot slot, int frame) =>
        slot == LinkHeadAnchorSlot.ProneTorso ? ProneCenter : Centers[(int)slot, frame];
}
