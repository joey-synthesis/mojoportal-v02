using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using mojoPortal.Data.EFCore.Context;
using mojoPortal.Data.EFCore.Repositories;

namespace mojoPortal.Data.EFCore.Tests.Fixtures;

public class DatabaseFixture : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<MojoPortalDbContext> _options;
    private readonly ILoggerFactory _loggerFactory;

    public DatabaseFixture()
    {
        // Create a single in-memory database connection that persists for all tests in this fixture
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<MojoPortalDbContext>()
            .UseSqlite(_connection)
            .Options;

        // Create the schema once
        using (var context = new MojoPortalDbContext(_options))
        {
            context.Database.EnsureCreated();
        }

        // Create logger factory
        _loggerFactory = LoggerFactory.Create(builder => { });
    }

    /// <summary>
    /// Creates a new DbContext instance. Call Dispose() on the returned context when done.
    /// </summary>
    public MojoPortalDbContext CreateContext()
    {
        return new MojoPortalDbContext(_options);
    }

    /// <summary>
    /// Creates a new repository instance with a fresh context.
    /// </summary>
    public ICommentRepository CreateRepository()
    {
        var context = CreateContext();
        var logger = _loggerFactory.CreateLogger<CommentRepository>();
        return new CommentRepository(context, logger);
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
        _loggerFactory.Dispose();
    }
}
