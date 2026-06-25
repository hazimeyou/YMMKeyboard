using System.Windows.Input;

namespace YMMKeyboardPlugin.Actions;

public static class ShortcutExecutionPlanner
{
    public const int SequenceDelayMilliseconds = 40;

    public static IReadOnlyList<ShortcutInputStep> BuildTapPlan(ShortcutKeyStroke stroke)
    {
        var steps = new List<ShortcutInputStep>();
        foreach (var modifier in GetModifierVirtualKeys(stroke.Modifiers))
            steps.Add(ShortcutInputStep.KeyDown(modifier, ModifierKeys.None));

        steps.Add(ShortcutInputStep.KeyDown(stroke.VirtualKey, stroke.Modifiers));
        steps.Add(ShortcutInputStep.KeyUp(stroke.VirtualKey, stroke.Modifiers));

        foreach (var modifier in GetModifierVirtualKeys(stroke.Modifiers).Reverse())
            steps.Add(ShortcutInputStep.KeyUp(modifier, ModifierKeys.None));

        return steps;
    }

    public static IReadOnlyList<ShortcutInputStep> BuildKeyDownPlan(ShortcutKeyStroke stroke)
    {
        var steps = new List<ShortcutInputStep>();
        foreach (var modifier in GetModifierVirtualKeys(stroke.Modifiers))
            steps.Add(ShortcutInputStep.KeyDown(modifier, ModifierKeys.None));

        steps.Add(ShortcutInputStep.KeyDown(stroke.VirtualKey, stroke.Modifiers));
        return steps;
    }

    public static IReadOnlyList<ShortcutInputStep> BuildKeyUpPlan(ShortcutKeyStroke stroke)
    {
        var steps = new List<ShortcutInputStep>();
        steps.Add(ShortcutInputStep.KeyUp(stroke.VirtualKey, stroke.Modifiers));

        foreach (var modifier in GetModifierVirtualKeys(stroke.Modifiers).Reverse())
            steps.Add(ShortcutInputStep.KeyUp(modifier, ModifierKeys.None));

        return steps;
    }

    public static IReadOnlyList<ShortcutInputStep> BuildSequencePlan(IEnumerable<ShortcutKeyStroke> gestures)
    {
        var steps = new List<ShortcutInputStep>();
        var list = gestures.Where(gesture => gesture.VirtualKey != 0).ToList();
        for (var index = 0; index < list.Count; index++)
        {
            steps.AddRange(BuildTapPlan(list[index]));
            if (index < list.Count - 1)
                steps.Add(ShortcutInputStep.Delay(SequenceDelayMilliseconds));
        }

        return steps;
    }

    private static IEnumerable<ushort> GetModifierVirtualKeys(ModifierKeys modifiers)
    {
        if (modifiers.HasFlag(ModifierKeys.Control))
            yield return 0x11;
        if (modifiers.HasFlag(ModifierKeys.Shift))
            yield return 0x10;
        if (modifiers.HasFlag(ModifierKeys.Alt))
            yield return 0x12;
        if (modifiers.HasFlag(ModifierKeys.Windows))
            yield return 0x5B;
    }
}
