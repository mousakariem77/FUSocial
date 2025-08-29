using Library.Repository.Interface;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class ReportService : IReportService
{
    private readonly ILogger<ReportService> _logger;
    private readonly IReportRepository _reportRepository;
    private readonly ISmtpService _smtpService;
    private readonly IUserRepository _userRepository; // Để lấy thông tin user

    public ReportService(IReportRepository reportRepository, ILogger<ReportService> logger,
        ISmtpService smtpService, IUserRepository userRepository)
    {
        _reportRepository = reportRepository;
        _logger = logger;
        _smtpService = smtpService;
        _userRepository = userRepository;
    }

    public async Task<List<Report>> GetAllReportsService()
    {
        try
        {
            var reports = await _reportRepository.GetAllReportsAsync();
            return reports;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting report list! {e.Message}");
        }
    }

    public async Task<Report> CreateReportAsync(Report report)
    {
        try
        {
            var newReport = await _reportRepository.CreateReportAsync(report);

            // Gửi email thông báo cho người dùng
            if (newReport != null) await SendReportSubmissionEmail(newReport);

            return newReport;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Lỗi khi tạo report với ID {ReportId}.", report.ReportId);
            throw;
        }
    }

    public async Task<Report> GetReportByIdAsync(long reportId)
    {
        return await _reportRepository.GetReportByIdAsync(reportId);
    }

    public async Task<List<Report>> GetReportsByUserIdAsync(long userId)
    {
        return await _reportRepository.GetReportsByUserIdAsync(userId);
    }

    public async Task<List<Report>> GetReportsByTargetAsync(string targetType, long targetId)
    {
        return await _reportRepository.GetReportsByTargetAsync(targetType, targetId);
    }

    public async Task<List<Report>> GetReportsByGroupIdAsync(long groupId)
    {
        return await _reportRepository.GetReportsByGroupIdAsync(groupId);
    }

    public async Task<Report> UpdateReportStatusAsync(long reportId, string status, long handlerId)
    {
        try
        {
            var updatedReport = await _reportRepository.UpdateReportStatusAsync(reportId, status, handlerId);

            // Gửi email thông báo cập nhật trạng thái
            if (updatedReport != null) await SendReportStatusUpdateEmail(updatedReport, status);

            return updatedReport;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Lỗi khi cập nhật trạng thái report với ID {ReportId}.", reportId);
            throw;
        }
    }

    public async Task<bool> DeleteReportAsync(long reportId)
    {
        return await _reportRepository.DeleteReportAsync(reportId);
    }

    public async Task<bool> CheckIfUserReportedTargetAsync(long userId, string targetType, long targetId)
    {
        var reports = await _reportRepository.GetReportsByTargetAsync(targetType, targetId);
        return reports.Any(r => r.ReporterId == userId && !r.IsDeleted.GetValueOrDefault());
    }

    public async Task<bool> CheckIfUserReportedDocumentAsync(long userId, string targetType , Guid? DocumentId)
    {
        var reports = await _reportRepository.GetReportsByDocumentAsync(targetType, DocumentId);
        return reports.Any(r => r.ReporterId == userId && !r.IsDeleted.GetValueOrDefault());
    }


    public async Task<List<Report>> GetReportsWithPaginationService(int offset, int limit)
    {
        try
        {
            var reports = await _reportRepository.GetReportsWithPaginationAsync(offset, limit);
            return reports;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating user report list! {e.Message}");
        }
    }

    public async Task<int> GetTotalReportsCountService()
    {
        try
        {
            var totalCount = await _reportRepository.GetTotalReportsCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total user reports! {e.Message}");
        }
    }

    public async Task<List<Report>> GetAllReportsAsync()
    {
        return await _reportRepository.GetAllReportsAsync();
    }

    private async Task SendReportSubmissionEmail(Report report)
    {
        try
        {
            // Lấy thông tin user đã submit report
            var user = await _userRepository.GetUserByIdAsync(Convert.ToInt32(report.ReporterId));
            if (user == null)
            {
                _logger.LogWarning("Không tìm thấy user với ID {UserId} khi gửi email thông báo report.",
                    report.ReporterId);
                return;
            }

            var subject = "Report Submitted Successfully / Báo cáo đã được gửi thành công";

            var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""utf-8"">
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: #F44336; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 20px; border: 1px solid #ddd; }}
                    .report-info {{ background: white; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #F44336; }}
                    .status-box {{ background: #fff8e1; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #FFC107; }}
                    .next-steps {{ background: #e3f2fd; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #2196F3; }}
                    .footer {{ background: #333; color: white; padding: 15px; text-align: center; border-radius: 0 0 5px 5px; font-size: 12px; }}
                    .highlight {{ color: #F44336; font-weight: bold; }}
                    .report-id {{ font-size: 18px; font-weight: bold; background: #ffebee; padding: 8px; border-radius: 4px; display: inline-block; }}
                </style>
            </head>
            <body>
                <div class=""container"">
                    <div class=""header"">
                        <h1>📋 Report Submitted</h1>
                        <h2>📋 Báo cáo đã được gửi</h2>
                    </div>
                    
                    <div class=""content"">
                        <h3>Hello {user.FullName ?? user.Username},</h3>
                        <p>Thank you for submitting your report. We have <span class=""highlight"">successfully received</span> your submission.</p>
                        
                        <h3>Xin chào {user.FullName ?? user.Username},</h3>
                        <p>Cảm ơn bạn đã gửi báo cáo. Chúng tôi đã <span class=""highlight"">nhận được thành công</span> báo cáo của bạn.</p>
                        
                        <div class=""report-info"">
                            <h4>📋 Report Details / Chi tiết báo cáo:</h4>
                            <p><strong>Report Type / Loại báo cáo:</strong> {report.TargetType}</p>
                            <p><strong>Reason / Lý do:</strong> {report.Reason}</p>
                            <p><strong>Submission Date / Ngày gửi:</strong> {DateTime.UtcNow:dd/MM/yyyy HH:mm} (UTC)</p>
                        </div>
                        
                        <div class=""status-box"">
                            <h4>⏳ Current Status / Trạng thái hiện tại:</h4>
                            <p><strong>🔍 PENDING REVIEW / ĐANG CHỜ XÉT DUYỆT</strong></p>
                            <p>Your report is currently being reviewed by our moderation team.<br>
                            Báo cáo của bạn hiện đang được xem xét bởi đội ngũ kiểm duyệt.</p>
                        </div>
                        
                        <div class=""next-steps"">
                            <h4>📋 What happens next? / Các bước tiếp theo:</h4>
                            <p>• Our team will review your report within 24-48 hours<br>
                            • You will receive an email notification once the review is complete<br>
                            • Appropriate action will be taken if the report is validated</p>
                            
                            <p>• Đội ngũ sẽ xem xét báo cáo trong vòng 24-48 giờ<br>
                            • Bạn sẽ nhận được email thông báo khi việc xem xét hoàn tất<br>
                            • Hành động phù hợp sẽ được thực hiện nếu báo cáo được xác thực</p>
                        </div>
                        
                        <p><strong>Reference Number / Số tham chiếu:</strong> RPT-{report.ReportId:D6}</p>
                        
                        <p>Thank you for helping keep our community safe!<br>
                        Cảm ơn bạn đã giúp giữ cộng đồng an toàn!</p>
                    </div>
                    
                    <div class=""footer"">
                        <p>Best regards / Trân trọng,<br>
                        Moderation Team / Đội ngũ Kiểm duyệt<br>
                        📧 <a href=""mailto:fptunisocial@gmail.com"" style=""color: #fff;"">fptunisocial@gmail.com</a></p>
                    </div>
                </div>
            </body>
            </html>";

            await _smtpService.SendMailAsync(user.Email, subject, body);
            _logger.LogInformation("Đã gửi email thông báo submit report đến {Email} cho Report ID {ReportId}.",
                user.Email, report.ReportId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Lỗi khi gửi email thông báo submit report đến user ID {UserId} cho Report ID {ReportId}.",
                report.ReporterId, report.ReportId);
            // Không throw exception để không ảnh hưởng đến việc tạo report
        }
    }

    private async Task SendReportStatusUpdateEmail(Report report, string newStatus)
    {
        try
        {
            // Lấy thông tin user đã submit report
            var user = await _userRepository.GetUserByIdAsync(Convert.ToInt32(report.ReporterId));
            if (user == null)
            {
                _logger.LogWarning("Không tìm thấy user với ID {UserId} khi gửi email cập nhật trạng thái report.",
                    report.ReporterId);
                return;
            }

            var statusText = newStatus.ToUpper() switch
            {
                "APPROVED" => "APPROVED / ĐÃ PHÊ DUYỆT",
                "REJECTED" => "REJECTED / BỊ TỪ CHỐI",
                "UNDER_REVIEW" => "UNDER REVIEW / ĐANG XEM XÉT",
                _ => $"{newStatus.ToUpper()} / {newStatus.ToUpper()}"
            };

            var statusColor = newStatus.ToUpper() switch
            {
                "APPROVED" => "#4CAF50",
                "REJECTED" => "#F44336",
                "UNDER_REVIEW" => "#FF9800",
                _ => "#2196F3"
            };

            var subject = $"Report Status Updated / Cập nhật trạng thái báo cáo - {newStatus.ToUpper()}";

            var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""utf-8"">
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: {statusColor}; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 20px; border: 1px solid #ddd; }}
                    .report-info {{ background: white; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid {statusColor}; }}
                    .status-box {{ background: white; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid {statusColor}; text-align: center; }}
                    .footer {{ background: #333; color: white; padding: 15px; text-align: center; border-radius: 0 0 5px 5px; font-size: 12px; }}
                    .highlight {{ color: {statusColor}; font-weight: bold; }}
                    .status-badge {{ font-size: 20px; font-weight: bold; background: {statusColor}20; color: {statusColor}; padding: 10px 20px; border-radius: 25px; display: inline-block; }}
                </style>
            </head>
            <body>
                <div class=""container"">
                    <div class=""header"">
                        <h1>📊 Report Status Update</h1>
                        <h2>📊 Cập nhật trạng thái báo cáo</h2>
                    </div>
                    
                    <div class=""content"">
                        <h3>Hello {user.FullName ?? user.Username},</h3>
                        <p>We have an update regarding your submitted report.</p>
                        
                        <h3>Xin chào {user.FullName ?? user.Username},</h3>
                        <p>Chúng tôi có cập nhật về báo cáo mà bạn đã gửi.</p>
                        
                        <div class=""status-box"">
                            <h4>📋 New Status / Trạng thái mới:</h4>
                            <div class=""status-badge"">{statusText}</div>
                        </div>
                        
                        <div class=""report-info"">
                            <h4>📋 Report Information / Thông tin báo cáo:</h4>
                            <p><strong>Report ID / Mã báo cáo:</strong> # {report.ReportId}</p>
                            <p><strong>Report Type / Loại báo cáo:</strong> {report.TargetType}</p>
                            <p><strong>Reason / Lý do:</strong> {report.Reason}</p>
                            <p><strong>Update Time / Thời gian cập nhật:</strong> {DateTime.UtcNow:dd/MM/yyyy HH:mm} (UTC)</p>
                            <p><strong>Reference / Số tham chiếu:</strong> RPT-{report.ReportId:D6}</p>
                        </div>
                        
                        <p>Thank you for your contribution to keeping our community safe.<br>
                        Cảm ơn bạn đã đóng góp để giữ cộng đồng an toàn.</p>
                    </div>
                    
                    <div class=""footer"">
                        <p>Best regards / Trân trọng,<br>
                        Moderation Team / Đội ngũ Kiểm duyệt<br>
                        📧 <a href=""mailto:fptunisocial@gmail.com"" style=""color: #fff;"">fptunisocial@gmail.com</a></p>
                    </div>
                </div>
            </body>
            </html>";

            await _smtpService.SendMailAsync(user.Email, subject, body);
            _logger.LogInformation(
                "Đã gửi email cập nhật trạng thái report đến {Email} cho Report ID {ReportId} với trạng thái {Status}.",
                user.Email, report.ReportId, newStatus);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Lỗi khi gửi email cập nhật trạng thái report đến user ID {UserId} cho Report ID {ReportId}.",
                report.ReporterId, report.ReportId);
            // Không throw exception để không ảnh hưởng đến việc cập nhật trạng thái
        }
    }

    public async Task<List<Report>> SearchReportsAsync(string? reason, string? status, string? targetType)
    {
        try
        {
            return await _reportRepository.SearchReportsAsync(reason, status, targetType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error searching reports with reason={Reason}, status={Status}, targetType={TargetType}",
                reason, status, targetType);
            throw;
        }
    }


}