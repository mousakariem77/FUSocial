// using Microsoft.EntityFrameworkCore;
// using Microsoft.Extensions.Logging;
// using Models;
// using Repository.IRepository;
//
// namespace Repository.Repository;
//
// public class WorkRepository : IWorkRepository
// {
//     private readonly FusContext _context;
//     private readonly ILogger<WorkRepository> _logger;
//
//     public WorkRepository(FusContext context, ILogger<WorkRepository> logger)
//     {
//         _logger = logger;
//         _context = context;
//     }
//
//     public async Task CreateWorkAsync(int userId)
//     {
//         try
//         {
//             var existingUser = _context.Works.Where(w => w.UserId == userId).FirstOrDefault();
//
//             if (existingUser != null)
//                 throw new KeyNotFoundException();
//
//             var newWork = new Work
//             {
//                 UserId = userId,
//                 CompanyName = "",
//                 Position = "",
//                 CreatedAt = DateTime.UtcNow,
//                 UpdatedAt = DateTime.UtcNow
//             };
//
//             await _context.Works.AddAsync(newWork);
//
//             await _context.SaveChangesAsync();
//         }
//         catch (Exception ex)
//         {
//             _logger.LogError("Error creating work: {Message}", ex.Message);
//             throw;
//         }
//     }
//
//     public async Task DeleteWorkAsync(int workId)
//     {
//         try
//         {
//             var work = _context.Works.Where(w => w.WorkId == workId).FirstOrDefault();
//
//             if (work == null)
//                 throw new KeyNotFoundException("Work not found!");
//
//             _context.Works.Remove(work);
//             await _context.SaveChangesAsync();
//         }
//         catch (Exception e)
//         {
//             _logger.LogError("Error deleting work: {Message}", e.Message);
//             throw;
//         }
//     }
//
//     public async Task<List<Work>> GetWorkByUserIdAsync(int userId)
//     {
//         try
//         {
//             var works = await _context.Works
//                 .Where(w => w.UserId == userId)
//                 .ToListAsync();
//
//             if (works == null)
//                 throw new KeyNotFoundException("Works not found!");
//
//             return works;
//         }
//         catch (Exception e)
//         {
//             _logger.LogError("Error fetching works: {Message}", e.Message);
//             throw;
//         }
//     }
//
//     public async Task<Work> GetWorkByIdAsync(int userId)
//     {
//         try
//         {
//             var work = await _context.Works.FindAsync(userId);
//
//             if (work == null)
//                 throw new KeyNotFoundException("Work not found!");
//
//             return work;
//         }
//         catch (Exception e)
//         {
//             _logger.LogError("Error fetching work by ID: {Message}", e.Message);
//             throw;
//         }
//     }
// }

