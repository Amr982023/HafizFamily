using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

/// <summary>
/// Google is only another way to prove who you are. What the site does with the account
/// after that must be the same as the email path: the admin still opens the door.
/// </summary>
public sealed class GoogleSignInTests
{
    private sealed class StubTokens : ITokenIssuer
    {
        public TokenPair Issue(Guid memberId, string email, string role, string refreshToken) =>
            new($"access:{memberId:N}", DateTimeOffset.UnixEpoch.AddHours(1), refreshToken, DateTimeOffset.UnixEpoch.AddDays(30));

        public string CreateRefreshToken() => "refresh-token";
        public string HashRefreshToken(string token) => $"hash:{token}";
    }

    private sealed class StubCache : ICacheService
    {
        public Task<T?> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T?>> factory,
            TimeSpan? ttl = null, CancellationToken cancellationToken = default) where T : class => factory(cancellationToken);

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubOtp : IOtpService
    {
        public (string Code, string Hash) Generate() => ("123456", "hash:123456");
        public string Hash(string code) => $"hash:{code}";
        public bool Matches(string code, string hash) => hash == $"hash:{code}";
    }

    private sealed class StubEmail : IEmailSender
    {
        public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hashed:{password}";
        public bool Verify(string password, string hash) => hash == $"hashed:{password}";
    }

    private static (AppDbContext Db, TestClock Clock) NewContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-google-{Guid.NewGuid():N}")
            .Options;
        return (new AppDbContext(options), new TestClock());
    }

    private static AuthService Handler(AppDbContext db, TestClock clock) =>
        new(new UnitOfWork(db), new StubHasher(), new StubTokens(), new StubOtp(), new StubEmail(), clock, new StubCache());

    [Fact]
    public async Task A_new_google_account_is_created_but_waits_for_the_admin()
    {
        var (db, clock) = NewContext();

        var result = await Handler(db, clock)
            .GoogleSignInAsync(new GoogleSignInRequest("Salma@Family.test", "سلمى عبد الحفيظ", true), default);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Created);
        Assert.Null(result.Value!.Session);

        var member = await db.Members.SingleAsync();
        Assert.Equal("salma@family.test", member.Email);
        Assert.Equal("سلمى عبد الحفيظ", member.FullName);
        Assert.True(member.IsEmailVerified);
        Assert.False(member.IsActive);
        Assert.False(member.HasPassword);
        Assert.Empty(db.RefreshTokens);
    }

    [Fact]
    public async Task An_active_member_gets_the_same_session_the_email_login_issues()
    {
        var (db, clock) = NewContext();
        var member = Member.CreateAdmin("أمين", "amr@family.test", "hashed:secret", clock.UtcNow);
        db.Members.Add(member);
        await db.SaveChangesAsync();

        var result = await Handler(db, clock)
            .GoogleSignInAsync(new GoogleSignInRequest("amr@family.test", "أمين", true), default);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.Created);
        Assert.NotNull(result.Value.Session);
        Assert.Equal(member.Id, result.Value.Session!.Member.Id);
        Assert.StartsWith($"access:{member.Id:N}", result.Value.Session.AccessToken);
        Assert.Single(db.RefreshTokens);

        var stored = await db.Members.SingleAsync();
        Assert.Equal(clock.UtcNow, stored.LastLoginAt);
    }

    [Fact]
    public async Task An_existing_unactivated_account_is_let_through_the_email_gate_but_not_the_door()
    {
        var (db, clock) = NewContext();
        var pending = Member.Register("منة", "mona@family.test", "hashed:secret", clock.UtcNow);
        db.Members.Add(pending);
        await db.SaveChangesAsync();
        Assert.False(pending.IsEmailVerified);

        var result = await Handler(db, clock)
            .GoogleSignInAsync(new GoogleSignInRequest("mona@family.test", "منة", true), default);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.Session);

        var stored = await db.Members.SingleAsync();
        Assert.True(stored.IsEmailVerified);
        Assert.False(stored.IsActive);
        Assert.Equal("hashed:secret", stored.PasswordHash);
    }

    [Fact]
    public async Task An_address_google_did_not_confirm_cannot_sign_in()
    {
        var (db, clock) = NewContext();

        var result = await Handler(db, clock)
            .GoogleSignInAsync(new GoogleSignInRequest("someone@family.test", "حد", false), default);

        Assert.False(result.IsSuccess);
        Assert.Equal("auth.google_email_unverified", result.Error!.Code);
        Assert.Empty(db.Members);
    }

    [Fact]
    public async Task A_google_only_account_cannot_use_the_password_form()
    {
        var (db, clock) = NewContext();
        var member = Member.RegisterWithGoogle("سلمى", "salma@family.test", clock.UtcNow);
        member.Activate(Guid.NewGuid(), clock.UtcNow);
        db.Members.Add(member);
        await db.SaveChangesAsync();

        var login = new AuthService(new UnitOfWork(db), new StubHasher(), new StubTokens(), new StubOtp(), new StubEmail(), clock, new StubCache());
        var result = await login.LoginAsync(new LoginRequest("salma@family.test", "anything"), default);

        Assert.False(result.IsSuccess);
        Assert.Equal("auth.use_google", result.Error!.Code);
    }
}
