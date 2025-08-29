using Library.Repository.Interface;
using Models;
using Services.IService;

namespace Services.Service;

public class SubjectService : ISubjectService
{
    private readonly ISubjectRepository _subjectRepository;

    public SubjectService(ISubjectRepository subjectRepository)
    {
        _subjectRepository = subjectRepository;
    }

    public async Task<List<Subject>> GetAllSubjectsService()
    {
        try
        {
            var subjects = await _subjectRepository.GetAllSubjectsAsync();
            return subjects;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting subject list! {e.Message}");
        }
    }

    public async Task<List<Subject>> GetSubjectsByMajorAndSemesterService(long majorId, long semesterId)
    {
        try
        {
            var subjects = await _subjectRepository.GetSubjectsByMajorAndSemesterAsync(majorId, semesterId);
            return subjects;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting subject list by major and semester! {e.Message}");
        }
    }

    public async Task<List<Subject>> GetSubjectsByMajorAndSemesterForDocumentService(long majorId, long semesterId)
    {
        try
        {
            var subjects = await _subjectRepository.GetSubjectsByMajorAndSemesterForDocumentAsync(majorId, semesterId);
            return subjects;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting subject list by major and semester for document! {e.Message}");
        }
    }

    public async Task<Subject> GetSubjectByIdService(long subjectId)
    {
        try
        {
            var subject = await _subjectRepository.GetSubjectByIdAsync(subjectId);
            return subject;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while finding subject by Id! {e.Message}");
        }
    }

    public async Task<Subject> CreateSubjectService(Subject subject)
    {
        try
        {
            var newSubject = await _subjectRepository.CreateSubjectAsync(subject);
            return newSubject;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while creating subject! {e.Message}");
        }
    }

    public async Task<Subject> UpdateSubjectService(Subject subject)
    {
        try
        {
            var updateSubject = await _subjectRepository.UpdateSubjectAsync(subject);
            return updateSubject;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while updating subject! {e.Message}");
        }
    }

    public async Task DeleteSubjectService(long subjectId, long userId)
    {
        try
        {
            await _subjectRepository.DeleteSubjectAsync(subjectId, userId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while deleting subject! {e.Message}");
        }
    }

    public async Task<Subject> GetSubjectByNameService(string subjectName)
    {
        try
        {
            var subject = await _subjectRepository.GetSubjectByNameAsync(subjectName);
            return subject;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while finding subject by name! {e.Message}");
        }
    }

    public async Task<List<Subject>> GetSubjectsWithPaginationService(int offset, int limit)
    {
        try
        {
            var subjects = await _subjectRepository.GetSubjectsWithPaginationAsync(offset, limit);
            return subjects;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating subject list! {e.Message}");
        }
    }

    public async Task<int> GetTotalSubjectsCountService()
    {
        try
        {
            var totalCount = await _subjectRepository.GetTotalSubjectsCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total subjects! {e.Message}");
        }
    }

    public async Task<List<Subject>> SearchSubjectsService(string? keyword, bool? isDeleted)
    {
        try
        {
            var subjects = await _subjectRepository.SearchSubjectsAsync(keyword, isDeleted);
            return subjects;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while searching subjects! {e.Message}");
        }
    }
}