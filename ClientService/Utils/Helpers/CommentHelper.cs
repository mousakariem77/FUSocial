// using Microsoft.AspNetCore.Html;
// using Microsoft.AspNetCore.Mvc.Rendering;
//
//
// public static class CommentHelper
// {
//     public static IHtmlContent RenderComment(this IHtmlHelper html, Comment comment, List<Comment> comments,
//         int level = 0)
//     {
//         var commentHtml = $@"
//             <div class='comment-container mt-1' style='margin-left:{level * 6}rem;'>
//                 <div class='comment'>
//                     <a href=''><img src='{comment.User.ProfilePicture}' alt='Avatar' class='avatar mt-3'></a>
//                     <div class='comment-content mt-2'>
//                         <a href=''><span class='comment-name'>{comment.User.FullName}</span></a>
//                         <p class='comment-text'>{comment.Content}</p>
//                     </div>
//                 </div>
//             </div>";
//
//         // Tạo nội dung HTML đệ quy cho các bình luận trả lời
//         var repliesHtml = "";
//         var replies = comments.FindAll(c => c.ParentCommentId == comment.CommentId);
//         foreach (var reply in replies) repliesHtml += html.RenderComment(reply, comments, level + 1).ToString();
//
//         return new HtmlString(commentHtml + repliesHtml);
//     }
// }

