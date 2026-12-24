using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace LamsatBeauty.Api.Services;

public enum CustomerUploadPurpose
{
    CustomRequestReference,
    OrderPaymentReceipt
}

public interface ICustomerUploadTokenService
{
    string CreateToken(Guid resourceId, CustomerUploadPurpose purpose);
    bool TryValidate(string? token, CustomerUploadPurpose purpose, out Guid resourceId);
}

public sealed class CustomerUploadTokenService : ICustomerUploadTokenService
{
    private const string Audience = "LamsatBeautyCustomerUploads";
    private const string CapabilityClaim = "customer_upload";
    private const string PurposeClaim = "upload_purpose";
    private const string ResourceIdClaim = "resource_id";
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(30);
    private readonly string _issuer;
    private readonly SigningCredentials _signingCredentials;
    private readonly TokenValidationParameters _validationParameters;
    private readonly JwtSecurityTokenHandler _tokenHandler = new();

    public CustomerUploadTokenService(IConfiguration configuration)
    {
        _issuer = configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("Missing required configuration: Jwt:Issuer.");
        var key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Missing required configuration: Jwt:Key.");
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        _signingCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        _validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }

    public string CreateToken(Guid resourceId, CustomerUploadPurpose purpose)
    {
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: Audience,
            claims:
            [
                new Claim(CapabilityClaim, "true"),
                new Claim(PurposeClaim, GetPurposeName(purpose)),
                new Claim(ResourceIdClaim, resourceId.ToString("D")),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            ],
            notBefore: now,
            expires: now.Add(TokenLifetime),
            signingCredentials: _signingCredentials);
        return _tokenHandler.WriteToken(token);
    }

    public bool TryValidate(string? token, CustomerUploadPurpose purpose, out Guid resourceId)
    {
        resourceId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(token)) return false;

        try
        {
            var principal = _tokenHandler.ValidateToken(token, _validationParameters, out _);
            return principal.HasClaim(CapabilityClaim, "true") &&
                   principal.HasClaim(PurposeClaim, GetPurposeName(purpose)) &&
                   Guid.TryParse(principal.FindFirstValue(ResourceIdClaim), out resourceId);
        }
        catch (SecurityTokenException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string GetPurposeName(CustomerUploadPurpose purpose) => purpose switch
    {
        CustomerUploadPurpose.CustomRequestReference => "custom-request-reference",
        CustomerUploadPurpose.OrderPaymentReceipt => "order-payment-receipt",
        _ => throw new ArgumentOutOfRangeException(nameof(purpose))
    };
}
