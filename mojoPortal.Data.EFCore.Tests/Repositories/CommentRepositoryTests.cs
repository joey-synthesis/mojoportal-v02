using FluentAssertions;
using mojoPortal.Data.EFCore.Tests.Fixtures;
using mojoPortal.Data.EFCore.Tests.Helpers;
using Xunit;

namespace mojoPortal.Data.EFCore.Tests.Repositories;

public class CommentRepositoryTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;

    public CommentRepositoryTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void CanAddComment()
    {
        // Arrange
        var comment = TestDataHelper.CreateTestComment();

        // Act
        _fixture.Context.Comments.Add(comment);
        var result = _fixture.Context.SaveChanges();

        // Assert
        result.Should().Be(1);
        _fixture.Context.Comments.Should().Contain(comment);
    }

    [Fact]
    public void CanRetrieveComment()
    {
        // Arrange
        var comment = TestDataHelper.CreateTestComment(title: "Retrieve Test");
        _fixture.Context.Comments.Add(comment);
        _fixture.Context.SaveChanges();

        // Act
        var retrieved = _fixture.Context.Comments.Find(comment.Id);

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Title.Should().Be("Retrieve Test");
    }

    [Fact]
    public void CanUpdateComment()
    {
        // Arrange
        var comment = TestDataHelper.CreateTestComment();
        _fixture.Context.Comments.Add(comment);
        _fixture.Context.SaveChanges();

        // Act
        comment.Title = "Updated Title";
        _fixture.Context.SaveChanges();

        // Assert
        var updated = _fixture.Context.Comments.Find(comment.Id);
        updated!.Title.Should().Be("Updated Title");
    }

    [Fact]
    public void CanDeleteComment()
    {
        // Arrange
        var comment = TestDataHelper.CreateTestComment();
        _fixture.Context.Comments.Add(comment);
        _fixture.Context.SaveChanges();

        // Act
        _fixture.Context.Comments.Remove(comment);
        _fixture.Context.SaveChanges();

        // Assert
        var deleted = _fixture.Context.Comments.Find(comment.Id);
        deleted.Should().BeNull();
    }
}
