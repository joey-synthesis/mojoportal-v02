using mojoPortal.Data.EFCore.Entities;

namespace mojoPortal.Data.EFCore.Tests.Helpers;

public static class TestDataHelper
{
    public static CommentEntity CreateTestComment(
        string title = "Test Comment",
        string userComment = "This is a test comment",
        string userName = "TestUser")
    {
        return new CommentEntity
        {
            Id = Guid.NewGuid(),
            ParentGuid = Guid.Empty,
            SiteGuid = Guid.NewGuid(),
            FeatureGuid = Guid.NewGuid(),
            ModuleGuid = Guid.NewGuid(),
            ContentGuid = Guid.NewGuid(),
            UserGuid = Guid.NewGuid(),
            Title = title,
            UserComment = userComment,
            UserName = userName,
            UserEmail = "test@example.com",
            UserUrl = "https://example.com",
            UserIp = "127.0.0.1",
            CreatedUtc = DateTime.UtcNow,
            LastModUtc = DateTime.UtcNow,
            ModerationStatus = 1,
            ModeratedBy = null,
            ModerationReason = null
        };
    }

    public static List<CommentEntity> CreateTestComments(int count)
    {
        var comments = new List<CommentEntity>();
        for (int i = 0; i < count; i++)
        {
            comments.Add(CreateTestComment(
                title: $"Test Comment {i + 1}",
                userComment: $"This is test comment number {i + 1}",
                userName: $"TestUser{i + 1}"));
        }
        return comments;
    }
}
