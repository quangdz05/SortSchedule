namespace SortSchedule.Application.Abstractions.Services.Auth;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}
