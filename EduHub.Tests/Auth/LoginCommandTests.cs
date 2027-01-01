using EduHub.Application.Abstractions;
using EduHub.Application.Auth;
using EduHub.Infrastructure.Auth;
using EduHub.Tests.Support;
using Moq;
using Xunit;

namespace EduHub.Tests.Auth;

public class LoginCommandTests
{
    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsToken()
    {
        var account = TestAccounts.Member();
        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(a => a.FindByEmailAsync(account.Email, default)).ReturnsAsync(account);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify("Secret123", account.PasswordHash)).Returns(true);

        var tokens = new Mock<ITokenService>();
        tokens.SetupGet(t => t.ExpiresInSeconds).Returns(3600);
        tokens.SetupGet(t => t.RefreshTokenDays).Returns(7);
        tokens.Setup(t => t.GenerateAccessToken(account)).Returns("jwt-token");

        var store = new InMemoryRefreshTokenStore();
        var clock = new ManualClock(new DateTimeOffset(2026, 10, 12, 8, 0, 0, TimeSpan.Zero));
        var handler = new LoginCommandHandler(accounts.Object, hasher.Object, tokens.Object, store, clock);

        var result = await handler.HandleAsync(new LoginCommand(account.Email, "Secret123"));

        Assert.Equal("jwt-token", result.AccessToken);
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.Single(store.Tokens);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ThrowsUnauthorized()
    {
        var account = TestAccounts.Member();
        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(a => a.FindByEmailAsync(account.Email, default)).ReturnsAsync(account);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify(It.IsAny<string>(), account.PasswordHash)).Returns(false);

        var tokens = new Mock<ITokenService>();
        var store = new InMemoryRefreshTokenStore();
        var clock = new ManualClock(new DateTimeOffset(2026, 10, 12, 8, 0, 0, TimeSpan.Zero));
        var handler = new LoginCommandHandler(accounts.Object, hasher.Object, tokens.Object, store, clock);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(new LoginCommand(account.Email, "WrongPass1")));
        Assert.Empty(store.Tokens);
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hasher = new Argon2PasswordHasher();
        var hash1 = hasher.Hash("StrongPass1");
        var hash2 = hasher.Hash("StrongPass1");

        Assert.True(hasher.Verify("StrongPass1", hash1));
        Assert.False(hasher.Verify("OtherPass1", hash1));
        Assert.NotEqual(hash1, hash2);
    }
}
