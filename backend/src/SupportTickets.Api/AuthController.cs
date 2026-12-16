using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SupportTickets.Api;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    DevelopmentTokenIssuer? issuer,
    AuthOptions options,
    IHostEnvironment environment) : ControllerBase
{
    public sealed record DevelopmentTokenRequest(string Profile);
    public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn);

    /// <summary>Issues a synthetic local JWT only in Development/Test environments.</summary>
    [AllowAnonymous]
    [HttpPost("development-token")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TokenResponse> DevelopmentToken(DevelopmentTokenRequest request)
    {
        if (!(environment.IsDevelopment() || environment.IsEnvironment("Test")) || !options.DevelopmentIssuerEnabled || issuer is null)
            return NotFound();

        try
        {
            return Ok(new TokenResponse(issuer.Issue(request.Profile), "Bearer", 3600));
        }
        catch (KeyNotFoundException)
        {
            return BadRequest(new { error = "Unknown development user profile." });
        }
    }
}
