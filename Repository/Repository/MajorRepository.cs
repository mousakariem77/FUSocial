using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository.Repository;

public class MajorRepository : IMajorRepository
{
    private readonly FusContext context;

    public MajorRepository(FusContext _context)
    {
        context = _context;
    }

    public async Task<List<Major>> GetAllMajorsAsync()
    {
        try
        {
            return await context.Majors.ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Major> GetMajorByIdAsync(long majorId)
    {
        try
        {
            return await context.Majors.FindAsync(majorId);
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Major> CreateMajorAsync(Major major)
    {
        try
        {
            if (major == null) throw new ArgumentNullException(nameof(major));
            await context.Majors.AddAsync(major);
            await context.SaveChangesAsync();
            return major;
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Major> UpdateMajorAsync(Major major)
    {
        try
        {
            var existingMajor = await context.Majors.FindAsync(major.MajorId);
            if (existingMajor != null)
            {
                existingMajor.MajorName = major.MajorName;
                existingMajor.Description = major.Description;
                existingMajor.UpdatedAt = DateTime.Now;
                existingMajor.UpdatedBy = major.UpdatedBy;
                existingMajor.DeletedBy = major.DeletedBy;
                existingMajor.IsDeleted = major.IsDeleted;
                context.Majors.Update(existingMajor);
                await context.SaveChangesAsync();
                return existingMajor;
            }

            return null;
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task DeleteMajorAsync(long majorId, long userId)
    {
        var majorObj = await context.Majors.FindAsync(majorId);
        if (majorObj == null) throw new KeyNotFoundException($"Major with ID {majorId} not found.");

        majorObj.IsDeleted = true;
        majorObj.DeletedBy = userId;

        context.Majors.Update(majorObj);
        await context.SaveChangesAsync();
    }


    public async Task<Major?> GetMajorByNameAsync(string name)
    {
        try
        {
            return await context.Majors.FirstOrDefaultAsync(m =>
                m.MajorName.ToLower() == name.ToLower());
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error retrieving major by name: " + ex.Message);
            return null;
        }
    }

    public async Task<List<Major>> GetMajorsWithPaginationAsync(int offset, int limit)
    {
        return await context.Majors
            //.Where(m => m.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalMajorsCountAsync()
    {
        return await context.Majors
            //.Where(m => m.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
            .CountAsync();
    }

    public async Task<List<Major>> SearchAndFilterMajorsAsync(string? searchTerm, bool? isDeleted)
    {
        try
        {
            var query = context.Majors.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
                query = query.Where(m => m.MajorName.ToLower().Contains(searchTerm.ToLower()));

            if (isDeleted.HasValue) query = query.Where(m => m.IsDeleted == isDeleted.Value);

            return await query.ToListAsync();
        }
        catch (Exception ex)
        {
            throw new Exception("Error searching and filtering majors: " + ex.Message);
        }
    }
}