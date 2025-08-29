// using Microsoft.EntityFrameworkCore;
// using Models;
// using Repository.IRepository;
//
// namespace Repository.Repository;
//
// public class LikeRepository : ILikeRepository
// {
//     private readonly FusContext _context;
//
//     public LikeRepository(FusContext context)
//     {
//         _context = context;
//     }
//
//     public async Task<List<Like>> GetListLikesAsync()
//     {
//         try
//         {
//             var like = await _context.Likes.ToListAsync();
//             return like;
//         }
//         catch (Exception ex)
//         {
//             Console.WriteLine($"Error list like! {ex.Message}");
//             return new List<Like>();
//         }
//     }
//
//     public async Task<Like> GetLikeByIdAsync(long likeId)
//     {
//         try
//         {
//             var like = await _context.Likes.SingleOrDefaultAsync(c => c.LikeId.Equals(likeId));
//             return like;
//         }
//         catch (Exception e)
//         {
//             Console.WriteLine($"error get like by id! {e.Message}");
//             return null;
//         }
//     }
//
//     public async Task<Like> CreateNewLikeAsync(Like like)
//     {
//         try
//         {
//             var existingLike = await GetLikeByIdAsync(like.LikeId);
//             if (existingLike != null) return null;
//
//             await _context.Likes.AddAsync(like);
//             await _context.SaveChangesAsync();
//             return like;
//         }
//         catch (Exception ex)
//         {
//             Console.WriteLine($"error add new like! {ex.Message}");
//             return null;
//         }
//     }
//
//     public async Task DeleteLikeAsync(long likeId)
//     {
//         try
//         {
//             var like = await GetLikeByIdAsync(likeId);
//             if (like != null) Console.WriteLine($"The like {likeId} does not exist!");
//
//             _context.Likes.Remove(like);
//             _context.SaveChanges();
//         }
//         catch (Exception ex)
//         {
//             Console.WriteLine($"error remove like! {ex.Message}");
//         }
//     }
//
//     public async Task UpdateLikeAsync(Like like)
//     {
//         try
//         {
//             var existingLike = await GetLikeByIdAsync(like.LikeId);
//
//             if (existingLike == null) Console.WriteLine($"error update like! like not exist! {like.LikeId}");
//
//             _context.Likes.Update(like);
//             await _context.SaveChangesAsync();
//         }
//         catch (Exception ex)
//         {
//             Console.WriteLine($"error update like! {ex.Message}");
//         }
//     }
// }

