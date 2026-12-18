namespace Bison.Core.Interfaces;

public interface IUserService
{
    List<string> SearchUsers(string query);
    string? GetPublicName(string identityUserId);
    string? SavePublicName(string identityUserId, string email, string publicName);
    bool IsUsernameTaken(string username);
}