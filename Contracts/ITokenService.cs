using TaskManagerApi.DTOs.UserDTO;

namespace TaskManagerApi.Contracts;

public interface ITokenService
{
    AuthResultDto GenerateJwtToken(string username, string userRole);
}