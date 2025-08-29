using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository.Repository;

public class ReportRepository : IReportRepository
{
    private readonly FusContext _context;

    public ReportRepository(FusContext context)
    {
        _context = context;
    }

    public async Task<List<Report>> GetAllReportsAsync()
    {
        try
        {
            return await _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.Handler)
                .Include(r => r.Group)
                .Include(r => r.Document)
                .Where(r => r.IsDeleted == false || r.IsDeleted == null)
                .ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }
    
    public async Task<List<Report>> SearchReport(string keyword)
    {
        try
        {
            return await _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.Handler)
                .Include(r => r.Group)
                .Include(r => r.Document)
                .Where(r => r.IsDeleted == false || r.IsDeleted == null &&  r.Reason.Contains(keyword))
                .ToListAsync();
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }


    public async Task<Report> CreateReportAsync(Report report)
    {
        try
        {
            if (report == null)
                throw new ArgumentNullException(nameof(report));

            bool isDuplicate;

            if (report.TargetType == "Document" && report.DocumentId.HasValue)
            {
                // Check trùng lặp cho Document theo DocumentId
                isDuplicate = await _context.Reports.AnyAsync(r =>
                    r.ReporterId == report.ReporterId &&
                    r.TargetType == report.TargetType &&
                    r.DocumentId == report.DocumentId &&
                    r.IsDeleted == false
                );
            }
            else
            {
                // Check trùng lặp cho User, Group, Post...
                isDuplicate = await _context.Reports.AnyAsync(r =>
                    r.ReporterId == report.ReporterId &&
                    r.TargetType == report.TargetType &&
                    r.TargetId == report.TargetId &&
                    ((r.GroupId == null && report.GroupId == null) ||
                     (r.GroupId != null && r.GroupId == report.GroupId)) &&
                    r.IsDeleted == false
                );
            }

            if (isDuplicate) throw new InvalidOperationException("You have already reported this user.");

            // Set default values
            report.CreatedAt = DateTime.UtcNow;
            report.UpdatedAt = DateTime.UtcNow;
            report.Status = "pending";
            report.IsDeleted = false;

            await _context.Reports.AddAsync(report);
            await _context.SaveChangesAsync();

            return report;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating report: {ex.Message}");
            Console.WriteLine($"Inner exception: {ex.InnerException?.Message}");
            throw;
        }
    }

    public async Task<Report> GetReportByIdAsync(long reportId)
    {
        try
        {
            var report = await _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.Handler)
                .Include(r => r.Group)
                .Include(r => r.Document)
                .FirstOrDefaultAsync(r => r.ReportId == reportId &&
                                          (r.IsDeleted == null || r.IsDeleted == false));

            if (report == null)
                return null;


            if (report.Status != "Read")
            {
                report.Status = "Read";
                report.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return report;
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving report with ID {reportId}: {ex.Message}");
            throw new InvalidOperationException($"Failed to retrieve report with ID {reportId}", ex);
        }
    }


    public async Task<List<Report>> GetReportsByUserIdAsync(long userId)
    {
        try
        {
            return await _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.Handler)
                .Include(r => r.Group)
                .Where(r => r.ReporterId == userId && !r.IsDeleted.GetValueOrDefault())
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving reports by user: {ex.Message}");
            throw;
        }
    }

    public async Task<List<Report>> GetReportsByTargetAsync(string targetType, long targetId)
    {
        try
        {
            return await _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.Handler)
                .Include(r => r.Group)
                .Where(r => r.TargetType == targetType &&
                            r.TargetId == targetId &&
                            !(r.IsDeleted ?? false))
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving reports by target: {ex.Message}");
            throw;
        }
    }

    public async Task<List<Report>> GetReportsByDocumentAsync(string targetType,Guid? DocumentId)
    {
        try
        {
            return await _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.Handler)
                .Include(r => r.Group)
                .Where(r => r.TargetType == targetType &&
                            r.DocumentId == DocumentId &&
                            !(r.IsDeleted ?? false))
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving reports by document: {ex.Message}");
            throw;
        }
    }


    public async Task<List<Report>> GetReportsByGroupIdAsync(long groupId)
    {
        try
        {
            return await _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.Handler)
                .Include(r => r.Group)
                .Where(r => r.GroupId == groupId && !r.IsDeleted.GetValueOrDefault())
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving reports by group: {ex.Message}");
            throw;
        }
    }

    public async Task<Report> UpdateReportStatusAsync(long reportId, string status, long handlerId)
    {
        try
        {
            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.ReportId == reportId && !r.IsDeleted.GetValueOrDefault());

            if (report == null)
                return null;

            report.Status = status;
            report.HandlerId = handlerId;
            report.UpdatedAt = DateTime.UtcNow;
            report.UpdatedBy = handlerId;

            await _context.SaveChangesAsync();
            return report;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating report status: {ex.Message}");
            throw;
        }
    }

    public async Task<bool> DeleteReportAsync(long reportId)
    {
        try
        {
            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.ReportId == reportId);

            if (report == null)
                return false;

            report.IsDeleted = true;
            report.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error deleting report: {ex.Message}");
            throw;
        }
    }

    public async Task<List<Report>> GetReportsWithPaginationAsync(int offset, int limit)
    {
        return await _context.Reports
            //.Where(r => r.IsDeleted == false)  // N?u c?n l?c
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalReportsCountAsync()
    {
        return await _context.Reports
            //.Where(r => r.IsDeleted == false)  // N?u c?n l?c
            .CountAsync();
    }

    public async Task<List<Report>> SearchReportsAsync(
     string? reason,
     string? status,
     string? targetType // thêm tham số lọc type
 )
    {
        try
        {
            var query = _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.Handler)
                .Include(r => r.Group)
                .Include(r => r.Document)
                .Where(r => r.IsDeleted == false || r.IsDeleted == null)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(r => r.Status == status);

            if (!string.IsNullOrWhiteSpace(reason))
            {
                var loweredKeyword = reason.ToLower();
                query = query.Where(r => r.Reason != null &&
                    EF.Functions.Like(
                        EF.Functions.Collate(r.Reason.ToLower(), "SQL_Latin1_General_Cp1253_CI_AI"),
                        $"%{loweredKeyword}%"));
            }


            if (!string.IsNullOrWhiteSpace(targetType))
                query = query.Where(r => r.TargetType == targetType);

            return await query
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            throw new Exception($"Error searching reports: {ex.Message}");
        }
    }


}