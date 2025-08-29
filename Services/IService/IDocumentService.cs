using Models;

namespace Services.IService;

public interface IDocumentService
{
    Task<List<Document>> GetAllDocumentsService();
    Task<Document> GetDocumentByIdService(Guid documentId);
    Task<Document> CreateDocumentService(Document document);
    Task<Document> UpdateDocumentService(Document document);
    Task DeleteDocumentService(Guid documentId, long userId);
    Task<List<Document>> GetDocumentsBySubjectService(long subjectId);

    Task<List<Document>> SearchDocumentsService(
        string? keyword,
        string? visibilityFilter = null,
        string? statusFilter = null,
        long? subjectId = null,
        bool? isDeleted = false
    );

    Task<List<Document>> GetDocumentsWithPaginationService(int offset, int limit);
    Task<int> GetTotalDocumentsCountService();
}