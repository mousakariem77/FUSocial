using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;
using Services.IService;

namespace Services.Service;

public class DocumentService : IDocumentService
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ILogger<DocumentService> _logger;


    public DocumentService(IDocumentRepository documentRepository, ILogger<DocumentService> logger)
    {
        _documentRepository = documentRepository;
        _logger = logger;
    }

    public async Task<List<Document>> GetAllDocumentsService()
    {
        try
        {
            var documents = await _documentRepository.GetAllDocumentsAsync();
            return documents;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting document list! {e.Message}");
        }
    }

    public async Task<Document> GetDocumentByIdService(Guid documentId)

    {
        try
        {
            var document = await _documentRepository.GetDocumentByIdAsync(documentId);
            return document;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while finding document by Id! {e.Message}");
        }
    }

    public async Task<Document> CreateDocumentService(Document document)
    {
        try
        {
            _logger.LogInformation("Starting to save document to database");

            // Null check
            if (document == null) throw new ArgumentNullException(nameof(document));

            // Detailed logging for debugging
            _logger.LogDebug("Document data: {@Document}", new
            {
                document.Title,
                document.Description,
                document.SubjectId,
                document.UserId,
                document.FilePath,
                document.Visibility
            });

            // Use repository method instead of direct DbSet access
            var createdDocument = await _documentRepository.CreateDocumentAsync(document);

            _logger.LogInformation("Successfully saved document with ID: {Id}", createdDocument.DocumentId);
            return createdDocument;
        }
        catch (DbUpdateException dbEx)
        {
            _logger.LogError(dbEx, "Database update error while creating document: {Message}, Inner: {InnerMessage}",
                dbEx.Message, dbEx.InnerException?.Message);
            throw new Exception($"Error while creating document! {dbEx.Message}", dbEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DocumentService.CreateDocumentService: {Message}", ex.Message);
            throw new Exception($"Error while creating document! {ex.Message}", ex);
        }
    }


    //public async Task<Document> CreateDocumentService(Document document)
    //{
    //    try
    //    {
    //        // Add validation logic here before passing to repository
    //        if (document == null)
    //            throw new ArgumentNullException(nameof(document));

    //        // Additional validation can be added here

    //        var newDocument = await _documentRepository.CreateDocumentAsync(document);
    //        return newDocument;
    //    }
    //    catch (Exception e)
    //    {
    //        Console.WriteLine($"DocumentService error: {e.Message}");
    //        if (e.InnerException != null)
    //            Console.WriteLine($"Inner exception: {e.InnerException.Message}");

    //        throw; // Rethrow to maintain the original exception stack trace
    //    }
    //}
    public async Task<Document> UpdateDocumentService(Document document)
    {
        try
        {
            var updateDocument = await _documentRepository.UpdateDocumentAsync(document);
            return updateDocument;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while updating document");
            throw new Exception("Error while updating document! " + e.Message, e); // ✅ giữ lại InnerException
        }
    }

    public async Task DeleteDocumentService(Guid documentId, long userId)
    {
        try
        {
            await _documentRepository.DeleteDocumentAsync(documentId, userId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while deleting document! {e.Message}");
        }
    }

    public async Task<List<Document>> GetDocumentsBySubjectService(long subjectId)
    {
        try
        {
            var documents = await _documentRepository.GetDocumentsBySubjectAsync(subjectId);
            return documents;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting document list by subject! {e.Message}");
        }
    }

    public async Task<List<Document>> SearchDocumentsService(
        string? keyword,
        string? visibilityFilter = null,
        string? statusFilter = null,
        long? subjectId = null,
        bool? isDeleted = false
    )
    {
        try
        {
            var results = await _documentRepository.SearchDocumentsAsync(
                keyword, visibilityFilter, statusFilter, subjectId, isDeleted
            );
            return results;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while searching documents! {e.Message}");
        }
    }


    public async Task<List<Document>> GetDocumentsWithPaginationService(int offset, int limit)
    {
        try
        {
            var documents = await _documentRepository.GetDocumentsWithPaginationAsync(offset, limit);
            return documents;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating document list! {e.Message}");
        }
    }

    public async Task<int> GetTotalDocumentsCountService()
    {
        try
        {
            var totalCount = await _documentRepository.GetTotalDocumentsCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total documents! {e.Message}");
        }
    }
}