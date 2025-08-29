using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository.Repository;

public class SemesterRepository : ISemesterRepository
{
    private readonly FusContext context;

    public SemesterRepository(FusContext _context)
    {
        context = _context;
    }

    public async Task<List<Semester>> GetAllSemestersAsync()
    {
        try
        {
            return await context.Semesters.ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Semester> GetSemesterByIdAsync(long semesterId)
    {
        try
        {
            return await context.Semesters.FindAsync(semesterId);
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Semester> CreateSemesterAsync(Semester semester)
    {
        try
        {
            if (semester == null) throw new ArgumentNullException(nameof(semester));
            await context.Semesters.AddAsync(semester);
            await context.SaveChangesAsync();
            return semester;
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Semester> UpdateSemesterAsync(Semester semester)
    {
        try
        {
            var existingSemester = await context.Semesters.FindAsync(semester.SemesterId);
            if (existingSemester != null)
            {
                existingSemester.SemesterName = semester.SemesterName;
                existingSemester.Description = semester.Description;
                existingSemester.UpdatedAt = DateTime.Now;
                existingSemester.UpdatedBy = semester.UpdatedBy;
                existingSemester.DeletedBy = semester.DeletedBy;
                existingSemester.IsDeleted = semester.IsDeleted;

                context.Semesters.Update(existingSemester);
                await context.SaveChangesAsync();
                return existingSemester;
            }

            return null;
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task DeleteSemesterAsync(long semesterId, long userId)
    {
        var semesterObj = await context.Semesters.FindAsync(semesterId);
        if (semesterObj == null) throw new KeyNotFoundException($"Semester with ID {semesterId} not found.");

        semesterObj.IsDeleted = true;
        semesterObj.DeletedBy = userId;

        context.Semesters.Update(semesterObj);
        await context.SaveChangesAsync();
    }

    public async Task<Semester?> GetSemesterByNameAsync(string name)
    {
        try
        {
            return await context.Semesters.FirstOrDefaultAsync(m =>
                m.SemesterName.ToLower() == name.ToLower());
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error retrieving major by name: " + ex.Message);
            return null;
        }
    }

    public async Task<List<Semester>> GetSemestersWithPaginationAsync(int offset, int limit)
    {
        return await context.Semesters
            //.Where(m => m.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalSemestersCountAsync()
    {
        return await context.Semesters
            //.Where(m => m.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
            .CountAsync();
    }

    public async Task<List<Semester>> SearchSemestersAsync(string? keyword, bool? isDeleted)
    {
        try
        {
            var query = context.Semesters.AsQueryable();

            if (!string.IsNullOrEmpty(keyword)) query = query.Where(s => s.SemesterName.Contains(keyword));

            if (isDeleted.HasValue) query = query.Where(s => s.IsDeleted == isDeleted.Value);

            return await query.ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception("Error searching semesters: " + e.Message);
        }
    }
}