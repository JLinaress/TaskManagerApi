using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskManagerApi.Contracts;
using TaskManagerApi.DTOs.UserDTO;

namespace TaskManagerApi.Services;

public class TokenService : ITokenService
{
    private readonly IConfiguration _config;
    
    public TokenService(IConfiguration config)
    {
        _config = config;
    }
    
    public AuthResultDto GenerateJwtToken(string username, string userRole)
    {
        var secret = _config["JWT_SECRET"];
        var issuer = _config["JWT_ISSUER"];
        var audience = _config["JWT_AUDIENCE"];
        var expiryString = _config["JWT_EXPIRY_IN_MINUTES"];

        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(expiryString))
        {
            throw new InvalidOperationException("Critical JWT configuration settings are missing.");
        }

        if (!double.TryParse(expiryString, out double expiryInMinutes))
        {
            throw new InvalidOperationException("JWT ExpiryInMinutes must be a valid number.");
        }

        // 2. Setup Security Keys
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiry = DateTime.UtcNow.AddMinutes(expiryInMinutes);

        // 3. Define Standard Short Claims
        var claims = new Dictionary<string, object>
        {
            { JwtRegisteredClaimNames.Sub, username }, // 'sub' is the standard for username/id
            { JwtRegisteredClaimNames.Name, username },
            { "role", userRole },                       // Dynamic standard short role claim
            { JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString() }
        };

        // 4. Generate Using Modern JsonWebTokenHandler
        var tokenHandler = new JsonWebTokenHandler();
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = claims,
            Expires = expiry,
            SigningCredentials = creds
        };

        string tokenString = tokenHandler.CreateToken(tokenDescriptor);

        return new AuthResultDto
        {
            Token = tokenString,
            Expiry = expiry
        };
    }
}