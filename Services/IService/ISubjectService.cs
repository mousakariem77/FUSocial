using Models;

namespace Services.IService;

public interface ISubjectService
{
    Task<List<Subject>> GetAllSubjectsService();
    Task<List<Subject>> GetSubjectsByMajorAndSemesterService(long majorId, long semesterId);
    Task<Subject> GetSubjectByIdService(long subjectId);
    Task<Subject> CreateSubjectService(Subject subject);
    Task<Subject> UpdateSubjectService(Subject subject);
    Task DeleteSubjectService(long subjectId, long userId);
    Task<List<Subject>> GetSubjectsByMajorAndSemesterForDocumentService(long majorId, long semesterId);
    Task<Subject> GetSubjectByNameService(string name);
    Task<List<Subject>> GetSubjectsWithPaginationService(int offset, int limit);
    Task<int> GetTotalSubjectsCountService();

    Task<List<Subject>> SearchSubjectsService(string? keyword, bool? isDeleted);
}