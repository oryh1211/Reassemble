using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

internal readonly struct LinkControl
{
    public readonly float Horizontal;
    public readonly bool Jump;
    public readonly bool Crouch;

    public LinkControl(float horizontal, bool jump, bool crouch)
    {
        Horizontal = horizontal;
        Jump = jump;
        Crouch = crouch;
    }

    public LinkControl(bool left, bool right, bool jump, bool crouch)
        : this((right ? 1f : 0f) - (left ? 1f : 0f), jump, crouch)
    {
    }

    public LinkControl WithJump(bool jump) => new LinkControl(Horizontal, jump, Crouch);
}

internal struct LinkInputFrame
{
    public LinkControl Wasd;
    public LinkControl Arrows;
    public LinkForm FormPressed;
    public bool Reset;
    public bool Interact;
    public bool Overview;
    public bool Throw;
    public bool Reel;
    public int Selection;
    public int Wheel;
    public Vector2 Pointer;
}

internal struct LinkMenuInputFrame
{
    public bool Escape;
    public bool AnyKey;
    public bool Confirm;
    public bool Click;
    public bool ReelHeld;
    public bool Reset;
    public int PageDelta;
    public int MoveX;
    public int MoveY;
    public Vector2 Pointer;
}

internal interface ILinkInputSource
{
    LinkInputFrame ReadPlay();
    LinkMenuInputFrame ReadMenu();
}

internal sealed class LinkHardwareInputSource : ILinkInputSource
{
    public LinkInputFrame ReadPlay() => LinkInput2D.Read();
    public LinkMenuInputFrame ReadMenu() => LinkInput2D.ReadMenu();
}

internal static class LinkInput2D
{
    private static int WheelStep(float delta) => delta < 0 ? 1 : delta > 0 ? -1 : 0;

    internal static LinkPart Cycle(LinkPart part, int step) =>
        (LinkPart)(((int)part + step + LinkTethers2D.Count) % LinkTethers2D.Count);

    public static LinkInputFrame Read()
    {
        LinkInputFrame frame = new LinkInputFrame { Selection = -1, Pointer = -Vector2.one };
#if ENABLE_INPUT_SYSTEM
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keys != null)
        {
            frame.Wasd = new LinkControl(keys.aKey.isPressed, keys.dKey.isPressed,
                keys.wKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame, keys.sKey.isPressed);
            frame.Arrows = new LinkControl(keys.leftArrowKey.isPressed, keys.rightArrowKey.isPressed,
                keys.upArrowKey.wasPressedThisFrame, keys.downArrowKey.isPressed);

            if (keys.eKey.wasPressedThisFrame) frame.FormPressed = LinkForm.Waist;
            else if (keys.qKey.wasPressedThisFrame) frame.FormPressed = LinkForm.Vertical;
            frame.Overview = keys.tabKey.isPressed;
            frame.Reset = keys.rKey.wasPressedThisFrame;
            frame.Interact = keys.fKey.wasPressedThisFrame;
            if (keys.digit1Key.wasPressedThisFrame) frame.Selection = 0;
            if (keys.digit2Key.wasPressedThisFrame) frame.Selection = 1;
            if (keys.digit3Key.wasPressedThisFrame) frame.Selection = 2;
            if (keys.digit4Key.wasPressedThisFrame) frame.Selection = 3;
            if (keys.digit5Key.wasPressedThisFrame) frame.Selection = 4;
        }
        if (mouse != null)
        {
            frame.Throw = mouse.leftButton.wasPressedThisFrame;
            frame.Reel = mouse.rightButton.isPressed;
            frame.Wheel = WheelStep(mouse.scroll.ReadValue().y);
            frame.Pointer = mouse.position.ReadValue();
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        frame.Wasd = new LinkControl(Input.GetKey(KeyCode.A), Input.GetKey(KeyCode.D),
            Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space), Input.GetKey(KeyCode.S));
        frame.Arrows = new LinkControl(Input.GetKey(KeyCode.LeftArrow), Input.GetKey(KeyCode.RightArrow),
            Input.GetKeyDown(KeyCode.UpArrow), Input.GetKey(KeyCode.DownArrow));

        if (Input.GetKeyDown(KeyCode.E)) frame.FormPressed = LinkForm.Waist;
        else if (Input.GetKeyDown(KeyCode.Q)) frame.FormPressed = LinkForm.Vertical;
        frame.Overview = Input.GetKey(KeyCode.Tab);
        frame.Reset = Input.GetKeyDown(KeyCode.R);
        frame.Interact = Input.GetKeyDown(KeyCode.F);
        if (Input.GetKeyDown(KeyCode.Alpha1)) frame.Selection = 0;
        if (Input.GetKeyDown(KeyCode.Alpha2)) frame.Selection = 1;
        if (Input.GetKeyDown(KeyCode.Alpha3)) frame.Selection = 2;
        if (Input.GetKeyDown(KeyCode.Alpha4)) frame.Selection = 3;
        if (Input.GetKeyDown(KeyCode.Alpha5)) frame.Selection = 4;
        frame.Throw = Input.GetMouseButtonDown(0);
        frame.Reel = Input.GetMouseButton(1);
        frame.Wheel = WheelStep(Input.mouseScrollDelta.y);
        frame.Pointer = Input.mousePosition;
#endif
        return frame;
    }

    public static LinkMenuInputFrame ReadMenu()
    {
        LinkMenuInputFrame frame = new LinkMenuInputFrame { Pointer = -Vector2.one };
#if ENABLE_INPUT_SYSTEM
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keys != null)
        {
            frame.Escape = keys.escapeKey.wasPressedThisFrame;
            frame.AnyKey = keys.anyKey.wasPressedThisFrame && !keys.escapeKey.wasPressedThisFrame;
            frame.Confirm = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;
            frame.Reset = keys.rKey.wasPressedThisFrame;
            if (keys.pageUpKey.wasPressedThisFrame) frame.PageDelta = -1;
            else if (keys.pageDownKey.wasPressedThisFrame) frame.PageDelta = 1;
            frame.MoveX = (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame ? 1 : 0)
                        - (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame ? 1 : 0);
            frame.MoveY = (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame ? 1 : 0)
                        - (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame ? 1 : 0);
        }
        if (mouse != null)
        {
            frame.Click = mouse.leftButton.wasPressedThisFrame;
            frame.AnyKey |= mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            frame.ReelHeld = mouse.rightButton.isPressed;
            frame.Pointer = mouse.position.ReadValue();
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        frame.Escape = Input.GetKeyDown(KeyCode.Escape);
        frame.AnyKey = Input.anyKeyDown && !Input.GetKeyDown(KeyCode.Escape);
        frame.Confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
        frame.Reset = Input.GetKeyDown(KeyCode.R);
        if (Input.GetKeyDown(KeyCode.PageUp)) frame.PageDelta = -1;
        else if (Input.GetKeyDown(KeyCode.PageDown)) frame.PageDelta = 1;
        frame.MoveX = (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) ? 1 : 0)
                    - (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) ? 1 : 0);
        frame.MoveY = (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) ? 1 : 0)
                    - (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ? 1 : 0);
        frame.Click = Input.GetMouseButtonDown(0);
        frame.ReelHeld = Input.GetMouseButton(1);
        frame.Pointer = Input.mousePosition;
#endif
        return frame;
    }
}
