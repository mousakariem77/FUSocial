using Models;

namespace Library.Repository.Interface;

public interface ISubjectRepository
{
    Task<List<Subject>> GetAllSubjectsAsync();
    Task<List<Subject>> GetSubjectsByMajorAndSemesterAsync(long majorId, long semesterId);
    Task<Subject> GetSubjectByIdAsync(long subjectId);
    Task<Subject> CreateSubjectAsync(Subject subject);
    Task<Subject> UpdateSubjectAsync(Subject subject);
    Task DeleteSubjectAsync(long subjectId, long userId);
    Task<List<Subject>> GetSubjectsByMajorAndSemesterForDocumentAsync(long majorId, long semesterId);
    Task<Subject> GetSubjectByNameAsync(string name);
    Task<List<Subject>> GetSubjectsWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalSubjectsCountAsync();

    Task<List<Subject>> SearchSubjectsAsync(string? keyword, bool? isDeleted);
}