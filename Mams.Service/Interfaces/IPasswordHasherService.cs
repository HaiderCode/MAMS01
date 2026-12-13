namespace Mams.Service.Interfaces;

public interface IPasswordHasherService
{
    string HashPassword(string password);
    bool VerifyHashedPassword(string password, string storedHash);
}
