using BenchmarkDotNet.Attributes;
using Microsoft.EntityFrameworkCore;
using mojoPortal.Data.EFCore.Context;
using mojoPortal.Data.EFCore.Tests.Helpers;

namespace mojoPortal.Data.EFCore.Tests.Performance;

[MemoryDiagnoser]
public class CommentPerformanceBenchmarks
{
    private MojoPortalDbContext? _context;

    [GlobalSetup]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<MojoPortalDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        _context = new MojoPortalDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _context?.Database.CloseConnection();
        _context?.Dispose();
    }

    [Benchmark]
    public void InsertSingleComment()
    {
        var comment = TestDataHelper.CreateTestComment();
        _context!.Comments.Add(comment);
        _context.SaveChanges();
    }

    [Benchmark]
    public void InsertBatchComments()
    {
        var comments = TestDataHelper.CreateTestComments(100);
        _context!.Comments.AddRange(comments);
        _context.SaveChanges();
    }

    [Benchmark]
    public void QueryCommentById()
    {
        var comment = TestDataHelper.CreateTestComment();
        _context!.Comments.Add(comment);
        _context.SaveChanges();

        var result = _context.Comments.Find(comment.Id);
    }
}
