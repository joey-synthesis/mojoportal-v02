using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using mojoPortal.Data.EFCore.Context;
using mojoPortal.Data.EFCore.Entities;

namespace mojoPortal.Data.EFCore.Repositories;

/// <summary>
/// Repository implementation for Comment entity operations using EF Core.
/// </summary>
public class CommentRepository : ICommentRepository
{
    private readonly MojoPortalDbContext _context;
    private readonly ILogger<CommentRepository> _logger;

    /// <summary>
    /// Initializes a new instance of the CommentRepository.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when context or logger is null.</exception>
    public CommentRepository(MojoPortalDbContext context, ILogger<CommentRepository> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<CommentEntity?> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Comment ID cannot be empty.", nameof(id));
        }

        try
        {
            _logger.LogDebug("Retrieving comment with ID: {CommentId}", id);

            return await _context.Comments
                .Include(c => c.Parent)
                .Include(c => c.Children)
                .FirstOrDefaultAsync(c => c.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving comment with ID: {CommentId}", id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<CommentEntity>> GetByContentAsync(Guid contentGuid, bool ascending = true)
    {
        if (contentGuid == Guid.Empty)
        {
            throw new ArgumentException("Content GUID cannot be empty.", nameof(contentGuid));
        }

        try
        {
            _logger.LogDebug("Retrieving comments for content: {ContentGuid}, Ascending: {Ascending}",
                contentGuid, ascending);

            var query = _context.Comments
                .Where(c => c.ContentGuid == contentGuid);

            query = ascending
                ? query.OrderBy(c => c.CreatedUtc)
                : query.OrderByDescending(c => c.CreatedUtc);

            return await query.ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving comments for content: {ContentGuid}", contentGuid);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<CommentEntity>> GetByParentAsync(Guid parentGuid, bool ascending = true)
    {
        if (parentGuid == Guid.Empty)
        {
            throw new ArgumentException("Parent GUID cannot be empty.", nameof(parentGuid));
        }

        try
        {
            _logger.LogDebug("Retrieving child comments for parent: {ParentGuid}, Ascending: {Ascending}",
                parentGuid, ascending);

            var query = _context.Comments
                .Where(c => c.ParentGuid == parentGuid);

            query = ascending
                ? query.OrderBy(c => c.CreatedUtc)
                : query.OrderByDescending(c => c.CreatedUtc);

            return await query.ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving child comments for parent: {ParentGuid}", parentGuid);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<int> GetCountAsync(Guid contentGuid, byte? moderationStatus = null)
    {
        if (contentGuid == Guid.Empty)
        {
            throw new ArgumentException("Content GUID cannot be empty.", nameof(contentGuid));
        }

        try
        {
            _logger.LogDebug("Counting comments for content: {ContentGuid}, Status: {ModerationStatus}",
                contentGuid, moderationStatus);

            var query = _context.Comments.Where(c => c.ContentGuid == contentGuid);

            if (moderationStatus.HasValue)
            {
                query = query.Where(c => c.ModerationStatus == moderationStatus.Value);
            }

            return await query.CountAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error counting comments for content: {ContentGuid}", contentGuid);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<CommentEntity> CreateAsync(CommentEntity comment)
    {
        if (comment == null)
        {
            throw new ArgumentNullException(nameof(comment));
        }

        try
        {
            _logger.LogDebug("Creating comment with ID: {CommentId}", comment.Id);

            // Ensure Guid is generated if not set
            if (comment.Id == Guid.Empty)
            {
                comment.Id = Guid.NewGuid();
            }

            // Set timestamps if not already set
            if (comment.CreatedUtc == default)
            {
                comment.CreatedUtc = DateTime.UtcNow;
            }

            if (comment.LastModUtc == default)
            {
                comment.LastModUtc = DateTime.UtcNow;
            }

            await _context.Comments.AddAsync(comment);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully created comment with ID: {CommentId}", comment.Id);

            return comment;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error creating comment with ID: {CommentId}", comment.Id);
            throw new InvalidOperationException("Failed to create comment. It may already exist.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating comment with ID: {CommentId}", comment.Id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<CommentEntity> UpdateAsync(CommentEntity comment)
    {
        if (comment == null)
        {
            throw new ArgumentNullException(nameof(comment));
        }

        try
        {
            _logger.LogDebug("Updating comment with ID: {CommentId}", comment.Id);

            var existingComment = await _context.Comments.FindAsync(comment.Id);

            if (existingComment == null)
            {
                throw new InvalidOperationException($"Comment with ID {comment.Id} not found.");
            }

            // Update timestamp
            comment.LastModUtc = DateTime.UtcNow;

            // Update entity
            _context.Entry(existingComment).CurrentValues.SetValues(comment);

            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully updated comment with ID: {CommentId}", comment.Id);

            return existingComment;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogError(ex, "Concurrency error updating comment with ID: {CommentId}", comment.Id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating comment with ID: {CommentId}", comment.Id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Comment ID cannot be empty.", nameof(id));
        }

        try
        {
            _logger.LogDebug("Deleting comment with ID: {CommentId}", id);

            var comment = await _context.Comments.FindAsync(id);

            if (comment == null)
            {
                _logger.LogWarning("Comment with ID {CommentId} not found for deletion", id);
                return false;
            }

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully deleted comment with ID: {CommentId}", id);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting comment with ID: {CommentId}", id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteByContentAsync(Guid contentGuid)
    {
        if (contentGuid == Guid.Empty)
        {
            throw new ArgumentException("Content GUID cannot be empty.", nameof(contentGuid));
        }

        try
        {
            _logger.LogDebug("Deleting all comments for content: {ContentGuid}", contentGuid);

            var comments = await _context.Comments
                .Where(c => c.ContentGuid == contentGuid)
                .ToListAsync();

            if (!comments.Any())
            {
                _logger.LogInformation("No comments found for content: {ContentGuid}", contentGuid);
                return false;
            }

            _context.Comments.RemoveRange(comments);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully deleted {Count} comments for content: {ContentGuid}",
                comments.Count, contentGuid);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting comments for content: {ContentGuid}", contentGuid);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteBySiteAsync(Guid siteGuid)
    {
        if (siteGuid == Guid.Empty)
        {
            throw new ArgumentException("Site GUID cannot be empty.", nameof(siteGuid));
        }

        try
        {
            _logger.LogWarning("Deleting all comments for site: {SiteGuid} - BULK OPERATION", siteGuid);

            var comments = await _context.Comments
                .Where(c => c.SiteGuid == siteGuid)
                .ToListAsync();

            if (!comments.Any())
            {
                _logger.LogInformation("No comments found for site: {SiteGuid}", siteGuid);
                return false;
            }

            _context.Comments.RemoveRange(comments);
            await _context.SaveChangesAsync();

            _logger.LogWarning("Successfully deleted {Count} comments for site: {SiteGuid}",
                comments.Count, siteGuid);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting comments for site: {SiteGuid}", siteGuid);
            throw;
        }
    }
}
