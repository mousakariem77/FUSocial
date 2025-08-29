using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository.Repository;

public class CampusRepository : ICampusRepository
{
    private readonly FusContext context;

    public CampusRepository(FusContext _context)
    {
        context = _context;
    }

    public async Task<List<Campus>> GetAllCampusesAsync()
    {
        try
        {
            return await context.Campuses.ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Campus> GetCampusByIdAsync(long campusId)
    {
        try
        {
            return await context.Campuses.FindAsync(campusId);
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Campus> CreateCampusAsync(Campus campus)
    {
        try
        {
            if (campus == null) throw new ArgumentNullException(nameof(campus));
            await context.Campuses.AddAsync(campus);
            await context.SaveChangesAsync();
            return campus;
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Campus> UpdateCampusAsync(Campus campus)
    {
        try
        {
            var existingCampus = await context.Campuses.FindAsync(campus.CampusId);
            if (existingCampus != null)
            {
                existingCampus.CampusName = campus.CampusName;
                existingCampus.Address = campus.Address;
                existingCampus.UpdatedAt = DateTime.Now;
                existingCampus.UpdatedBy = campus.UpdatedBy;
                existingCampus.DeletedBy = campus.DeletedBy;
                existingCampus.IsDeleted = campus.IsDeleted;
                context.Campuses.Update(existingCampus);
                await context.SaveChangesAsync();
                return existingCampus;
            }

            return null;
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task DeleteCampusAsync(long campusId, long userId)
    {
        var campusObj = await context.Campuses.FindAsync(campusId);
        if (campusObj == null) throw new KeyNotFoundException($"Campus with ID {campusId} not found.");

        campusObj.IsDeleted = true;
        campusObj.DeletedBy = userId;

        context.Campuses.Update(campusObj);
        await context.SaveChangesAsync();
    }

    public async Task<Campus?> GetCampusByNameAsync(string name)
    {
        try
        {
            return await context.Campuses.FirstOrDefaultAsync(c =>
                c.CampusName.ToLower() == name.ToLower());
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error retrieving campus by name: " + ex.Message);
            return null;
        }
    }

    public async Task<List<Campus>> GetCampusesWithPaginationAsync(int offset, int limit)
    {
        return await context.Campuses
            //.Where(c => c.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalCampusesCountAsync()
    {
        return await context.Campuses
            //.Where(c => c.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
            .CountAsync();
    }

    public async Task<List<Campus>> SearchCampusesAsync(string? keyword, bool? isDeleted)
    {
        try
        {
            var query = context.Campuses.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword)) query = query.Where(c => c.CampusName.Contains(keyword));

            if (isDeleted.HasValue) query = query.Where(c => c.IsDeleted == isDeleted.Value);

            return await query.ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception("Error while searching campuses: " + e.Message);
        }
    }
}