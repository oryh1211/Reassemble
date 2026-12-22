#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

internal static class LinkHeadCheck
{
    private static bool MatchesVariant(Sprite sprite, int thrown, int pose)
    {
        int row = (pose == 2 ? 8 : 20) + (3 - thrown);
        return sprite.rect.y == (20 - row % 21) * 112 &&
            (int)sprite.rect.x / 896 == row / 21;
    }

    [MenuItem("Tools/Link/Check Head Size", true)]
    static bool Available() => Application.isPlaying;

    [MenuItem("Tools/Link/Check Head Size")]
    public static void Run()
    {
        var root = new GameObject("Temporary head check").transform;
        LinkPrototypeView2D view = null;
        try
        {
            var floor = new GameObject("Check floor");
            floor.transform.SetParent(root, false);
            floor.transform.position = new Vector3(100, 99.5f, 0);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(8, 1);
            var atlas = Resources.Load<Texture2D>("Link_Sprite_Atlas");
            view = new LinkPrototypeView2D(root, atlas);
            var bodies = new LinkBody2D(root, new Vector2(100,100), ~0, view.Surface);
            var ropes = new LinkTethers2D(bodies, root, view.Surface);
            var movement = new LinkMovement2D(bodies, ropes);
            var head = root.Find("HEAD").GetComponent<SpriteRenderer>();
            var original = head.sprite;
            var torso = root.Find("Sprite atlas body 1").GetComponent<SpriteRenderer>();
            var poses = Resources.Load<Texture2D>("Link_Poses");
            Physics2D.SyncTransforms();
            if (!atlas || !poses || !bodies.IsGrounded(0))
                throw new System.Exception("Head check setup failed");
            int checks = 0;
            for (int mask = 0; mask < 4; ++mask)
            {
                bodies.Reset();
                ropes.Reset();
                if ((mask & 1) != 0) ropes.Throw(LinkPart.LeftArm, Vector2.left, 16.5f, 9);
                if ((mask & 2) != 0) ropes.Throw(LinkPart.RightArm, Vector2.right, 16.5f, 9);
                if (ropes.IsOut(LinkPart.LeftArm) != ((mask & 1) != 0) ||
                    ropes.IsOut(LinkPart.RightArm) != ((mask & 2) != 0))
                    throw new System.Exception("Arm throw blocked");
                for (int pose = 0; pose < 4; ++pose)
                {
                    movement.ApplyPosture(0, pose == 3);
                    bodies.Body(0).linearVelocity = new Vector2(pose == 1 ? 5 : 0, pose == 2 ? 7 : 0);
                    view.Render(bodies, ropes, movement, LinkPart.LeftArm, Vector2.zero,
                        Vector2.right, false, 1.35f, 3.8f);
                    Vector2 size = head.bounds.size;
                    if (head.sprite != original || original.texture != poses || !head.enabled || head.color != LinkPrototypeView2D.Ink ||
                        (size - Vector2.one * 0.30f).magnitude > 0.0001f ||
                        !torso.enabled || !torso.sprite ||
                        torso.sprite.texture != (pose >= 2 ? poses : atlas) ||
                        (pose >= 2 && !MatchesVariant(torso.sprite, mask, pose)))
                        throw new System.Exception($"Head check failed mask={mask} pose={pose} size={size}");
                    checks++;
                }
            }
            Debug.Log($"Link head PASS {checks}/16");
        }
        finally
        {
            root.gameObject.SetActive(false);
            view?.Dispose();
            Object.Destroy(root.gameObject);
        }
    }
}
#endif
