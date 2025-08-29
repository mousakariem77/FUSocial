using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository.Repository;

public class SubjectRepository : ISubjectRepository
{
    private readonly FusContext context;

    public SubjectRepository(FusContext _context)
    {
        context = _context;
    }


    public async Task<List<Subject>> GetSubjectsByMajorAndSemesterAsync(long majorId, long semesterId)
    {
        try
        {
            return await context.Subjects
                .Include(s => s.Major)
                .Include(s => s.Semester)
                .Where(s => s.MajorId == majorId && s.SemesterId == semesterId)
                .ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<List<Subject>> GetSubjectsByMajorAndSemesterForDocumentAsync(long majorId, long semesterId)
    {
        try
        {
            return await context.Subjects
                .Where(s => s.MajorId == majorId && s.SemesterId == semesterId)
                .ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<List<Subject>> GetAllSubjectsAsync()
    {
        try
        {
            return await context.Subjects
                .Include(s => s.Major)
                .Include(s => s.Semester)
                .ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Subject> GetSubjectByIdAsync(long subjectId)
    {
        try
        {
            return await context.Subjects
                .Include(s => s.Major)
                .Include(s => s.Semester)
                .FirstOrDefaultAsync(s => s.SubjectId == subjectId);
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Subject> CreateSubjectAsync(Subject subject)
    {
        try
        {
            if (subject == null) throw new ArgumentNullException(nameof(subject));
            await context.Subjects.AddAsync(subject);
            await context.SaveChangesAsync();
            return subject;
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Subject> UpdateSubjectAsync(Subject subject)
    {
        try
        {
            var existingSubject = await context.Subjects.FindAsync(subject.SubjectId);
            if (existingSubject != null)
            {
                existingSubject.SubjectName = subject.SubjectName;
                existingSubject.MajorId = subject.MajorId;
                existingSubject.SemesterId = subject.SemesterId;
                existingSubject.UpdatedAt = DateTime.Now;
                existingSubject.UpdatedBy = subject.UpdatedBy;
                existingSubject.DeletedBy = subject.DeletedBy;
                existingSubject.IsDeleted = subject.IsDeleted;

                // Update other properties as needed

                context.Subjects.Update(existingSubject);
                await context.SaveChangesAsync();
                return existingSubject;
            }

            return null;
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task DeleteSubjectAsync(long subjectId, long userId)
    {
        var subjectObj = await context.Subjects.FindAsync(subjectId);
        if (subjectObj == null) throw new KeyNotFoundException($"Subject with ID {subjectId} not found.");

        subjectObj.IsDeleted = true;
        subjectObj.DeletedBy = userId;

        context.Subjects.Update(subjectObj);
        await context.SaveChangesAsync();
    }

    public async Task<Subject?> GetSubjectByNameAsync(string name)
    {
        try
        {
            return await context.Subjects.FirstOrDefaultAsync(m =>
                m.SubjectName.ToLower() == name.ToLower());
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error retrieving major by name: " + ex.Message);
            return null;
        }
    }

    public async Task<List<Subject>> GetSubjectsWithPaginationAsync(int offset, int limit)
    {
        return await context.Subjects
            //.Where(m => m.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
            .Include(s => s.Major)
            .Include(s => s.Semester)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalSubjectsCountAsync()
    {
        return await context.Subjects
            //.Where(m => m.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
            .CountAsync();
    }

    public async Task<List<Subject>> SearchSubjectsAsync(string? keyword, bool? isDeleted)
    {
        try
        {
            var query = context.Subjects
                .Include(s => s.Major)
                .Include(s => s.Semester)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
                query = query.Where(s => s.SubjectName.ToLower().Contains(keyword.ToLower()));

            if (isDeleted.HasValue) query = query.Where(s => s.IsDeleted == isDeleted);

            return await query.ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception("Error while searching subjects: " + e.Message);
        }
    }
}