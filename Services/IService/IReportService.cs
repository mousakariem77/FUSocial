using Models;

namespace Services.IService;

public interface IReportService
{
    Task<List<Report>> GetAllReportsService();
    Task<Report> CreateReportAsync(Report report);
    Task<Report> GetReportByIdAsync(long reportId);
    Task<List<Report>> GetReportsByUserIdAsync(long userId);
    Task<List<Report>> GetReportsByTargetAsync(string targetType, long targetId);
    Task<List<Report>> GetReportsByGroupIdAsync(long groupId);
    Task<Report> UpdateReportStatusAsync(long reportId, string status, long handlerId);
    Task<bool> DeleteReportAsync(long reportId);

    // Generic method for checking if a user has reported a specific target
    Task<bool> CheckIfUserReportedTargetAsync(long userId, string targetType, long targetId);

    Task<bool> CheckIfUserReportedDocumentAsync(long userId, string targetType, Guid? DocumentId);

    Task<List<Report>> GetReportsWithPaginationService(int offset, int limit);
    Task<int> GetTotalReportsCountService();

    Task<List<Report>> GetAllReportsAsync();

    Task<List<Report>> SearchReportsAsync(string? reason, string? status, string? targetType);
}