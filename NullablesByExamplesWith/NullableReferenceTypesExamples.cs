using Ardalis.GuardClauses;
using AwesomeAssertions;

namespace NullablesByExampleTestsWith;
// These helpers break the compiler's flow analysis so examples remain realistic,
// just like values arriving from a database or an API at runtime.
internal static class SomeClass
{
    public static string? Str(string? value) => value;
    public static int?    Int(int? value)    => value;
}



public class NullableReferenceTypesExamples
{
    // ── 1. Declaring nullable vs non-nullable reference types ─────────────────

    [Fact]
    public void NonNullable_CannotHoldNull()
    {
        // Without '?' the compiler emits CS8600 when you assign null.
        // This is a warning, not an error — the code still compiles and runs.
        string nonNullable = "hello";    // ✓  no warning
#pragma warning disable CS8600
        string alsoBad = null;           // ⚠ CS8600 — Converting null literal to non-nullable type
#pragma warning restore CS8600

        nonNullable.Should().NotBeNull();
        alsoBad.Should().BeNull();       // it holds null at runtime regardless
    }


    // ── 2. Assigning and reassigning ─────────────────────────────────────────

    [Fact]
    public void Nullable_CanBothHoldValueAndBeNull()
    {
        string? name = null;
        name.Should().BeNull();

        name = "Alice";
        name.Should().Be("Alice");

        name = null;
        name.Should().BeNull();
    }

    // ── 3. Null-conditional operator ?. ───────────────────────────────────────
    //  Safe member access — returns null instead of throwing NullReferenceException

    [Fact]
    public void NullConditional_WhenNull_ReturnsNull()
    {
        string? name = SomeClass.Str(null);

        // name.Length here would throw NullReferenceException.
        // name?.Length short-circuits and returns null safely instead.
        int? length = name?.Length;

        length.Should().BeNull();
    }

    [Fact]
    public void NullConditional_WhenNotNull_ReturnsValue()
    {
        string? name = SomeClass.Str("Alice");

        int? length = name?.Length;

        length.Should().Be(5);

        name = null;
        length = name?.Length;
        length.Should().BeNull();
    }

    [Fact]
    public void NullConditional_ChainedCalls_WhenNull()
    {
        string? name = SomeClass.Str(null);

        // Each ?. short-circuits — the whole chain returns null
        string? upper = name?.ToUpper()?.Trim();

        upper.Should().BeNull();
    }

    [Fact]
    public void NullConditional_ChainedCalls_WhenNotNull()
    {
        string? name = SomeClass.Str("  alice  ");

        string? upper = name?.ToUpper()?.Trim();

        upper.Should().Be("ALICE");
    }

    // ── 4. Null-coalescing operator ?? ────────────────────────────────────────
    //  Returns the left side when non-null, otherwise the right-side fallback

    [Fact]
    public void NullCoalescing_WhenNull_UsesFallback()
    {
        string? name = SomeClass.Str(null);

        string display = name ?? "Anonymous";

        display.Should().Be("Anonymous");
    }

    [Fact]
    public void NullCoalescing_WhenNotNull_UsesValue()
    {
        string? name = SomeClass.Str("Bob");

        string display = name ?? "Anonymous";

        display.Should().Be("Bob");
    }

    // ── 5. Null-coalescing assignment ??= ─────────────────────────────────────
    //  Assigns only when the variable is currently null

    [Fact]
    public void NullCoalescingAssignment_WhenNull_Assigns()
    {
        string? name = SomeClass.Str(null);

        name ??= "Default";

        name.Should().Be("Default");
    }

    [Fact]
    public void NullCoalescingAssignment_WhenNotNull_Skips()
    {
        string? name = SomeClass.Str("Bob");

        // The compiler hints: '??' left operand is never null — it's right!
        // After ??= there is no assignment because name already has a value.
        name ??= "Default";

        name.Should().Be("Bob");
    }

    // ── 6. Null-forgiving operator ! ──────────────────────────────────────────
    //  Tells the compiler "trust me, this is not null" — suppresses the warning.
    //  Does NOT prevent a runtime NullReferenceException if you are wrong!

