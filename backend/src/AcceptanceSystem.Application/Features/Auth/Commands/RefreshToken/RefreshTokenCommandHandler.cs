using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Auth.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Auth.Commands.RefreshToken;

public sealed class RefreshTokenCommandHandler
    : IRequestHandler<RefreshTokenCommand, Result<AuthResponse>>
{
    private readonly IApplicationDbContext _context;
    private readonly IJwtProvider _jwtProvider;

    public RefreshTokenCommandHandler(
        IApplicationDbContext context,
        IJwtProvider jwtProvider)
    {
        _context = context;
        _jwtProvider = jwtProvider;
    }

    public async Task<Result<AuthResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        var storedToken = await _context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken, cancellationToken);

        if (storedToken is null || !storedToken.IsActive)
            return Result.Failure<AuthResponse>(Error.InvalidRefreshToken);

        if (!storedToken.User.IsActive)
            return Result.Failure<AuthResponse>(Error.UserDeactivated);

        storedToken.Revoke();

        var newAccessToken = _jwtProvider.GenerateAccessToken(storedToken.User);
        var newRefreshTokenValue = _jwtProvider.GenerateRefreshToken();

        var newRefreshToken = Domain.Entities.RefreshToken.Create(
            newRefreshTokenValue,
            storedToken.UserId,
            DateTime.UtcNow.AddDays(_jwtProvider.RefreshTokenExpirationDays));

        _context.RefreshTokens.Add(newRefreshToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(new AuthResponse(
            newAccessToken,
            newRefreshTokenValue,
            DateTime.UtcNow.AddMinutes(_jwtProvider.AccessTokenExpirationMinutes)));
    }
}
