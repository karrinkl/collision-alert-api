using CollisionAlert.Application.Abstractions;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Mapping;
using CollisionAlert.Domain;

namespace CollisionAlert.Application.Services;

/// <summary>ФТ-1, ФТ-2: вход в систему. Единое сообщение об отказе входа
/// не различает неверный пароль, отсутствующий логин и отключённую
/// учётную запись.</summary>
public sealed class AuthService
{
    private readonly IOperatorRepository _operators;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;

    public AuthService(IOperatorRepository operators, IPasswordHasher hasher,
        ITokenService tokens)
    {
        _operators = operators;
        _hasher = hasher;
        _tokens = tokens;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request,
        CancellationToken ct)
    {
        var user = await _operators.GetByLoginAsync(request.Login, ct);
        if (user is null || !user.IsActive ||
            !_hasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAppException("Неверный логин или пароль.");
        var token = _tokens.Issue(user);
        return new LoginResponse(token.AccessToken, "Bearer",
            token.ExpiresIn, new OperatorSummary(user.Role!.Code,
                user.FullName));
    }
}
