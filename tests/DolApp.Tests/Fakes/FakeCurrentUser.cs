using DolApp.Application.Interfaces;

namespace DolApp.Tests.Fakes;

/// ICurrentUser'ın test için sahte hali: kullanıcı id'si testte verilir (gerçekte token'dan okunur).

public class FakeCurrentUser : ICurrentUser
{
    public FakeCurrentUser(Guid userId)
    {
        UserId = userId;
    }

    public Guid UserId { get; }
}