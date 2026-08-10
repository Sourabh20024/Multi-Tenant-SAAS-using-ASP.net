using FluentAssertions;
using Moq;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Auth.Commands;
using PGMS.Application.Features.Auth.DTOs;
using PGMS.Application.Features.Auth.Queries;
using PGMS.Shared.Result;

namespace PGMS.UnitTests.Auth;

/// <summary>
/// Unit tests for Auth command/query handlers.
/// Each handler is thin — it delegates to IIdentityService.
/// Tests verify correct delegation using Moq mocks.
/// </summary>
public sealed class CommandHandlerTests
{
    private static AuthResponse FakeAuthResponse() => new(
        "access-token", "refresh-token", DateTime.UtcNow.AddHours(1),
        new UserProfileDto(Guid.NewGuid(), "user@example.com", "Jane", "Doe",
            "Jane Doe", "+911234567890", null, "Tenant", null, true, "Active", null));

    private static UserProfileDto FakeProfileDto() => new(
        Guid.NewGuid(), "user@example.com", "Jane", "Doe",
        "Jane Doe", "+911234567890", null, "Tenant", null, true, "Active", null);

    // ──────────────────────────────────────────────────────────────────────────
    // RegisterCommandHandler
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task RegisterHandler_DelegatesToIdentityService_AndReturnsResult()
    {
        var mockService = new Mock<IIdentityService>();
        var expected = Result<AuthResponse>.Success(FakeAuthResponse());
        mockService
            .Setup(s => s.RegisterAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var handler = new RegisterCommandHandler(mockService.Object);
        var command = new RegisterCommand("user@example.com", "Password1", "Jane", "Doe", "+911234567890", "Tenant");

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        mockService.Verify(s => s.RegisterAsync("user@example.com", "Password1", "Jane", "Doe",
            "+911234567890", "Tenant", null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterHandler_WhenServiceFails_ReturnFailureResult()
    {
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.RegisterAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AuthResponse>.Failure("An account with this email already exists."));

        var handler = new RegisterCommandHandler(mockService.Object);
        var command = new RegisterCommand("existing@example.com", "Password1", "Jane", "Doe", "+911234567890", "Tenant");

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("An account with this email already exists.");
    }

    // ──────────────────────────────────────────────────────────────────────────
    // LoginCommandHandler
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task LoginHandler_DelegatesToIdentityService_AndReturnsResult()
    {
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.LoginAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AuthResponse>.Success(FakeAuthResponse()));

        var handler = new LoginCommandHandler(mockService.Object);
        var command = new LoginCommand("user@example.com", "Password1", "Chrome/120", "127.0.0.1");

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        mockService.Verify(s => s.LoginAsync("user@example.com", "Password1", "Chrome/120", "127.0.0.1",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginHandler_InvalidCredentials_ReturnsFailure()
    {
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.LoginAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AuthResponse>.Failure("Invalid email or password."));

        var handler = new LoginCommandHandler(mockService.Object);
        var result = await handler.Handle(new LoginCommand("bad@e.com", "wrongpass"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("Invalid email or password.");
    }

    // ──────────────────────────────────────────────────────────────────────────
    // RefreshTokenCommandHandler
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task RefreshTokenHandler_DelegatesToIdentityService()
    {
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.RefreshTokenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AuthResponse>.Success(FakeAuthResponse()));

        var handler = new RefreshTokenCommandHandler(mockService.Object);
        var command = new RefreshTokenCommand("old-access", "old-refresh");

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        mockService.Verify(s => s.RefreshTokenAsync("old-access", "old-refresh", null, null,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // RevokeTokenCommandHandler
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task RevokeTokenHandler_DelegatesToIdentityService()
    {
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.RevokeTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new RevokeTokenCommandHandler(mockService.Object);
        var result = await handler.Handle(new RevokeTokenCommand("refresh-token"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        mockService.Verify(s => s.RevokeTokenAsync("refresh-token", It.IsAny<CancellationToken>()), Times.Once);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // ForgotPasswordCommandHandler
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task ForgotPasswordHandler_DelegatesToIdentityService()
    {
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.ForgotPasswordAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new ForgotPasswordCommandHandler(mockService.Object);
        var result = await handler.Handle(new ForgotPasswordCommand("user@example.com"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        mockService.Verify(s => s.ForgotPasswordAsync("user@example.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // ResetPasswordCommandHandler
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task ResetPasswordHandler_DelegatesToIdentityService()
    {
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.ResetPasswordAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new ResetPasswordCommandHandler(mockService.Object);
        var command = new ResetPasswordCommand("valid-token", "NewPass1", "NewPass1");

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        mockService.Verify(s => s.ResetPasswordAsync("valid-token", "NewPass1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResetPasswordHandler_InvalidToken_ReturnsFailure()
    {
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.ResetPasswordAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure("Invalid or expired reset token."));

        var handler = new ResetPasswordCommandHandler(mockService.Object);
        var result = await handler.Handle(new ResetPasswordCommand("bad-token", "NewPass1", "NewPass1"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("Invalid or expired reset token.");
    }

    // ──────────────────────────────────────────────────────────────────────────
    // VerifyEmailCommandHandler
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task VerifyEmailHandler_DelegatesToIdentityService()
    {
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.VerifyEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new VerifyEmailCommandHandler(mockService.Object);
        var result = await handler.Handle(new VerifyEmailCommand("email-token-123"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        mockService.Verify(s => s.VerifyEmailAsync("email-token-123", It.IsAny<CancellationToken>()), Times.Once);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // GetProfileQueryHandler
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task GetProfileHandler_ReturnsUserProfile()
    {
        var userId = Guid.NewGuid();
        var profile = FakeProfileDto() with { Id = userId };
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.GetProfileAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserProfileDto>.Success(profile));

        var handler = new GetProfileQueryHandler(mockService.Object);
        var result = await handler.Handle(new GetProfileQuery(userId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(userId);
        mockService.Verify(s => s.GetProfileAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // UpdateProfileCommandHandler
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task UpdateProfileHandler_DelegatesToIdentityService()
    {
        var userId = Guid.NewGuid();
        var mockService = new Mock<IIdentityService>();
        mockService
            .Setup(s => s.UpdateProfileAsync(userId, It.IsAny<string?>(), It.IsAny<string?>(),
                It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new UpdateProfileCommandHandler(mockService.Object);
        var command = new UpdateProfileCommand(userId, "NewFirst", "NewLast", "+919876543210", null);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        mockService.Verify(s => s.UpdateProfileAsync(userId, "NewFirst", "NewLast",
            "+919876543210", null, It.IsAny<CancellationToken>()), Times.Once);
    }
}
