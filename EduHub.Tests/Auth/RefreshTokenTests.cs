using EduHub.Application.Abstractions;
using EduHub.Application.Auth;
using EduHub.Tests.Support;
using Moq;
using Xunit;

namespace EduHub.Tests.Auth;

public class RefreshTokenTests
{
    private static (LoginCommandHandler login, RefreshCommandHandler refresh, InMemoryRefreshTokenStore store, ManualClock clock, Account account)
        CreateSut()
    {
        var account = TestAccounts.Member();
        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(a => a.FindByEmailAsync(account.Email, default)).ReturnsAsync(account);
        accounts.Setup(a => a.FindByIdAsync(account.Id, default)).ReturnsAsync(account);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify("Secret123", account.PasswordHash)).Returns(true);

        var tokens = new Mock<ITokenService>();
        tokens.SetupGet(t => t.ExpiresInSeconds).Returns(3600);
        tokens.SetupGet(t => t.RefreshTokenDays).Returns(7);
        tokens.Setup(t => t.GenerateAccessToken(account)).Returns(() => $"jwt-{Guid.NewGuid():N}");

        var store = new InMemoryRefreshTokenStore();
        var clock = new ManualClock(new DateTimeOffset(2026, 10, 12, 8, 0, 0, TimeSpan.Zero));

        var login = new LoginCommandHandler(accounts.Object, hasher.Object, tokens.Object, store, clock);
        var refresh = new RefreshCommandHandler(accounts.Object, tokens.Object, store, clock);
        return (login, refresh, store, clock, account);
    }

    [Fact]
    public async Task Refresh_WithValidToken_ReturnsNewPairAndRevokesOld()
    {
        var (login, refresh, store, _, account) = CreateSut();
        var first = await login.HandleAsync(new LoginCommand(account.Email, "Secret123"));

        var second = await refresh.HandleAsync(new RefreshCommand(first.RefreshToken));

        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        var oldStored = await store.FindByHashAsync(RefreshTokens.Hash(first.RefreshToken));
        Assert.NotNull(oldStored);
        Assert.True(oldStored!.IsRevoked);
    }

    [Fact]
    public async Task Refresh_ReusingOldToken_RevokesWholeSession()
    {
        var (login, refresh, _, _, account) = CreateSut();
        var first = await login.HandleAsync(new LoginCommand(account.Email, "Secret123"));
        var second = await refresh.HandleAsync(new RefreshCommand(first.RefreshToken));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => refresh.HandleAsync(new RefreshCommand(first.RefreshToken)));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => refresh.HandleAsync(new RefreshCommand(second.RefreshToken)));
    }

    [Fact]
    public async Task Refresh_AfterExpiry_IsRejected()
    {
        var (login, refresh, _, clock, account) = CreateSut();
        var first = await login.HandleAsync(new LoginCommand(account.Email, "Secret123"));

        clock.Advance(TimeSpan.FromDays(8));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => refresh.HandleAsync(new RefreshCommand(first.RefreshToken)));
    }
}
