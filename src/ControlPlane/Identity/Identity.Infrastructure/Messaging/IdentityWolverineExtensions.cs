using Identity.Infrastructure.Persistence;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.SqlServer;

namespace Identity.Infrastructure.Messaging;

public static class IdentityWolverineExtensions
{
    public static void AddIdentityPersistence(
        this WolverineOptions opts,
        string connectionString)
    {
        opts.PersistMessagesWithSqlServer(
            connectionString,
            "identity_wolverine",
            MessageStoreRole.Ancillary)
            .Enroll<IdentityDbContext>();
    }
}
