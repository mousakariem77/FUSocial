// @model List<ClientService.DTO.DocumentDTO>
// @{
//     ViewData["Title"] = $"Tài liệu - {ViewBag.SubjectName}";
// }
//
// <div class="container mt-4">
//     <div class="row mb-3">
//         <div class="col">
//             <h2>Tài liệu môn: @ViewBag.SubjectName</h2>
//         </div>
//         <div class="col-auto">
//             <a asp-action="Index" class="btn btn-secondary me-2">
//                 <i class="bi bi-arrow-left"></i> Quay lại
//             </a>
//             <a asp-action="Create" asp-route-subjectId="@ViewBag.SubjectId" class="btn btn-primary">
//                 <i class="bi bi-plus-circle"></i> Tạo mới
//             </a>
//         </div>
//     </div>
//
//     @if (TempData["SuccessMessage"] != null)
//     {
//         <div class="alert alert-success alert-dismissible fade show" role="alert">
//             @TempData["SuccessMessage"]
//             <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
//         </div>
//     }
//
//     @if (TempData["ErrorMessage"] != null)
//     {
//         <div class="alert alert-danger alert-dismissible fade show" role="alert">
//             @TempData["ErrorMessage"]
//             <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
//         </div>
//     }
//
//     @if (Model.Count == 0)
//     {
//         <div class="alert alert-info">
//             Không có tài liệu nào cho môn học này. Hãy tạo tài liệu mới!
//         </div>
//     }
//     else
//     {
//         <div class="table-responsive">
//             <table class="table table-striped table-hover">
//                 <thead class="table-dark">
//                     <tr>
//                         <th>Tiêu đề</th>
//                         <th>Người tạo</th>
//                         <th>Ngày tạo</th>
//                         <th>Quyền xem</th>
//                         <th>Thao tác</th>
//                     </tr>
//                 </thead>
//                 <tbody>
//                     @foreach (var item in Model)
//                     {
//                         <tr>
//                             <td>@item.Title</td>
//                             <td>@item.UserName</td>
//                             <td>@item.CreatedAt.ToString("dd/MM/yyyy HH:mm")</td>
//                             <td>
//                                 @if (item.Visibility == "public")
//                                 {
//                                     <span class="badge bg-success">Công khai</span>
//                                 }
//                                 else
//                                 {
//                                     <span class="badge bg-secondary">Riêng tư</span>
//                                 }
//                             </td>
//                             <td>
//                                 <a href="@item.FilePath" target="_blank" class="btn btn-sm btn-info">
//                                     <i class="bi bi-download"></i> Tải xuống
//                                 </a>
//                             </td>
//                         </tr>
//                     }
//                 </tbody>
//             </table>
//         </div>
//     }
// </div>

