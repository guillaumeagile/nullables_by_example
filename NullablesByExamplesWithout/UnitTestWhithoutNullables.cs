using System;
using System.Collections.Generic;
using Ardalis.GuardClauses;

namespace NullablesByExamplesWithout;

// With <Nullable>disable</Nullable> (or absent) in the .csproj the compiler
// gives you NO warnings about null. Everything compiles silently — but
// NullReferenceException still throws at runtime exactly the same way.

public class UnitTestWhithoutNullables
{
    // ── 1. No difference between string and string? ───────────────────────────
    //  When nullable analysis is off, '?' is silently ignored.
    //  Both declarations accept null with zero warnings.

    [Fact]
    public void Without_Nullables_NoWarningOnNullAssignment()
    {
        string  withoutQuestionMark = null;   // no warning
        string? withQuestionMark    = null;   //  warning either — '?' is meaningless here

        Assert.Null(withoutQuestionMark);
        Assert.Null(withQuestionMark);
    }

    // ── 2. Null dereference compiles silently — crashes at runtime ────────────

    [Fact]
    public void Without_Nullables_NullDereference_ThrowsAtRuntime()
    {
        string name = null;

        // The compiler does NOT warn about this dereference (CS8602 is suppressed).
        // It will still throw NullReferenceException at runtime.
        Assert.Throws<NullReferenceException>(() => _ = name.Length);
    }

    // ── 3. You must guard against null yourself — no compiler safety net ──────

    [Fact]
    public void Without_Nullables_ManualNullGuard_Required()
    {
        string name = null; // could come from a DB, user input, etc.
        int length = 0;

        // Without a guard: name.Length would crash.
        // With nullable analysis disabled you get no hint that this guard is needed.
        if (name != null)
        {
            length = name.Length;
        }

        Assert.Equal(0, length);
    }

    // ── 4. ?., ?? and ??= still work at runtime ───────────────────────────────
    //  These are runtime operators — they do NOT require nullable analysis.
    //  The difference: without analysis the compiler never tells you when you need them.

    [Fact]
    public void Without_Nullables_NullConditional_StillWorks()
    {
        string name = null;

        int? length = name?.Length; // safe — returns null instead of throwing

        Assert.Null(length);
    }

    [Fact]
    public void Without_Nullables_NullCoalescing_StillWorks()
    {
        string name = null;

        string display = name ?? "Anonymous";

        Assert.Equal("Anonymous", display);
    }

    [Fact]
    public void Without_Nullables_NullCoalescingAssignment_StillWorks()
    {
        string name = null;

        name ??= "Default";

        Assert.Equal("Default", name);
    }

    // ── 5. Return types give you no indication a null is possible ─────────────
    //  Compare with the nullable-enabled project where string? is a clear signal.

    private string FindUser(int id)
    {
        if (id == 1) return "Alice";
        return null; // no warning — caller has no idea this can return null
    }

    [Fact]
    public void Without_Nullables_NullReturn_NoWarning_CrashesOnUse()
    {
        string user = FindUser(99); // looks safe, but is null

        // No compiler warning. This crashes at runtime:
        Assert.Throws<NullReferenceException>(() => _ = user.Length);
    }

    [Fact]
    public void Without_Nullables_NullReturn_ManualGuard()
    {
        string user = FindUser(99);

        string display = user ?? "Unknown"; // you must remember to do this yourself

        Assert.Equal("Unknown", display);
    }

    [Fact]
    public void Without_Nullables_NullReturn_SafeWithGuard()
    {
        string user = FindUser(99);

        string display = DisplayUser (  user); // you must remember to do this yourself


    }

    private string DisplayUser(string a)
    {
      //  Guard.Against.Null(a, nameof(a));
      return "hello " + a.ToUpper();
    }
}
