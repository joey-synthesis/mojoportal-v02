using mojoPortal.Data.EFCore.Entities;

namespace mojoPortal.Data.EFCore.Repositories;

/// <summary>
/// Repository interface for Comment entity operations.
/// Provides async data access methods for the mp_Comments table.
/// </summary>
public interface ICommentRepository
{
    /// <summary>
    /// Retrieves a comment by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the comment.</param>
    /// <returns>
    /// A task representing the asynchronous operation.
    /// The task result contains the CommentEntity if found, otherwise null.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when id is Guid.Empty.</exception>
    Task<CommentEntity?> GetByIdAsync(Guid id);

    /// <summary>
    /// Retrieves all comments for a specific content item.
    /// </summary>
    /// <param name="contentGuid">The unique identifier of the content item.</param>
    /// <param name="ascending">If true, sorts by CreatedUtc ascending; otherwise descending.</param>
    /// <returns>
    /// A task representing the asynchronous operation.
    /// The task result contains a collection of comments associated with the content.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when contentGuid is Guid.Empty.</exception>
    Task<IEnumerable<CommentEntity>> GetByContentAsync(Guid contentGuid, bool ascending = true);

    /// <summary>
    /// Retrieves all child comments for a parent comment (hierarchical comments).
    /// </summary>
    /// <param name="parentGuid">The unique identifier of the parent comment.</param>
    /// <param name="ascending">If true, sorts by CreatedUtc ascending; otherwise descending.</param>
    /// <returns>
    /// A task representing the asynchronous operation.
    /// The task result contains a collection of child comments.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when parentGuid is Guid.Empty.</exception>
    Task<IEnumerable<CommentEntity>> GetByParentAsync(Guid parentGuid, bool ascending = true);

    /// <summary>
    /// Gets the count of comments for a specific content item, optionally filtered by moderation status.
    /// </summary>
    /// <param name="contentGuid">The unique identifier of the content item.</param>
    /// <param name="moderationStatus">Optional moderation status filter (1=Approved, 2=Pending, 3=Spam).</param>
    /// <returns>
    /// A task representing the asynchronous operation.
    /// The task result contains the count of comments matching the criteria.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when contentGuid is Guid.Empty.</exception>
    Task<int> GetCountAsync(Guid contentGuid, byte? moderationStatus = null);

    /// <summary>
    /// Creates a new comment in the database.
    /// </summary>
    /// <param name="comment">The comment entity to create.</param>
    /// <returns>
    /// A task representing the asynchronous operation.
    /// The task result contains the created comment with generated values populated.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when comment is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when comment already exists (duplicate Id).</exception>
    Task<CommentEntity> CreateAsync(CommentEntity comment);

    /// <summary>
    /// Updates an existing comment in the database.
    /// </summary>
    /// <param name="comment">The comment entity with updated values.</param>
    /// <returns>
    /// A task representing the asynchronous operation.
    /// The task result contains the updated comment entity.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when comment is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when comment does not exist.</exception>
    /// <exception cref="DbUpdateConcurrencyException">Thrown when a concurrency conflict occurs.</exception>
    Task<CommentEntity> UpdateAsync(CommentEntity comment);

    /// <summary>
    /// Deletes a comment by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the comment to delete.</param>
    /// <returns>
    /// A task representing the asynchronous operation.
    /// The task result is true if the comment was deleted, false if not found.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when id is Guid.Empty.</exception>
    Task<bool> DeleteAsync(Guid id);

    /// <summary>
    /// Deletes all comments associated with a specific content item.
    /// </summary>
    /// <param name="contentGuid">The unique identifier of the content item.</param>
    /// <returns>
    /// A task representing the asynchronous operation.
    /// The task result is true if any comments were deleted, false otherwise.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when contentGuid is Guid.Empty.</exception>
    Task<bool> DeleteByContentAsync(Guid contentGuid);

    /// <summary>
    /// Deletes all comments associated with a specific site.
    /// Use with caution - this is a bulk operation.
    /// </summary>
    /// <param name="siteGuid">The unique identifier of the site.</param>
    /// <returns>
    /// A task representing the asynchronous operation.
    /// The task result is true if any comments were deleted, false otherwise.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when siteGuid is Guid.Empty.</exception>
    Task<bool> DeleteBySiteAsync(Guid siteGuid);
}
