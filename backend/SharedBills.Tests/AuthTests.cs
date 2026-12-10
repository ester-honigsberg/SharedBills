using SharedBills.Api.Services.Auth;
using Xunit;

namespace SharedBills.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_AcceptsCorrectPassword_AndRejectsWrongOne()
    {
        var hash = PasswordHasher.Hash("סיסמה-1234");

        Assert.True(PasswordHasher.Verify("סיסמה-1234", hash));
        Assert.False(PasswordHasher.Verify("סיסמה-12345", hash));
        Assert.False(PasswordHasher.Verify("", hash));
    }

    [Fact]
    public void Hash_DoesNotContainThePassword_AndUsesRandomSalt()
    {
        var a = PasswordHasher.Hash("secret-pass");
        var b = PasswordHasher.Hash("secret-pass");

        Assert.DoesNotContain("secret-pass", a);
        Assert.NotEqual(a, b);
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain-text")]
    [InlineData("pbkdf2-sha256$0$AAAA$AAAA")]
    [InlineData("pbkdf2-sha256$1000$!!!$!!!")]
    public void Verify_ReturnsFalse_ForMalformedStoredValue(string stored)
    {
        Assert.False(PasswordHasher.Verify("whatever", stored));
    }
}

public class AuthStateTests
{
    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static (AuthState State, FakeTime Time) Create(int sessionHours = 1)
    {
        var time = new FakeTime();
        return (new AuthState(time, TimeSpan.FromHours(sessionHours)), time);
    }

    [Fact]
    public void Session_IsValidUntilItExpires_AndUsageExtendsIt()
    {
        var (state, time) = Create(sessionHours: 1);
        var token = state.CreateSession();

        Assert.True(state.IsValid(token));

        time.Now += TimeSpan.FromMinutes(50);
        Assert.True(state.IsValid(token)); // נוצל, ולכן הוארך

        time.Now += TimeSpan.FromMinutes(50);
        Assert.True(state.IsValid(token));

        time.Now += TimeSpan.FromMinutes(61);
        Assert.False(state.IsValid(token));
    }

    [Fact]
    public void Session_UnknownEmptyOrRevokedTokens_AreRejected()
    {
        var (state, _) = Create();
        var token = state.CreateSession();

        Assert.False(state.IsValid(null));
        Assert.False(state.IsValid(""));
        Assert.False(state.IsValid("not-a-token"));

        state.Revoke(token);
        Assert.False(state.IsValid(token));
    }

    [Fact]
    public void RevokeAll_LogsEveryoneOut()
    {
        var (state, _) = Create();
        var a = state.CreateSession();
        var b = state.CreateSession();

        state.RevokeAll();

        Assert.False(state.IsValid(a));
        Assert.False(state.IsValid(b));
    }

    [Fact]
    public void Lockout_StartsAfterMaxFailures_AndEndsWithTime()
    {
        var (state, time) = Create();

        for (var i = 0; i < AuthState.MaxFailures - 1; i++)
        {
            state.RegisterFailure();
            Assert.Null(state.LockedFor());
        }

        state.RegisterFailure();
        Assert.NotNull(state.LockedFor());

        time.Now += TimeSpan.FromSeconds(31);
        Assert.Null(state.LockedFor());
    }

    [Fact]
    public void Lockout_GrowsWithMoreFailures_AndSuccessResetsIt()
    {
        var (state, _) = Create();

        for (var i = 0; i < AuthState.MaxFailures; i++) state.RegisterFailure();
        var first = state.LockedFor()!.Value;

        state.RegisterFailure();
        var second = state.LockedFor()!.Value;
        Assert.True(second > first);

        state.RegisterSuccess();
        Assert.Null(state.LockedFor());
    }

    [Fact]
    public void ResetCode_WorksOnce()
    {
        var (state, _) = Create();
        var code = state.IssueResetCode()!;

        Assert.Equal(6, code.Length);
        Assert.True(state.TryConsumeResetCode(code));
        Assert.False(state.TryConsumeResetCode(code));
    }

    [Fact]
    public void ResetCode_ExpiresAfterLifetime()
    {
        var (state, time) = Create();
        var code = state.IssueResetCode()!;

        time.Now += AuthState.ResetCodeLifetime + TimeSpan.FromSeconds(1);

        Assert.False(state.TryConsumeResetCode(code));
    }

    [Fact]
    public void ResetCode_IsCancelledAfterTooManyWrongGuesses()
    {
        var (state, _) = Create();
        var code = state.IssueResetCode()!;
        var wrong = code == "000000" ? "111111" : "000000";

        for (var i = 0; i < AuthState.MaxResetCodeAttempts; i++)
            Assert.False(state.TryConsumeResetCode(wrong));

        // גם הקוד הנכון כבר לא עובד
        Assert.False(state.TryConsumeResetCode(code));
    }

    [Fact]
    public void ResetCode_RequestsAreThrottled()
    {
        var (state, time) = Create();

        Assert.NotNull(state.IssueResetCode());
        Assert.Null(state.IssueResetCode());

        time.Now += AuthState.ResetRequestCooldown + TimeSpan.FromSeconds(1);
        Assert.NotNull(state.IssueResetCode());
    }

    [Fact]
    public void ResetCode_NewCodeInvalidatesThePreviousOne()
    {
        var (state, time) = Create();
        var first = state.IssueResetCode()!;

        time.Now += AuthState.ResetRequestCooldown + TimeSpan.FromSeconds(1);
        var second = state.IssueResetCode()!;

        if (first != second)
            Assert.False(state.TryConsumeResetCode(first));
        Assert.True(state.TryConsumeResetCode(second));
    }
}
