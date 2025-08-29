// // groupPosts.js - Manages post functionality for group pages
// document.addEventListener('DOMContentLoaded', function () {
//     // Initialize all post-related functionality
//     initializeGroupPostFunctions();
//     initializeCreateGroupPost();
//     initializePostGrid();
//     initializeLikeButtons();
//     initializeCommentButtons();
//     initializeShareButtons();
//     initializeDeleteConfirmation();
// });
//
// function initializeGroupPostFunctions() {
//     // Toggle between list and grid view
//     const viewToggleButtons = document.querySelectorAll('.view-toggle');
//     const postsContainer = document.getElementById('group-posts-container');
//
//     if (viewToggleButtons.length > 0 && postsContainer) {
//         viewToggleButtons.forEach(button => {
//             button.addEventListener('click', function () {
//                 const viewType = this.getAttribute('data-view');
//
//                 // Update active button
//                 viewToggleButtons.forEach(btn => btn.classList.remove('active-view'));
//                 this.classList.add('active-view');
//
//                 // Switch view
//                 if (viewType === 'grid') {
//                     postsContainer.classList.remove('flex-col');
//                     postsContainer.classList.add('grid', 'grid-cols-2', 'gap-4');
//                 } else {
//                     postsContainer.classList.remove('grid', 'grid-cols-2', 'gap-4');
//                     postsContainer.classList.add('flex-col');
//                 }
//
//                 // Save preference
//                 localStorage.setItem('groupPostView', viewType);
//             });
//         });
//
//         // Apply saved preference on load
//         const savedView = localStorage.getItem('groupPostView') || 'list';
//         document.querySelector(`.view-toggle[data-view="${savedView}"]`)?.click();
//     }
//
//     // Initialize modal functionality
//     const openModalButtons = document.querySelectorAll('.open-modal');
//     openModalButtons.forEach(button => {
//         button.addEventListener('click', function () {
//             const targetModal = document.getElementById(this.getAttribute('data-target'));
//             if (targetModal) {
//                 targetModal.classList.remove('hidden');
//
//                 // If this is for editing a post, load post data
//                 if (this.getAttribute('data-target') === 'editPostModal') {
//                     const postId = this.getAttribute('data-post-id');
//                     loadGroupPostForEditing(postId);
//                 }
//
//                 // If this is for sharing a post, prepare sharing form
//                 if (this.getAttribute('data-target') === 'sharePostModal') {
//                     const postId = this.getAttribute('data-post-id');
//                     preparePostSharing(postId);
//                 }
//             }
//         });
//     });
//
//     // Close modals
//     const closeModalButtons = document.querySelectorAll('.close-modal');
//     closeModalButtons.forEach(button => {
//         button.addEventListener('click', function () {
//             const modal = this.closest('.modal');
//             if (modal) {
//                 modal.classList.add('hidden');
//             }
//         });
//     });
//
//     // Close modals when clicking outside
//     document.querySelectorAll('.modal').forEach(modal => {
//         modal.addEventListener('click', function (e) {
//             if (e.target === this) {
//                 this.classList.add('hidden');
//             }
//         });
//     });
// }
//
// function initializeCreateGroupPost() {
//     const createPostForm = document.getElementById('createGroupPostForm');
//     if (!createPostForm) return;
//
//     createPostForm.addEventListener('submit', function (e) {
//         e.preventDefault();
//
//         const formData = new FormData(this);
//         const groupId = document.getElementById('groupIdInput')?.value;
//
//         if (groupId) {
//             formData.append('GroupId', groupId);
//         }
//
//         // Disable submit button
//         const submitBtn = this.querySelector('button[type="submit"]');
//         const originalText = submitBtn.textContent;
//         submitBtn.textContent = 'Posting...';
//         submitBtn.disabled = true;
//
//         // Send post request
//         fetch('/Post/Create', {
//             method: 'POST',
//             body: formData
//         })
//             .then(response => response.json())
//             .then(result => {
//                 if (result.success) {
//                     // Show success message
//                     showNotification('Post created successfully!', 'success');
//
//                     // Close modal and reset form
//                     document.getElementById('createPostModal').classList.add('hidden');
//                     createPostForm.reset();
//
//                     // Clear image preview
//                     document.getElementById('previewContainer').innerHTML = '';
//
//                     // Reload page after a short delay
//                     setTimeout(() => {
//                         window.location.reload();
//                     }, 1000);
//                 } else {
//                     showNotification(result.message || 'Failed to create post', 'error');
//                 }
//             })
//             .catch(error => {
//                 console.error('Error creating post:', error);
//                 showNotification('An error occurred while creating post', 'error');
//             })
//             .finally(() => {
//                 // Re-enable submit button
//                 submitBtn.textContent = originalText;
//                 submitBtn.disabled = false;
//             });
//     });
//
//     // Initialize image upload preview
//     const fileInput = document.getElementById('images');
//     const dropArea = document.getElementById('dropArea');
//     const previewContainer = document.getElementById('previewContainer');
//
//     if (fileInput && dropArea && previewContainer) {
//         // Handle file selection
//         fileInput.addEventListener('change', function (e) {
//             handleImageFiles(e.target.files);
//         });
//
//         // Handle drag and drop
//         dropArea.addEventListener('dragover', function (e) {
//             e.preventDefault();
//             this.classList.add('border-yellow-500', 'bg-yellow-50');
//         });
//
//         dropArea.addEventListener('dragleave', function () {
//             this.classList.remove('border-yellow-500', 'bg-yellow-50');
//         });
//
//         dropArea.addEventListener('drop', function (e) {
//             e.preventDefault();
//             this.classList.remove('border-yellow-500', 'bg-yellow-50');
//
//             if (e.dataTransfer.files.length > 0) {
//                 handleImageFiles(e.dataTransfer.files);
//             }
//         });
//
//         function handleImageFiles(files) {
//             // Clear preview
//             previewContainer.innerHTML = '';
//
//             // Check file limit
//             if (files.length > 5) {
//                 showNotification('Maximum 5 images allowed', 'warning');
//                 return;
//             }
//
//             // Preview each file
//             Array.from(files).forEach(file => {
//                 if (!file.type.match('image.*')) {
//                     showNotification('Only image files are allowed', 'warning');
//                     return;
//                 }
//
//                 const reader = new FileReader();
//                 reader.onload = function (e) {
//                     const previewDiv = document.createElement('div');
//                     previewDiv.className = 'relative';
//
//                     const img = document.createElement('img');
//                     img.src = e.target.result;
//                     img.className = 'w-full h-24 object-cover rounded-lg';
//
//                     const removeBtn = document.createElement('button');
//                     removeBtn.innerHTML = '&times;';
//                     removeBtn.className = 'absolute top-1 right-1 bg-red-500 text-white rounded-full w-5 h-5 flex items-center justify-center';
//                     removeBtn.onclick = function () {
//                         previewDiv.remove();
//                     };
//
//                     previewDiv.appendChild(img);
//                     previewDiv.appendChild(removeBtn);
//                     previewContainer.appendChild(previewDiv);
//                 };
//
//                 reader.readAsDataURL(file);
//             });
//         }
//     }
// }
//
// function initializePostGrid() {
//     // Initialize masonry-like layout if in grid view
//     const postsContainer = document.getElementById('group-posts-container');
//     if (postsContainer && postsContainer.classList.contains('grid')) {
//         // You could use a library like Masonry.js here
//         // For simplicity, we'll just make sure all posts have a reasonable height
//         const posts = postsContainer.querySelectorAll('.post-card');
//         posts.forEach(post => {
//             // Ensure minimum height
//             if (post.offsetHeight < 200) {
//                 post.style.minHeight = '200px';
//             }
//         });
//     }
// }
//
// function loadGroupPostForEditing(postId) {
//     if (!postId) return;
//
//     const editForm = document.getElementById('editPostForm');
//     const contentField = document.getElementById('editPostContent');
//     const postIdField = document.getElementById('editPostId');
//     const editImagePreview = document.getElementById('editImagePreview');
//
//     if (!editForm || !contentField || !postIdField) return;
//
//     // Show loading state
//     contentField.placeholder = 'Loading post content...';
//     contentField.disabled = true;
//     editImagePreview.innerHTML = '<div class="text-center py-4">Loading images...</div>';
//
//     // Fetch post data
//     fetch(`/Post/GetPostDetails?id=${postId}`)
//         .then(response => response.json())
//         .then(result => {
//             if (result.success && result.post) {
//                 const post = result.post;
//
//                 // Fill form fields
//                 postIdField.value = postId;
//                 contentField.value = post.content || '';
//
//                 // Enable form
//                 contentField.disabled = false;
//                 contentField.placeholder = 'Edit your post...';
//
//                 // Show images if available
//                 if (post.imageUrls && post.imageUrls.length > 0) {
//                     let imagesHTML = '<div class="grid grid-cols-4 gap-2">';
//
//                     post.imageUrls.forEach(imageUrl => {
//                         imagesHTML += `
//                             <div class="relative">
//                                 <img src="${imageUrl}" class="w-full h-20 object-cover rounded-lg" alt="Post image">
//                             </div>
//                         `;
//                     });
//
//                     imagesHTML += '</div><p class="text-sm text-gray-500 mt-2">Images cannot be modified when editing a post</p>';
//                     editImagePreview.innerHTML = imagesHTML;
//                 } else {
//                     editImagePreview.innerHTML = '<p class="text-sm text-gray-500">No images attached to this post</p>';
//                 }
//             } else {
//                 contentField.placeholder = 'Error loading post';
//                 editImagePreview.innerHTML = '<div class="text-red-500 text-center py-2">Could not load post images</div>';
//                 showNotification('Failed to load post for editing', 'error');
//             }
//         })
//         .catch(error => {
//             console.error('Error loading post for editing:', error);
//             contentField.placeholder = 'Error loading post';
//             editImagePreview.innerHTML = '<div class="text-red-500 text-center py-2">Error loading images</div>';
//             showNotification('An error occurred while loading post', 'error');
//         });
//
//     // Set up submit handler (only once)
//     if (!editForm.dataset.initialized) {
//         editForm.dataset.initialized = 'true';
//
//         editForm.addEventListener('submit', function (e) {
//             e.preventDefault();
//
//             const postId = document.getElementById('editPostId').value;
//             const content = document.getElementById('editPostContent').value;
//
//             if (!postId || !content.trim()) {
//                 showNotification('Please enter post content', 'warning');
//                 return;
//             }
//
//             // Get CSRF token
//             const token = this.querySelector('input[name="__RequestVerificationToken"]').value;
//
//             // Prepare data
//             const data = {
//                 postId: parseInt(postId),
//                 content: content,
//                 accessModifier: 'Public',  // Default for group posts
//                 isShare: false
//             };
//
//             // Disable submit button
//             const submitBtn = this.querySelector('button[type="submit"]');
//             const originalText = submitBtn.textContent;
//             submitBtn.textContent = 'Saving...';
//             submitBtn.disabled = true;
//
//             // Send update request
//             fetch('/Post/Edit', {
//                 method: 'PUT',
//                 headers: {
//                     'Content-Type': 'application/json',
//                     'RequestVerificationToken': token
//                 },
//                 body: JSON.stringify(data)
//             })
//                 .then(response => response.json())
//                 .then(result => {
//                     if (result.success) {
//                         // Update post content in DOM
//                         const postElement = document.querySelector(`[data-post-id="${postId}"] .post-content`);
//                         if (postElement) {
//                             postElement.textContent = content;
//                         }
//
//                         // Close modal
//                         document.getElementById('editPostModal').classList.add('hidden');
//
//                         showNotification('Post updated successfully', 'success');
//                     } else {
//                         showNotification(result.message || 'Failed to update post', 'error');
//                     }
//                 })
//                 .catch(error => {
//                     console.error('Error updating post:', error);
//                     showNotification('An error occurred while updating post', 'error');
//                 })
//                 .finally(() => {
//                     // Re-enable submit button
//                     submitBtn.textContent = originalText;
//                     submitBtn.disabled = false;
//                 });
//         });
//     }
// }
//
// function initializeLikeButtons() {
//     document.querySelectorAll('.like-button').forEach(button => {
//         button.addEventListener('click', function () {
//             const postId = this.getAttribute('data-post-id');
//             if (!postId) return;
//
//             // Get CSRF token
//             const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
//
//             // Add loading state
//             this.classList.add('opacity-70');
//
//             fetch(`/Post/Like?id=${postId}`, {
//                 method: 'POST',
//                 headers: {
//                     'RequestVerificationToken': token
//                 }
//             })
//                 .then(response => response.json())
//                 .then(result => {
//                     if (result.success) {
//                         // Toggle like state
//                         this.classList.toggle('liked');
//
//                         // Update icon
//                         const icon = this.querySelector('i');
//                         if (icon) {
//                             if (this.classList.contains('liked')) {
//                                 icon.classList.remove('bx-like');
//                                 icon.classList.add('bxs-like', 'text-blue-500');
//                             } else {
//                                 icon.classList.remove('bxs-like', 'text-blue-500');
//                                 icon.classList.add('bx-like');
//                             }
//                         }
//
//                         // Update like count
//                         const likeCount = result.likeCount;
//                         const countElement = document.querySelector(`[data-post-id="${postId}"] .like-count span`);
//                         if (countElement) {
//                             countElement.textContent = likeCount;
//                         }
//                     } else {
//                         showNotification(result.message || 'Failed to like post', 'error');
//                     }
//                 })
//                 .catch(error => {
//                     console.error('Error liking post:', error);
//                     showNotification('An error occurred while processing like', 'error');
//                 })
//                 .finally(() => {
//                     // Remove loading state
//                     this.classList.remove('opacity-70');
//                 });
//         });
//     });
// }
//
// function initializeCommentButtons() {
//     document.querySelectorAll('.comment-button').forEach(button => {
//         button.addEventListener('click', function () {
//             const postId = this.getAttribute('data-post-id');
//             if (!postId) return;
//
//             // Open comment modal
//             const commentModal = document.getElementById('commentModal');
//             if (commentModal) {
//                 // Set post ID
//                 commentModal.setAttribute('data-post-id', postId);
//
//                 // Clear previous comments
//                 const commentContainer = commentModal.querySelector('.comment-container');
//                 if (commentContainer) {
//                     commentContainer.innerHTML = '<div class="flex justify-center py-4"><div class="animate-spin h-6 w-6 border-2 border-blue-500 rounded-full border-t-transparent"></div></div>';
//                 }
//
//                 // Set modal title
//                 const modalTitle = commentModal.querySelector('.modal-title');
//                 if (modalTitle) {
//                     modalTitle.textContent = 'Post Comments';
//                 }
//
//                 // Load comments
//                 loadPostComments(postId);
//
//                 // Show modal
//                 commentModal.classList.remove('hidden');
//             }
//         });
//     });
//
//     // Comment submission
//     const commentForm = document.getElementById('commentForm');
//     if (commentForm) {
//         commentForm.addEventListener('submit', function (e) {
//             e.preventDefault();
//
//             const modal = document.getElementById('commentModal');
//             const postId = modal.getAttribute('data-post-id');
//             const commentInput = document.getElementById('commentInput');
//             const content = commentInput.value.trim();
//
//             if (!postId || !content) return;
//
//             // Get CSRF token
//             const token = this.querySelector('input[name="__RequestVerificationToken"]').value;
//
//             // Disable input
//             commentInput.disabled = true;
//
//             // Prepare data
//             const data = {
//                 postId: parseInt(postId),
//                 content: content
//             };
//
//             // Submit comment
//             fetch('/Comment/AddComment', {
//                 method: 'POST',
//                 headers: {
//                     'Content-Type': 'application/json',
//                     'RequestVerificationToken': token
//                 },
//                 body: JSON.stringify(data)
//             })
//                 .then(response => response.json())
//                 .then(result => {
//                     if (result.success) {
//                         // Clear input
//                         commentInput.value = '';
//
//                         // Reload comments
//                         loadPostComments(postId);
//
//                         // Update comment count
//                         const countElement = document.querySelector(`[data-post-id="${postId}"] .comment-count span`);
//                         if (countElement) {
//                             countElement.textContent = parseInt(countElement.textContent) + 1;
//                         }
//                     } else {
//                         showNotification(result.message || 'Failed to add comment', 'error');
//                     }
//                 })
//                 .catch(error => {
//                     console.error('Error adding comment:', error);
//                     showNotification('An error occurred while adding comment', 'error');
//                 })
//                 .finally(() => {
//                     // Re-enable input
//                     commentInput.disabled = false;
//                 });
//         });
//     }
// }
//
// function loadPostComments(postId) {
//     const commentContainer = document.querySelector('#commentModal .comment-container');
//     if (!commentContainer) return;
//
//     fetch(`/Comment/GetComments?postId=${postId}`)
//         .then(response => response.json())
//         .then(result => {
//             if (result.success && result.comments) {
//                 if (result.comments.length === 0) {
//                     commentContainer.innerHTML = '<div class="text-center py-4 text-gray-500">No comments yet. Be the first to comment!</div>';
//                     return;
//                 }
//
//                 let commentsHTML = '';
//
//                 result.comments.forEach(comment => {
//                     const isOwner = comment.isOwner;
//                     const timeAgo = getTimeAgo(new Date(comment.createdAt));
//
//                     commentsHTML += `
//                         <div class="border-b border-gray-200 py-3" data-comment-id="${comment.commentId}">
//                             <div class="flex items-start">
//                                 <img src="${comment.userProfilePicture || '/img/avatar.jpg'}" alt="Avatar" class="w-10 h-10 rounded-full mr-3">
//                                 <div class="flex-1">
//                                     <div class="flex justify-between">
//                                         <h4 class="font-semibold text-sm">${comment.userFullName}</h4>
//                                         <span class="text-xs text-gray-500">${timeAgo}</span>
//                                     </div>
//                                     <p class="text-sm text-gray-800 mt-1">${comment.content}</p>
//                                     <div class="flex gap-4 mt-2 text-xs">
//                                         <button class="like-comment-button ${comment.isLikedByCurrentUser ? 'text-blue-500 font-medium' : ''}" data-comment-id="${comment.commentId}">
//                                             Like ${comment.likeCount > 0 ? `(${comment.likeCount})` : ''}
//                                         </button>
//                                         <button class="reply-button" data-comment-id="${comment.commentId}">Reply</button>
//                                         ${isOwner ? `
//                                             <button class="text-red-500 delete-comment-button" data-comment-id="${comment.commentId}">Delete</button>
//                                         ` : ''}
//                                     </div>
//                                 </div>
//                             </div>
//                         </div>
//                     `;
//                 });
//
//                 commentContainer.innerHTML = commentsHTML;
//
//                 // Initialize like/delete buttons for comments
//                 initializeCommentButtons();
//             } else {
//                 commentContainer.innerHTML = '<div class="text-center py-4 text-red-500">Failed to load comments</div>';
//             }
//         })
//         .catch(error => {
//             console.error('Error loading comments:', error);
//             commentContainer.innerHTML = '<div class="text-center py-4 text-red-500">An error occurred while loading comments</div>';
//         });
// }
//
// function initializeShareButtons() {
//     document.querySelectorAll('.share-button').forEach(button => {
//         button.addEventListener('click', function () {
//             const postId = this.getAttribute('data-post-id');
//             preparePostSharing(postId);
//         });
//     });
//
//     // Handle share form submission
//     const shareForm = document.getElementById('shareForm');
//     if (shareForm) {
//         shareForm.addEventListener('submit', function (e) {
//             e.preventDefault();
//
//             const originalPostId = document.getElementById('originalPostId').value;
//             const customContent = document.getElementById('shareComment').value;
//
//             if (!originalPostId) {
//                 showNotification('Post not found', 'error');
//                 return;
//             }
//
//             // Get CSRF token
//             const token = this.querySelector('input[name="__RequestVerificationToken"]').value;
//
//             // Prepare data
//             const data = {
//                 originalPostId: parseInt(originalPostId),
//                 customContent: customContent,
//                 accessModifier: 'Public'  // Default for group shares
//             };
//
//             // Disable submit button
//             const submitBtn = document.getElementById('shareSubmitBtn');
//             const originalText = submitBtn.textContent;
//             submitBtn.textContent = 'Sharing...';
//             submitBtn.disabled = true;
//
//             // Submit share
//             fetch('/Post/Share', {
//                 method: 'POST',
//                 headers: {
//                     'Content-Type': 'application/json',
//                     'RequestVerificationToken': token
//                 },
//                 body: JSON.stringify(data)
//             })
//                 .then(response => response.json())
//                 .then(result => {
//                     if (result.success) {
//                         // Close modal
//                         document.getElementById('sharePostModal').classList.add('hidden');
//
//                         // Show success notification
//                         showNotification('Post shared successfully', 'success');
//
//                         // Reload page after a short delay
//                         setTimeout(() => {
//                             window.location.reload();
//                         }, 1000);
//                     } else {
//                         showNotification(result.message || 'Failed to share post', 'error');
//                     }
//                 })
//                 .catch(error => {
//                     console.error('Error sharing post:', error);
//                     showNotification('An error occurred while sharing post', 'error');
//                 })
//                 .finally(() => {
//                     // Re-enable submit button
//                     submitBtn.textContent = originalText;
//                     submitBtn.disabled = false;
//                 });
//         });
//     }
// }
//
// function preparePostSharing(postId) {
//     if (!postId) return;
//
//     // Get modal elements
//     const shareModal = document.getElementById('sharePostModal');
//     const originalPostId = document.getElementById('originalPostId');
//     const originalPostPreview = document.getElementById('originalPostPreview');
//     const shareForm = document.getElementById('shareForm');
//
//     if (!shareModal || !originalPostId || !originalPostPreview) return;
//
//     // Show modal
//     shareModal.classList.remove('hidden');
//
//     // Set post ID and show loading state
//     originalPostId.value = postId;
//     originalPostPreview.innerHTML = '<div class="flex justify-center py-4"><div class="animate-spin h-6 w-6 border-2 border-blue-500 rounded-full border-t-transparent"></div></div>';
//
//     // Load post details
//     fetch(`/Post/GetPostDetails?id=${postId}`)
//         .then(response => response.json())
//         .then(result => {
//             if (result.success && result.post) {
//                 const post = result.post;
//
//                 // Create preview HTML
//                 let previewHTML = `
//                     <div class="flex items-center mb-2">
//                         <img src="${post.userProfilePicture || '/img/avatar.jpg'}" alt="Avatar" class="w-8 h-8 rounded-full mr-2">
//                         <div>
//                             <h4 class="text-sm font-semibold">${post.userFullName}</h4>
//                             <span class="text-xs text-gray-500">${getTimeAgo(new Date(post.createdAt))}</span>
//                         </div>
//                     </div>
//                     <p class="text-sm text-gray-800 mb-2">${post.content || ''}</p>
//                 `;
//
//                 // Add images if available
//                 if (post.imageUrls && post.imageUrls.length > 0) {
//                     previewHTML += `<img src="${post.imageUrls[0]}" alt="Post image" class="w-full rounded-lg object-cover max-h-48">`;
//
//                     if (post.imageUrls.length > 1) {
//                         previewHTML += `<p class="text-xs text-gray-500 mt-1">+${post.imageUrls.length - 1} more images</p>`;
//                     }
//                 }
//
//                 originalPostPreview.innerHTML = previewHTML;
//             } else {
//                 originalPostPreview.innerHTML = '<div class="text-center py-4 text-red-500">Failed to load post</div>';
//                 showNotification('Failed to load post for sharing', 'error');
//             }
//         })
//         .catch(error => {
//             console.error('Error loading post for sharing:', error);
//             originalPostPreview.innerHTML = '<div class="text-center py-4 text-red-500">An error occurred while loading post</div>';
//             showNotification('An error occurred while loading post', 'error');
//         });
// }
//
// function initializeDeleteConfirmation() {
//     const deleteConfirmButton = document.getElementById('confirmDeletePost');
//     if (deleteConfirmButton) {
//         deleteConfirmButton.addEventListener('click', function () {
//             const postId = document.getElementById('postIdToDelete').value;
//
//             if (!postId) {
//                 showNotification('Post not found', 'error');
//                 return;
//             }
//
//             // Get CSRF token
//             const token = document.querySelector('#deletePostModal input[name="__RequestVerificationToken"]').value;
//
//             // Disable button
//             const originalText = this.textContent;
//             this.textContent = 'Deleting...';
//             this.disabled = true;
//
//             // Send delete request
//             fetch(`/Post/Delete?id=${postId}`, {
//                 method: 'DELETE',
//                 headers: {
//                     'RequestVerificationToken': token
//                 }
//             })
//                 .then(response => response.json())
//                 .then(result => {
//                     if (result.success) {
//                         // Close modal
//                         document.getElementById('deletePostModal').classList.add('hidden');
//
//                         // Remove post from DOM with animation
//                         const postElement = document.querySelector(`[data-post-id="${postId}"]`);
//                         if (postElement) {
//                             postElement.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
//                             postElement.style.opacity = '0';
//                             postElement.style.transform = 'scale(0.9)';
//
//                             setTimeout(() => {
//                                 postElement.remove();
//                             }, 300);
//                         }
//
//                         showNotification('Post deleted successfully', 'success');
//                     } else {
//                         showNotification(result.message || 'Failed to delete post', 'error');
//                     }
//                 })
//                 .catch(error => {
//                     console.error('Error deleting post:', error);
//                     showNotification('An error occurred while deleting post', 'error');
//                 })
//                 .finally(() => {
//                     // Re-enable button
//                     this.textContent = originalText;
//                     this.disabled = false;
//                 });
//         });
//     }
// }
//
// // Helper function to get time ago string
// function getTimeAgo(date) {
//     const now = new Date();
//     const diffMs = now - date;
//     const diffSec = Math.floor(diffMs / 1000);
//     const diffMin = Math.floor(diffSec / 60);
//     const diffHour = Math.floor(diffMin / 60);
//     const diffDay = Math.floor(diffHour / 24);
//
//     if (diffSec < 60) {
//         return 'Just now';
//     } else if (diffMin < 60) {
//         return `${diffMin} minute${diffMin > 1 ? 's' : ''} ago`;
//     } else if (diffHour < 24) {
//         return `${diffHour} hour${diffHour > 1 ? 's' : ''} ago`;
//     } else if (diffDay < 30) {
//         return `${diffDay} day${diffDay > 1 ? 's' : ''} ago`;
//     } else {
//         return date.toLocaleDateString();
//     }
// }
//
// // Notification system
// function showNotification(message, type = 'info') {
//     // Remove existing notifications
//     const existing = document.querySelector('.notification-toast');
//     if (existing) {
//         existing.remove();
//     }
//
//     // Create notification element
//     const notification = document.createElement('div');
//     notification.className = 'notification-toast fixed bottom-4 right-4 px-4 py-2 rounded-lg shadow-lg z-50 transform transition-all duration-300';
//
//     // Set color based on type
//     switch (type) {
//         case 'success':
//             notification.classList.add('bg-green-500', 'text-white');
//             break;
//         case 'error':
//             notification.classList.add('bg-red-500', 'text-white');
//             break;
//         case 'warning':
//             notification.classList.add('bg-yellow-500', 'text-white');
//             break;
//         default:
//             notification.classList.add('bg-blue-500', 'text-white');
//     }
//
//     notification.innerHTML = `
//         <div class="flex items-center">
//             <span class="mr-2">${type === 'success' ? '✓' : type === 'error' ? '✗' : type === 'warning' ? '⚠' : 'ℹ'}</span>
//             <span>${message}</span>
//         </div>
//     `;
//
//     // Add to DOM
//     document.body.appendChild(notification);
//
//     // Trigger entrance animation
//     setTimeout(() => {
//         notification.classList.add('translate-y-0');
//     }, 10);
//
//     // Remove after delay
//     setTimeout(() => {
//         notification.classList.add('opacity-0', 'translate-y-2');
//         setTimeout(() => {
//             notification.remove();
//         }, 300);
//     }, 3000);
// }