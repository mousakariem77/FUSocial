using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;

namespace Repository.Repository;

public class DocumentRepository : IDocumentRepository
{
    private readonly FusContext _context;
    private readonly ILogger<DocumentRepository> _logger;


    public DocumentRepository(FusContext context, ILogger<DocumentRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Document>> GetAllDocumentsAsync()
    {
        try
        {
            return await _context.Documents
                .Where(d => d.IsDeleted == false)
                .Include(d => d.Subject)
                .ThenInclude(s => s.Major)
                .Include(d => d.Subject)
                .ThenInclude(s => s.Semester)
                .Include(d => d.User)
                .ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Document> GetDocumentByIdAsync(Guid documentId)
    {
        try
        {
            return await _context.Documents
                .Include(d => d.Subject)
                .ThenInclude(s => s.Major)
                .Include(d => d.Subject)
                .ThenInclude(s => s.Semester)
                .Include(d => d.User)
                .Include(d => d.UpdatedByNavigation)
                .FirstOrDefaultAsync(d => d.DocumentId == documentId);
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }


    public async Task<Document> CreateDocumentAsync(Document document)
    {
        try
        {
            if (document == null) throw new ArgumentNullException(nameof(document));

            // Log document information before saving
            _logger.LogInformation("Preparing to save document: {@Document}", document);

            await _context.Documents.AddAsync(document);
            await _context.SaveChangesAsync();
            return document;
        }
        catch (DbUpdateException dbEx)
        {
            // Detailed logging for Entity Framework errors
            _logger.LogError(dbEx, "Entity Framework error when saving document: {Message}", dbEx.Message);

            if (dbEx.InnerException != null)
                _logger.LogError(dbEx.InnerException, "Inner exception details: {Message}",
                    dbEx.InnerException.Message);

            // Pass the original exception to preserve stack trace
            throw new Exception(
                "An error occurred while saving the entity changes. See the inner exception for details.", dbEx);
        }
        catch (Exception e)
        {
            // Log and re-throw exception with full information
            _logger.LogError(e, "Unknown error when saving document: {Message}", e.Message);

            // Important: Pass original exception to preserve stack trace
            throw new Exception($"Error when saving document: {e.Message}", e);
        }
    }


    public async Task<Document> UpdateDocumentAsync(Document document)
    {
        try
        {
            var existingDocument = await _context.Documents.FindAsync(document.DocumentId);
            if (existingDocument != null)
            {
                existingDocument.Title = document.Title;
                existingDocument.SubjectId = document.SubjectId;
                existingDocument.FilePath = document.FilePath ?? existingDocument.FilePath;
                existingDocument.UpdatedAt = DateTime.Now;

                // ✅ Log updated information
                Console.WriteLine($"[UPDATE] DocumentId: {existingDocument.DocumentId}");
                Console.WriteLine($"Title: {existingDocument.Title}");
                Console.WriteLine($"SubjectId: {existingDocument.SubjectId}");
                Console.WriteLine($"FilePath: {existingDocument.FilePath}");
                Console.WriteLine($"UpdatedAt: {existingDocument.UpdatedAt}");

                _context.Documents.Update(existingDocument);
                await _context.SaveChangesAsync();
                return existingDocument;
            }

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error when updating Document: {e.Message}");
            Console.WriteLine($"Inner exception details: {e.InnerException?.Message}");
            throw new Exception($"Error while updating document! {e.Message}", e);
        }
    }


    public async Task DeleteDocumentAsync(Guid documentId, long userId)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null) throw new KeyNotFoundException($"Document with ID {documentId} not found.");

        document.IsDeleted = true;
        document.DeletedBy = userId;

        _context.Documents.Update(document);
        await _context.SaveChangesAsync();
    }


    public async Task<List<Document>> GetDocumentsBySubjectAsync(long subjectId)

    {
        try
        {
            return await _context.Documents
                .Include(d => d.Subject)
                .ThenInclude(s => s.Major)
                .Include(d => d.Subject)
                .ThenInclude(s => s.Semester)
                .Include(d => d.User)
                .Where(d => d.SubjectId == subjectId)
                .ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception($"Error when getting document list by subject! {e.Message}");
        }
    }

    public async Task<List<Document>> SearchDocumentsAsync(
        string? keyword,
        string? visibilityFilter = null,
        string? statusFilter = null,
        long? subjectId = null, // ✅ Add subjectId parameter
        bool? isDeleted = false
    )
    {
        try
        {
            var query = _context.Documents
                .Include(d => d.Subject).ThenInclude(s => s.Major)
                .Include(d => d.Subject).ThenInclude(s => s.Semester)
                .Include(d => d.User)
                .AsQueryable();

            // Filter by keyword
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.ToLower();
                query = query.Where(d =>
                    d.Title.ToLower().Contains(keyword) ||
                    d.Description.ToLower().Contains(keyword));
            }

            // Filter by visibility
            if (!string.IsNullOrWhiteSpace(visibilityFilter))
                query = query.Where(d => d.Visibility.ToLower() == visibilityFilter.ToLower());

            // Filter by status
            if (!string.IsNullOrWhiteSpace(statusFilter))
                query = query.Where(d => d.Status.ToLower() == statusFilter.ToLower());

            // ✅ Filter by SubjectId
            if (subjectId.HasValue)
                query = query.Where(d => d.SubjectId == subjectId.Value);

            // Filter by IsDeleted
            if (isDeleted != null)
                query = query.Where(d => d.IsDeleted == isDeleted);

            return await query.ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception($"Error when searching documents! {e.Message}");
        }
    }


    public async Task<List<Document>> GetDocumentsWithPaginationAsync(int offset, int limit)
    {
        return await _context.Documents
            //.Where(m => m.IsDeleted == false) // Filter by `IsDeleted` if needed
            .Include(p => p.User)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalDocumentsCountAsync()
    {
        return await _context.Documents
            //.Where(m => m.IsDeleted == false)  // Filter by `IsDeleted` if needed
            .CountAsync();
    }
}