using Models;

namespace Library.Repository.Interface;

public interface IReportRepository
{
    Task<List<Report>> GetAllReportsAsync();
    Task<Report> CreateReportAsync(Report report);
    Task<Report> GetReportByIdAsync(long reportId);
    Task<List<Report>> GetReportsByUserIdAsync(long userId);
    Task<List<Report>> GetReportsByTargetAsync(string targetType, long targetId);

    Task<List<Report>> GetReportsByDocumentAsync(string targetType, Guid? DocumentId);
    Task<List<Report>> GetReportsByGroupIdAsync(long groupId);
    Task<Report> UpdateReportStatusAsync(long reportId, string status, long handlerId);
    Task<bool> DeleteReportAsync(long reportId);
    Task<List<Report>> GetReportsWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalReportsCountAsync();

    Task<List<Report>> SearchReportsAsync(
      string? reason,
      string? status,
      string? targetType // thêm tham s? l?c type
  );
}