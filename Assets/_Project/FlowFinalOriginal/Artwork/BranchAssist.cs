namespace FlowFinalOriginal
{
using UnityEngine;
using UnityEngine.InputSystem;

// A single operator tap finishes one visible choice. This clock never enters
// the tracker, its pose fit, the lower-film pointer or the gaze statistics.
internal sealed class BranchAssist
{
    // Opt in for this launch only. Q is visible even in a normal exhibition
    // for Ctrl+Shift+Q, so the artwork must also guard its own input.
    internal static readonly bool Enabled=System.Array.Exists(System.Environment.GetCommandLineArgs(),
        arg=>string.Equals(arg,"-branchkeys",System.StringComparison.OrdinalIgnoreCase));

    static readonly Key[] Board = { Key.Q,Key.W,Key.E, Key.A,Key.S,Key.D, Key.Z,Key.X,Key.C };
    // Artwork slots in reading order, not flow.json indices or sculpture IDs.
    static readonly int[] Market = { 0,1,3, 4,2,5, 13,6,7 };
    static readonly int[] Camp = { 0,1,2, 3,4,5, -1,-1,6 };
    static readonly Key[] Compass = { Key.D,Key.C,Key.X,Key.Z,Key.A,Key.Q,Key.W,Key.E };

    internal static bool AllowInPlayer(Key key)
    {
        if (!Enabled || !(key is Key.Enter or Key.NumpadEnter or Key.Backspace ||
            System.Array.IndexOf(Board,key)>=0)) return false;
        var visit=FlowRehearsal.Current;
        return visit!=null && (visit.CanAssist(false) || visit.CanAssist(true));
    }

    internal static Key ReadKey(bool camp)
    {
        if (!Enabled) return Key.None;
        var keys=Keyboard.current;
        if (keys==null || !Application.isFocused || ADHD.Flow.LowerScreen.MemoOpen ||
            ADHD.Ops.ExhibitInputGuard.RHoldProgress>0 || ADHD.Ops.ExhibitInputGuard.QuitHoldProgress>0 ||
            FlowRehearsal.Current?.CanAssist(camp)!=true) return Key.Backspace;
        return Press(keys);
    }

    internal static Key Press(Keyboard keys)
    {
        if ((keys.ctrlKey.isPressed && keys.shiftKey.isPressed && keys.qKey.isPressed) ||
            keys.backspaceKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame ||
            keys.rightArrowKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame ||
            keys.rKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame ||
            keys.backquoteKey.wasPressedThisFrame || keys.digit1Key.wasPressedThisFrame ||
            keys.digit2Key.wasPressedThisFrame || keys.digit3Key.wasPressedThisFrame ||
            keys.numpad1Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame ||
            keys.numpad3Key.wasPressedThisFrame) return Key.Backspace;
        if (keys.ctrlKey.isPressed || keys.altKey.isPressed || keys.shiftKey.isPressed ||
            keys.leftMetaKey.isPressed || keys.rightMetaKey.isPressed) return Key.None;
        Key pressed=keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame
            ? Key.Enter : Key.None;
        foreach (var key in Board)
        {
            if (!keys[key].wasPressedThisFrame) continue;
            if (pressed!=Key.None) return Key.None;
            pressed=key;
        }
        return pressed;
    }

    internal static int Main(Key key,bool camp,int current)
    {
        if (key==Key.Enter) return current;
        int slot=System.Array.IndexOf(Board,key);
        return slot<0 ? -1 : (camp ? Camp : Market)[slot];
    }

    // PlaceAroundHub rotates the family to avoid the previous fixation.
    // Use the resting anchors, in normalized wall coordinates, for the whole visit.
    internal static Key Direction(Vector2 center)
    {
        Vector2 offset=center-ThoughtFringe.Hub;
        int octant=Mathf.FloorToInt(Mathf.Atan2(offset.y,offset.x)*(4/Mathf.PI)+.5f);
        return Compass[(octant+8)%8];
    }

    internal int Target { get; private set; } = -1;
    internal bool Active => Target>=0;
    internal float Held { get; private set; }
    float last;

    internal void Clear()
    {
        Target=-1;
        Held=0;
    }

    internal void Start(int target,int current,float progress,float now,bool camp,bool tail)
    {
        if (Target==target) return;
        Target=target;
        Held=current==target ? Mathf.Max(0,progress) : 0;
        last=now;
        FlowRehearsal.Current?.ResetMain();
        Debug.Log($"[FlowAssist] {(camp ? "camp" : "mart")} {(tail ? "tail" : "main")} index={target} from={Held:F2}");
    }

    internal bool Advance(float now,float seconds)
    {
        Held=Mathf.Min(seconds,Held+Mathf.Clamp(now-last,0,.1f));
        last=now;
        return Held>=seconds;
    }
}
}
