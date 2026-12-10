using Microsoft.AspNetCore.Mvc;
using SharedBills.Api.DTOs;
using SharedBills.Api.Services.Auth;

namespace SharedBills.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly AuthState _state;

    public AuthController(AuthService auth, AuthState state)
    {
        _auth = auth;
        _state = state;
    }

    // האם הוגדרה סיסמה, והאם האסימון שנשלח תקף
    [HttpGet("status")]
    public async Task<IActionResult> Status(CancellationToken ct)
    {
        var status = await _auth.GetStatusAsync(ct);
        var authenticated = _state.IsValid(AuthMiddleware.GetToken(Request));
        return Ok(new { passwordSet = status.PasswordSet, authenticated });
    }

    [HttpPost("setup")]
    public Task<IActionResult> Setup(PasswordRequest request, CancellationToken ct) =>
        Run(async () => new { token = await _auth.SetupAsync(request.Password, ct) });

    [HttpPost("login")]
    public Task<IActionResult> Login(PasswordRequest request, CancellationToken ct) =>
        Run(async () => new { token = await _auth.LoginAsync(request.Password, ct) });

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        _state.Revoke(AuthMiddleware.GetToken(Request));
        return NoContent();
    }

    // נדרש אסימון תקף (נאכף ב-AuthMiddleware)
    [HttpPost("change-password")]
    public Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct) =>
        Run(async () =>
        {
            await _auth.ChangePasswordAsync(request.CurrentPassword, request.NewPassword, ct);
            // שינוי סיסמה מנתק את כולם, ולכן מנפיקים כניסה חדשה לבקשה הזאת
            return new { token = _state.CreateSession() };
        });

    [HttpGet("reset-options")]
    public async Task<IActionResult> ResetOptions(CancellationToken ct) =>
        Ok(await _auth.GetResetOptionsAsync(ct));

    [HttpPost("reset-request")]
    public Task<IActionResult> ResetRequest(CancellationToken ct) =>
        Run(async () =>
        {
            await _auth.RequestResetAsync(ct);
            return new { sent = true };
        });

    [HttpPost("reset-confirm")]
    public Task<IActionResult> ResetConfirm(ResetConfirmRequest request, CancellationToken ct) =>
        Run(async () => new { token = await _auth.ConfirmResetAsync(request.Code, request.NewPassword, ct) });

    private async Task<IActionResult> Run(Func<Task<object>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (AuthException ex)
        {
            return ex.Kind switch
            {
                AuthFailure.BadRequest => BadRequest(ex.Message),
                AuthFailure.Unauthorized => Unauthorized(new { message = ex.Message }),
                AuthFailure.Locked => StatusCode(StatusCodes.Status429TooManyRequests, new { message = ex.Message }),
                _ => Conflict(ex.Message)
            };
        }
    }
}