    [Fact]
    public void NullForgiving_WhenNotNull_WorksFine()
    {
        string? name = SomeClass.Str("Alice");

        // Without '!' the compiler warns (CS8602) about possible null dereference.
        // With '!' we assert: "trust me, this is not null right now".
        int length = name!.Length;

        length.Should().Be(5);
    }

    [Fact]
    public void NullForgiving_WhenNull_ThrowsAtRuntime()
    {
        string? name = SomeClass.Str(null);

        // '!' only silences the compiler — it does NOT protect at runtime.
        Action act = () => _ = name!.Length;

        act.Should().Throw<NullReferenceException>();
    }

    // ── 7. Null checks — compiler flow analysis ───────────────────────────────
    //  After an explicit null check the compiler narrows the type automatically

    [Fact]
    public void NullCheck_IsNull_AssignsInsideBranch()
    {
        string? name = SomeClass.Str(null);

        if (name is null)
        {
            name = "Fallback";
        }

        // Past this point the compiler knows name cannot be null
        name.Length.Should().Be(8);
    }

    [Fact]
    public void NullCheck_IsNotNull_SafeAccessInsideBranch()
    {
        string? name = SomeClass.Str("Carol");
        int length = 0;

        if (name is not null)
        {
            // Compiler narrows the type to non-nullable string inside this block
            length = name.Length; // <--  try to add !
        }

        length.Should().Be(5);
    }

    // ── 8. Value types and Nullable<T>  (int?, bool?, DateTime?, …) ──────────
    //  Value types cannot hold null — Nullable<T> (written as T?) wraps them

    [Fact]
    public void NullableValueType_WhenNull_HasValueIsFalse()
    {
        int? score = SomeClass.Int(null);

        score.HasValue.Should().BeFalse();
    }

    [Fact]
    public void NullableValueType_WhenSet_HasValueAndValue()
    {
        int? score = SomeClass.Int(42);

        score.HasValue.Should().BeTrue();
     //   score.Value.Should().Be(42);
    }

    [Fact]
    public void NullableValueType_GetValueOrDefault_WhenNull()
    {
        int? score = SomeClass.Int(null);

        score.GetValueOrDefault().Should().Be(0);       // returns the type default
        score.GetValueOrDefault(100).Should().Be(100);  // returns the explicit fallback
    }



    // ── 9. Combining ?. and ?? for clean one-liners ───────────────────────────

    [Fact]
    public void NullConditional_CombinedWithNullCoalescing_WhenNull()
    {
        string? name = SomeClass.Str(null);

        int length = name?.Length ?? 0;

        length.Should().Be(0);
    }

    [Fact]
    public void NullConditional_CombinedWithNullCoalescing_WhenNotNull()
    {
        string? name = SomeClass.Str("Dave");

        int length = name?.Length ?? 0;

        length.Should().Be(4);
    }

    // ── 10. Nullable return types ─────────────────────────────────────────────

    private string? FindUser(int id)
    {
        if (id == 1) return "Alice";
        return null;
    }

    [Fact]
    public void NullableReturnType_CanReturnNull()
    {
        FindUser(1).Should().Be("Alice");
        FindUser(2).Should().BeNull();
    }


    [Fact]
    public void NullableReturnType_SafeUsage_WithNullCheck()
    {
        string? user = FindUser(99);

        if (user is not null)
        {
            // Compiler knows user is non-nullable inside this block
            user.Length.Should().BeGreaterThan(0);
        }

        user.Should().BeNull();
    }


    // ── 11. Good practices ─────────────────────────────────────────────
    // if we want to pass explicitely non nullable values, the use Guards !
    [Fact]
    public void TestIt()
    {
        SomeTools.GetLength("hey").Should().Be(3);

   // SomeTools.GetLength(null); //exception is what will happen IF NULLABLE IS DISABLED
        // because we never want it to happen
        // with nullable, potential exception is turned into a compilation error

        // so , it's the responsibility of the caller to NOT pass null

        SomeTools.validateEmail("myemail@toto.co").Should().BeTrue();
        SomeTools.validateEmail(null).Should().BeFalse();

    }
}


file static class SomeTools
{
    public static int GetLength(string a)
    {
        Guard.Against.Null(a, nameof(a));
        return a.Length;
    }

    public static bool validateEmail(string? a)
    {
        if (a is null)
            return false;

        var lookAtMe = a;
        return lookAtMe.Length > 3;
    }
}
