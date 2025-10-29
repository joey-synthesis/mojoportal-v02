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
    public async Task CreateAsync_ValidComment_ReturnsCreatedComment()
    {
        // Arrange
        var repository = _fixture.CreateRepository();
        var comment = TestDataHelper.CreateTestComment(title: "Create Test");

        // Act
        var result = await repository.CreateAsync(comment);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().NotBe(Guid.Empty);
        result.Title.Should().Be("Create Test");
    }

    [Fact]
    public async Task GetByIdAsync_ExistingComment_ReturnsComment()
    {
        // Arrange
        var comment = TestDataHelper.CreateTestComment(title: "Retrieve Test");
        await _fixture.Repository.CreateAsync(comment);

        // Act
        var retrieved = await _fixture.Repository.GetByIdAsync(comment.Id);

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Title.Should().Be("Retrieve Test");
        retrieved.Id.Should().Be(comment.Id);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistentComment_ReturnsNull()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var result = await _fixture.Repository.GetByIdAsync(nonExistentId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_ExistingComment_ReturnsUpdatedComment()
    {
        // Arrange
        var comment = TestDataHelper.CreateTestComment(title: "Original Title");
        await _fixture.Repository.CreateAsync(comment);

        comment.Title = "Updated Title";

        // Act
        var updated = await _fixture.Repository.UpdateAsync(comment);

        // Assert
        updated.Title.Should().Be("Updated Title");
        updated.LastModUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task DeleteAsync_ExistingComment_ReturnsTrue()
    {
        // Arrange
        var comment = TestDataHelper.CreateTestComment();
        await _fixture.Repository.CreateAsync(comment);

        // Act
        var result = await _fixture.Repository.DeleteAsync(comment.Id);

        // Assert
        result.Should().BeTrue();

        // Verify deletion
        var deleted = await _fixture.Repository.GetByIdAsync(comment.Id);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_NonExistentComment_ReturnsFalse()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var result = await _fixture.Repository.DeleteAsync(nonExistentId);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetByContentAsync_ReturnsCommentsInCorrectOrder()
    {
        // Arrange
        var contentGuid = Guid.NewGuid();
        var comment1 = TestDataHelper.CreateTestComment(title: "Comment 1");
        comment1.ContentGuid = contentGuid;
        comment1.CreatedUtc = DateTime.UtcNow.AddHours(-2);

        var comment2 = TestDataHelper.CreateTestComment(title: "Comment 2");
        comment2.ContentGuid = contentGuid;
        comment2.CreatedUtc = DateTime.UtcNow.AddHours(-1);

        await _fixture.Repository.CreateAsync(comment1);
        await _fixture.Repository.CreateAsync(comment2);

        // Act - Ascending
        var ascendingResults = await _fixture.Repository.GetByContentAsync(contentGuid, ascending: true);

        // Assert
        var ascList = ascendingResults.ToList();
        ascList.Should().HaveCount(2);
        ascList[0].Title.Should().Be("Comment 1");
        ascList[1].Title.Should().Be("Comment 2");

        // Act - Descending
        var descendingResults = await _fixture.Repository.GetByContentAsync(contentGuid, ascending: false);

        // Assert
        var descList = descendingResults.ToList();
        descList.Should().HaveCount(2);
        descList[0].Title.Should().Be("Comment 2");
        descList[1].Title.Should().Be("Comment 1");
    }

    [Fact]
    public async Task GetByParentAsync_ReturnsChildComments()
    {
        // Arrange
        var parentGuid = Guid.NewGuid();
        var childComment = TestDataHelper.CreateTestComment(title: "Child Comment");
        childComment.ParentGuid = parentGuid;

        await _fixture.Repository.CreateAsync(childComment);

        // Act
        var results = await _fixture.Repository.GetByParentAsync(parentGuid);

        // Assert
        var list = results.ToList();
        list.Should().HaveCount(1);
        list[0].Title.Should().Be("Child Comment");
    }

    [Fact]
    public async Task GetCountAsync_WithoutFilter_ReturnsCorrectCount()
    {
        // Arrange
        var contentGuid = Guid.NewGuid();
        var comment1 = TestDataHelper.CreateTestComment();
        comment1.ContentGuid = contentGuid;
        comment1.ModerationStatus = 1;

        var comment2 = TestDataHelper.CreateTestComment();
        comment2.ContentGuid = contentGuid;
        comment2.ModerationStatus = 2;

        await _fixture.Repository.CreateAsync(comment1);
        await _fixture.Repository.CreateAsync(comment2);

        // Act
        var count = await _fixture.Repository.GetCountAsync(contentGuid);

        // Assert
        count.Should().Be(2);
    }

    [Fact]
    public async Task GetCountAsync_WithFilter_ReturnsFilteredCount()
    {
        // Arrange
        var contentGuid = Guid.NewGuid();
        var comment1 = TestDataHelper.CreateTestComment();
        comment1.ContentGuid = contentGuid;
        comment1.ModerationStatus = 1; // Approved

        var comment2 = TestDataHelper.CreateTestComment();
        comment2.ContentGuid = contentGuid;
        comment2.ModerationStatus = 2; // Pending

        await _fixture.Repository.CreateAsync(comment1);
        await _fixture.Repository.CreateAsync(comment2);

        // Act
        var approvedCount = await _fixture.Repository.GetCountAsync(contentGuid, moderationStatus: 1);
        var pendingCount = await _fixture.Repository.GetCountAsync(contentGuid, moderationStatus: 2);

        // Assert
        approvedCount.Should().Be(1);
        pendingCount.Should().Be(1);
    }

    [Fact]
    public async Task DeleteByContentAsync_DeletesAllCommentsForContent()
    {
        // Arrange
        var contentGuid = Guid.NewGuid();
        var comment1 = TestDataHelper.CreateTestComment();
        comment1.ContentGuid = contentGuid;

        var comment2 = TestDataHelper.CreateTestComment();
        comment2.ContentGuid = contentGuid;

        await _fixture.Repository.CreateAsync(comment1);
        await _fixture.Repository.CreateAsync(comment2);

        // Act
        var result = await _fixture.Repository.DeleteByContentAsync(contentGuid);

        // Assert
        result.Should().BeTrue();

        var count = await _fixture.Repository.GetCountAsync(contentGuid);
        count.Should().Be(0);
    }

    [Fact]
    public async Task DeleteBySiteAsync_DeletesAllCommentsForSite()
    {
        // Arrange
        var siteGuid = Guid.NewGuid();
        var comment1 = TestDataHelper.CreateTestComment();
        comment1.SiteGuid = siteGuid;

        var comment2 = TestDataHelper.CreateTestComment();
        comment2.SiteGuid = siteGuid;

        await _fixture.Repository.CreateAsync(comment1);
        await _fixture.Repository.CreateAsync(comment2);

        // Act
        var result = await _fixture.Repository.DeleteBySiteAsync(siteGuid);

        // Assert
        result.Should().BeTrue();

        // Verify deletion
        var retrieved1 = await _fixture.Repository.GetByIdAsync(comment1.Id);
        var retrieved2 = await _fixture.Repository.GetByIdAsync(comment2.Id);

        retrieved1.Should().BeNull();
        retrieved2.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_WithEmptyGuid_GeneratesNewGuid()
    {
        // Arrange
        var comment = TestDataHelper.CreateTestComment();
        comment.Id = Guid.Empty;

        // Act
        var result = await _fixture.Repository.CreateAsync(comment);

        // Assert
        result.Id.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task CreateAsync_NullComment_ThrowsArgumentNullException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(
            async () => await _fixture.Repository.CreateAsync(null!));
    }

    [Fact]
    public async Task GetByIdAsync_EmptyGuid_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await _fixture.Repository.GetByIdAsync(Guid.Empty));
    }
}
