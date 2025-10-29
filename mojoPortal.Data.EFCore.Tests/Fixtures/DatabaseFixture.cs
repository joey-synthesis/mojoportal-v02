using Microsoft.EntityFrameworkCore;
using mojoPortal.Data.EFCore.Context;

namespace mojoPortal.Data.EFCore.Tests.Fixtures;

public class DatabaseFixture : IDisposable
{
    public MojoPortalDbContext Context { get; private set; }

    public DatabaseFixture()
    {
        var options = new DbContextOptionsBuilder<MojoPortalDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        Context = new MojoPortalDbContext(options);
        Context.Database.OpenConnection();
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Database.CloseConnection();
        Context.Dispose();
    }
}
