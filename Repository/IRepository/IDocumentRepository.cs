using Models;

namespace Library.Repository.Interface;

public interface IDocumentRepository
{
    Task<List<Document>> GetAllDocumentsAsync();
    Task<Document> GetDocumentByIdAsync(Guid documentId);
    Task<Document> CreateDocumentAsync(Document document);
    Task<Document> UpdateDocumentAsync(Document document);
    Task DeleteDocumentAsync(Guid documentId, long userId);
    Task<List<Document>> GetDocumentsBySubjectAsync(long subjectId);

    Task<List<Document>> GetDocumentsWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalDocumentsCountAsync();

    Task<List<Document>> SearchDocumentsAsync(
        string? keyword,
        string? visibilityFilter = null,
        string? statusFilter = null,
        long? subjectId = null,
        bool? isDeleted = false
    );
}