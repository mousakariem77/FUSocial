/**
 * POST AND COMMENT MANAGEMENT SYSTEM - ENHANCED WITH MENTION FEATURE AND AUTO-SHOW REPLY BRANCHES
 * Author: [LinhTram]
 * Last Modified: [Date: Enhanced Version with @ Mentions and Auto-Show Reply Branches]
 * Version: 4.1 - Enhanced reply system with real-time updates, mention feature, and auto-show reply branches
 */

// =====================================================
// GLOBAL VARIABLES & CONSTANTS
// =====================================================

// Image storage for gallery functionality
if (!window.postImagesMap) window.postImagesMap = {};
if (!window.sharePreviewImagesMap) window.sharePreviewImagesMap = {};

// Current gallery state
let currentPostId = null;
let currentImageIndex = 0;

// Comment submission flag to prevent duplicates
let isSubmittingComment = false;

// Enhanced comment state management
let commentUIState = {
    openReplies: new Set(),
    openNestedReplies: new Set(),
    pendingComments: new Map(), // Track comments being added
    autoShowReplies: new Set() // Track which replies should auto-show after creation
};

// MENTION SYSTEM VARIABLES
let friendsList = [];
let currentMentionInput = null;
let mentionDropdown = null;
let mentionStartPosition = 0;
let currentMentionQuery = '';

// =====================================================
// MAIN INITIALIZATION
// =====================================================

document.addEventListener('DOMContentLoaded', function () {
    console.log('Initializing Enhanced Post Management System with Mention Feature and Auto-Show Reply Branches...');

    // Initialize all core functionalities
    initializeModals();
    initializeImageUpload();
    initializeCreatePost();
    initializeEditPost();
    initializeDeletePost();
    initializeLikeButtons();
    initializeSharePost();
    initializeGetLikers();
    initializeComments();
    initializeImageGallery();
    initializeViewPostComments();

    // Initialize mention system
    initializeMentionSystem();
    // Initialize mention click handlers
    initializeMentionClickHandlers();
    // Process existing comments for mentions
    setTimeout(() => {
        processExistingComments();
    }, 1000);
    console.log('Enhanced Post Management System with Mention Feature and Auto-Show Reply Branches initialized successfully');
});

// =====================================================
// MENTION SYSTEM IMPLEMENTATION
// =====================================================

/**
 * Initialize the mention system
 */
function initializeMentionSystem() {
    console.log('Initializing mention system...');

    // Load friends list on initialization
    loadFriendsList();

    // Create mention dropdown element
    createMentionDropdown();

    // Set up global click handler to close mention dropdown
    document.addEventListener('click', function (e) {
        if (mentionDropdown && !mentionDropdown.contains(e.target) &&
            (!currentMentionInput || !currentMentionInput.contains(e.target))) {
            hideMentionDropdown();
        }
    });
}

/**
 * Load friends list from API
 */
async function loadFriendsList() {
    try {
        const currentUserId = getCurrentUserId();
        const response = await fetch(`https://localhost:9999/api/Friend/Getlistfriends/${currentUserId}`, {
            method: 'GET',
            credentials: 'include'
        });

        if (response.ok) {
            const data = await response.json();
            if (data.isSuccess && data.result) {
                friendsList = data.result
                    .filter(friendship => friendship.status === 'Accepted')
                    .map(friendship => {
                        // Determine which user is the friend (not current user)
                        const friend = friendship.userId1 === currentUserId
                            ? friendship.userId2Navigation
                            : friendship.userId1Navigation;

                        return {
                            userId: friend.userId,
                            fullName: friend.fullName,
                            profilePicture: friend.profilePicture || '/img/avatar.jpg'
                        };
                    });

                console.log('Friends list loaded:', friendsList);
            }
        }
    } catch (error) {
        console.error('Error loading friends list:', error);
    }
}

/**
 * Create mention dropdown element
 */
function createMentionDropdown() {
    mentionDropdown = document.createElement('div');
    mentionDropdown.className = 'mention-dropdown absolute bg-white border border-gray-300 rounded-lg shadow-lg max-h-48 overflow-y-auto z-50 hidden';
    mentionDropdown.style.minWidth = '200px';
    document.body.appendChild(mentionDropdown);
}

/**
 * Setup mention functionality for an input element
 */
function setupMentionInput(inputElement) {
    // Remove existing event listeners
    inputElement.removeEventListener('input', handleMentionInput);
    inputElement.removeEventListener('keydown', handleMentionKeydown);

    // Add new event listeners
    inputElement.addEventListener('input', handleMentionInput);
    inputElement.addEventListener('keydown', handleMentionKeydown);
    inputElement.addEventListener('focus', function () {
        currentMentionInput = inputElement;
    });
}

/**
 * Handle input events for mention detection
 */
function handleMentionInput(e) {
    const input = e.target;
    const value = input.value;
    const cursorPosition = input.selectionStart;

    // Find @ symbol before cursor
    const textBeforeCursor = value.substring(0, cursorPosition);
    const lastAtIndex = textBeforeCursor.lastIndexOf('@');

    if (lastAtIndex === -1) {
        hideMentionDropdown();
        return;
    }

    // Check if @ is at start or preceded by whitespace
    const charBeforeAt = lastAtIndex > 0 ? textBeforeCursor[lastAtIndex - 1] : ' ';
    if (charBeforeAt !== ' ' && charBeforeAt !== '\n') {
        hideMentionDropdown();
        return;
    }

    // Extract mention query
    const mentionText = textBeforeCursor.substring(lastAtIndex + 1);

    // Check if there's a space after @ (which would end the mention)
    if (mentionText.includes(' ')) {
        hideMentionDropdown();
        return;
    }

    // Update mention state
    currentMentionInput = input;
    mentionStartPosition = lastAtIndex;
    currentMentionQuery = mentionText.toLowerCase();

    // Show mention dropdown
    showMentionDropdown(input, mentionText);
}

/**
 * Handle keyboard events for mention navigation
 */
function handleMentionKeydown(e) {
    if (!mentionDropdown || mentionDropdown.classList.contains('hidden')) {
        return;
    }

    const items = mentionDropdown.querySelectorAll('.mention-item');
    const currentSelected = mentionDropdown.querySelector('.mention-item.selected');
    let selectedIndex = -1;

    if (currentSelected) {
        selectedIndex = Array.from(items).indexOf(currentSelected);
    }

    switch (e.key) {
        case 'ArrowDown':
            e.preventDefault();
            selectedIndex = Math.min(selectedIndex + 1, items.length - 1);
            updateMentionSelection(items, selectedIndex);
            break;

        case 'ArrowUp':
            e.preventDefault();
            selectedIndex = Math.max(selectedIndex - 1, 0);
            updateMentionSelection(items, selectedIndex);
            break;

        case 'Enter':
            e.preventDefault();
            if (currentSelected) {
                selectMention(currentSelected);
            }
            break;

        case 'Escape':
            e.preventDefault();
            hideMentionDropdown();
            break;
    }
}

/**
 * Show mention dropdown with filtered friends
 */
function showMentionDropdown(input, query) {
    if (!mentionDropdown || friendsList.length === 0) return;

    // Filter friends based on query
    const filteredFriends = friendsList.filter(friend =>
        friend.fullName.toLowerCase().includes(query.toLowerCase())
    );

    if (filteredFriends.length === 0) {
        hideMentionDropdown();
        return;
    }

    // Build dropdown content
    let dropdownHTML = '';
    filteredFriends.forEach((friend, index) => {
        dropdownHTML += `
            <div class="mention-item flex items-center p-2 hover:bg-gray-100 cursor-pointer ${index === 0 ? 'selected bg-gray-100' : ''}" 
                 data-user-id="${friend.userId}" 
                 data-full-name="${friend.fullName}">
                <img src="${friend.profilePicture}" alt="${friend.fullName}" 
                     class="w-8 h-8 rounded-full mr-2 object-cover">
                <span class="text-sm font-medium">${friend.fullName}</span>
            </div>
        `;
    });

    mentionDropdown.innerHTML = dropdownHTML;

    // Position dropdown
    positionMentionDropdown(input);

    // Show dropdown
    mentionDropdown.classList.remove('hidden');

    // Add click handlers
    mentionDropdown.querySelectorAll('.mention-item').forEach(item => {
        item.addEventListener('click', function () {
            selectMention(this);
        });
    });
}

/**
 * Position mention dropdown relative to input
 */
function positionMentionDropdown(input) {
    const rect = input.getBoundingClientRect();
    const scrollTop = window.pageYOffset || document.documentElement.scrollTop;
    const scrollLeft = window.pageXOffset || document.documentElement.scrollLeft;

    mentionDropdown.style.position = 'absolute';
    mentionDropdown.style.top = (rect.bottom + scrollTop + 5) + 'px';
    mentionDropdown.style.left = (rect.left + scrollLeft) + 'px';
    mentionDropdown.style.width = Math.max(200, rect.width) + 'px';
}

/**
 * Update mention selection highlighting
 */
function updateMentionSelection(items, selectedIndex) {
    items.forEach((item, index) => {
        if (index === selectedIndex) {
            item.classList.add('selected', 'bg-gray-100');
        } else {
            item.classList.remove('selected', 'bg-gray-100');
        }
    });
}

/**
 * Select a mention and insert it into the input
 */
function selectMention(mentionItem) {
    if (!currentMentionInput) return;

    const userId = mentionItem.getAttribute('data-user-id');
    const fullName = mentionItem.getAttribute('data-full-name');

    const value = currentMentionInput.value;
    const beforeMention = value.substring(0, mentionStartPosition);
    const afterMention = value.substring(currentMentionInput.selectionStart);

    // Create mention text with markdown-style formatting
    const mentionText = `**${fullName}**`;
    const newValue = beforeMention + mentionText + ' ' + afterMention;

    // Update input value
    currentMentionInput.value = newValue;

    // Set cursor position after mention
    const newCursorPosition = beforeMention.length + mentionText.length + 1;
    currentMentionInput.setSelectionRange(newCursorPosition, newCursorPosition);

    // Store mention data for submission
    if (!currentMentionInput.mentionedUsers) {
        currentMentionInput.mentionedUsers = [];
    }

    // Add mentioned user (avoid duplicates)
    if (!currentMentionInput.mentionedUsers.find(u => u.userId === parseInt(userId))) {
        currentMentionInput.mentionedUsers.push({
            userId: parseInt(userId),
            fullName: fullName,
            mentionText: mentionText
        });
    }

    // Hide dropdown
    hideMentionDropdown();

    // Focus back to input
    currentMentionInput.focus();
}

/**
 * Hide mention dropdown
 */
function hideMentionDropdown() {
    if (mentionDropdown) {
        mentionDropdown.classList.add('hidden');
        mentionDropdown.innerHTML = '';
    }
    currentMentionQuery = '';
}

/**
 * Extract mentioned users from comment content
 */
function extractMentionedUsers(content) {
    const mentionRegex = /\*\*(.*?)\*\*/g;
    const mentions = [];
    let match;

    while ((match = mentionRegex.exec(content)) !== null) {
        const mentionedName = match[1];
        const friend = friendsList.find(f => f.fullName === mentionedName);
        if (friend) {
            mentions.push({
                userId: friend.userId,
                fullName: friend.fullName
            });
        }
    }

    return mentions;
}

// =====================================================
// MODAL MANAGEMENT SYSTEM
// =====================================================

function initializeModals() {
    console.log('Initializing modal system...');

    // Remove old event listeners to prevent duplicates
    removeOldEventListeners();

    // Handle modal opening - EXCLUDE report modals (handled separately)
    document.querySelectorAll('.open-modal').forEach(button => {
        if (button.getAttribute('data-target') === 'reportPostModal' ||
            button.getAttribute('data-target') === 'reportCommentModal') {
            return;
        }

        button.addEventListener('click', function () {
            const modalId = this.getAttribute('data-target');
            const postId = this.getAttribute('data-post-id');
            const modal = document.getElementById(modalId);

            if (!modal) return;

            handleModalOpening(modalId, postId);
            modal.classList.remove('hidden');
        });
    });

    initializeModalClosing();
}

function handleModalOpening(modalId, postId) {
    switch (modalId) {
        case 'editPostModal':
            if (postId) loadPostForEditing(postId);
            break;
        case 'shareModal':
            if (postId) loadPostForSharing(postId);
            break;
        case 'deletePostModal':
            if (postId) document.getElementById('postIdToDelete').value = postId;
            break;
        case 'likersModal':
            if (postId) loadLikers(postId);
            break;
    }
}

function initializeModalClosing() {
    // Close button handlers
    document.querySelectorAll('.close-modal').forEach(button => {
        const newButton = button.cloneNode(true);
        button.parentNode.replaceChild(newButton, button);

        newButton.addEventListener('click', function () {
            const modal = this.closest('.modal');
            if (modal) {
                if (modal.id === 'viewCommentPostModal') {
                    // ✅ FIX: Sync like states before closing modal
                    syncLikeStatesBeforeClosing(modal);
                    cleanupCommentInput(modal);
                }
                modal.classList.add('hidden');
            }
        });
    });

    // Click outside to close
    document.querySelectorAll('.modal').forEach(modal => {
        modal.onclick = null;
        modal.addEventListener('click', function (e) {
            if (e.target === this) {
                if (this.id === 'viewCommentPostModal') {
                    // ✅ FIX: Sync like states before closing modal
                    syncLikeStatesBeforeClosing(this);
                    cleanupCommentInput(this);
                }
                this.classList.add('hidden');
            }
        });
    });

    // ESC key to close modal
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') {
            const openModal = document.querySelector('.modal:not(.hidden)');
            if (openModal) {
                if (openModal.id === 'viewCommentPostModal') {
                    // ✅ FIX: Sync like states before closing modal
                    syncLikeStatesBeforeClosing(openModal);
                    cleanupCommentInput(openModal);
                }
                openModal.classList.add('hidden');
            }
        }
    });
}

// ✅ NEW: Function để sync like states trước khi đóng modal
function syncLikeStatesBeforeClosing(modal) {
    try {
        console.log('🔄 Syncing like states before closing modal...');

        // Chỉ sync states, KHÔNG fetch post details
        const postElement = modal.querySelector('article[data-post-id]');
        if (!postElement) return;

        const postId = postElement.getAttribute('data-post-id');

        // ❌ REMOVE này nếu có
        // const response = await fetch(`/Post/GetPostDetails?id=${postId}`);

        // ✅ CHỈ sync UI states
        const modalPostLikeButton = modal.querySelector('.like-button-modal');
        const feedPostLikeButton = document.querySelector(`.like-button[data-post-id="${postId}"]`);

        if (modalPostLikeButton && feedPostLikeButton) {
            const modalIsLiked = isButtonLiked(modalPostLikeButton);
            updateSingleLikeButton(feedPostLikeButton, modalIsLiked);
        }
    } catch (error) {
        console.error('Error syncing like states:', error);
    }
}

function removeOldEventListeners() {
    document.querySelectorAll('.open-modal').forEach(button => {
        if (button.getAttribute('data-target') !== 'reportPostModal' &&
            button.getAttribute('data-target') !== 'reportCommentModal') {
            const newButton = button.cloneNode(true);
            button.parentNode.replaceChild(newButton, button);
        }
    });
}

// =====================================================
// IMAGE MANAGEMENT SYSTEM
// =====================================================

function initializeImageUpload() {
    console.log('Initializing image upload system...');

    const fileInput = document.getElementById('images');
    const dropArea = document.getElementById('dropArea');
    const previewContainer = document.getElementById('previewContainer');
    const errorMessage = document.getElementById('errorMessage');

    if (!fileInput || !dropArea || !previewContainer) {
        console.error("Missing required elements for image upload");
        return;
    }

    let selectedFiles = [];

    // File input change handler
    fileInput.addEventListener('change', function (event) {
        handleFiles(event.target.files);
    });

    // Drag & drop handlers
    setupDragAndDrop(dropArea);

    function setupDragAndDrop(dropArea) {
        dropArea.addEventListener('dragover', function (event) {
            event.preventDefault();
            dropArea.classList.add('border-yellow-500', 'bg-yellow-50');
        });

        dropArea.addEventListener('dragleave', function () {
            dropArea.classList.remove('border-yellow-500', 'bg-yellow-50');
        });

        dropArea.addEventListener('drop', function (event) {
            event.preventDefault();
            dropArea.classList.remove('border-yellow-500', 'bg-yellow-50');
            handleFiles(event.dataTransfer.files);
        });
    }

    function handleFiles(files) {
        errorMessage.classList.add('hidden');

        if (files.length > 5) {
            showError('Maximum 5 images allowed');
            return;
        }

        selectedFiles = [];
        previewContainer.innerHTML = '';

        Array.from(files).forEach((file, index) => {
            if (!validateFile(file)) return;
            selectedFiles.push(file);
            displayPreview(file, index);
        });

        updateFileInput();
    }

    function validateFile(file) {
        if (!file.type.match('image.*')) {
            showError('Only image files are allowed');
            return false;
        }

        if (file.size > 5 * 1024 * 1024) {
            showError('Image size should be less than 5MB');
            return false;
        }

        return true;
    }

    function updateFileInput() {
        const dataTransfer = new DataTransfer();
        selectedFiles.forEach(file => {
            dataTransfer.items.add(file);
        });
        fileInput.files = dataTransfer.files;
    }

    function displayPreview(file, index) {
        const reader = new FileReader();
        reader.onload = function (e) {
            const wrapper = createPreviewWrapper(e.target.result, index);
            previewContainer.appendChild(wrapper);
        };
        reader.readAsDataURL(file);
    }

    function createPreviewWrapper(imageSrc, index) {
        const wrapper = document.createElement("div");
        wrapper.classList.add("relative");
        wrapper.setAttribute("data-index", index);
        wrapper.style.aspectRatio = "14/9";
        wrapper.classList.add("h-20", "overflow-hidden");

        const img = document.createElement("img");
        img.src = imageSrc;
        img.classList.add("h-full", "w-full", "object-cover", "rounded-md", "shadow", "cursor-pointer");

        const removeBtn = createRemoveButton(wrapper);

        wrapper.appendChild(img);
        wrapper.appendChild(removeBtn);

        return wrapper;
    }

    function createRemoveButton(wrapper) {
        const removeBtn = document.createElement("button");
        removeBtn.innerHTML = "❌";
        removeBtn.classList.add(
            "absolute", "top-0", "right-0", "text-white", "rounded-full",
            "h-5", "w-5", "text-xs", "flex", "items-center", "justify-center",
            "shadow-md", "transition", "bg-red-500", "hover:bg-red-600"
        );

        removeBtn.addEventListener("click", function (e) {
            e.stopPropagation();

            const fileIndex = parseInt(wrapper.getAttribute("data-index"));
            selectedFiles.splice(fileIndex, 1);
            wrapper.remove();

            updatePreviewIndices();
            updateFileInput();
            errorMessage.classList.add('hidden');
        });

        return removeBtn;
    }

    function updatePreviewIndices() {
        const previewItems = previewContainer.querySelectorAll('div[data-index]');
        previewItems.forEach((item, i) => {
            item.setAttribute('data-index', i);
        });
    }

    function showError(message) {
        errorMessage.textContent = message;
        errorMessage.classList.remove('hidden');
    }
}

function initializeImageGallery() {
    console.log('Initializing image gallery...');

    const modal = document.getElementById('imageGalleryModal');
    if (!modal) return;

    const elements = getGalleryElements();
    setupGalleryControls(elements, modal);
    setupKeyboardNavigation(modal);

    window.openImageGallery = function (postId, imageIndex, event) {
        return openGallery(postId, imageIndex, event, elements, modal);
    };
}

function getGalleryElements() {
    return {
        closeBtn: document.getElementById('closeGalleryBtn'),
        prevBtn: document.getElementById('prevImageBtn'),
        nextBtn: document.getElementById('nextImageBtn'),
        galleryImage: document.getElementById('galleryImage'),
        currentIndexSpan: document.getElementById('currentImageIndex'),
        totalImagesSpan: document.getElementById('totalImages')
    };
}

function setupGalleryControls(elements, modal) {
    elements.closeBtn.addEventListener('click', () => {
        modal.classList.add('hidden');
    });

    modal.addEventListener('click', (e) => {
        if (e.target === modal) {
            modal.classList.add('hidden');
        }
    });

    elements.prevBtn.addEventListener('click', () => navigateGallery(-1, elements));
    elements.nextBtn.addEventListener('click', () => navigateGallery(1, elements));
}

function setupKeyboardNavigation(modal) {
    document.addEventListener('keydown', function (e) {
        if (modal.classList.contains('hidden')) return;

        switch (e.key) {
            case 'ArrowLeft':
                navigateGallery(-1, getGalleryElements());
                break;
            case 'ArrowRight':
                navigateGallery(1, getGalleryElements());
                break;
            case 'Escape':
                modal.classList.add('hidden');
                break;
        }
    });
}

function navigateGallery(direction, elements) {
    if (!currentPostId || !window.postImagesMap[currentPostId]) return;

    const images = window.postImagesMap[currentPostId];
    currentImageIndex = (currentImageIndex + direction + images.length) % images.length;
    updateGalleryImage(elements);
}

function updateGalleryImage(elements) {
    if (!currentPostId || !window.postImagesMap[currentPostId]) return;

    const images = window.postImagesMap[currentPostId];
    if (images.length === 0) return;

    elements.galleryImage.src = images[currentImageIndex];
    elements.currentIndexSpan.textContent = currentImageIndex + 1;
    elements.totalImagesSpan.textContent = images.length;
}

function openGallery(postId, imageIndex, event, elements, modal) {
    if (event) {
        event.preventDefault();
        event.stopPropagation();
    }

    currentPostId = postId;
    currentImageIndex = imageIndex || 0;

    if (!window.postImagesMap[postId]) {
        console.error('No images found for post ID:', postId);
        return false;
    }

    updateGalleryImage(elements);
    modal.classList.remove('hidden');
    return false;
}

// =====================================================
// POST CREATION SYSTEM
// =====================================================

function initializeCreatePost() {
    console.log('Initializing post creation...');

    const createPostForm = document.getElementById('createPostForm');
    if (!createPostForm) {
        console.error('Create post form not found');
        return;
    }

    createPostForm.addEventListener('submit', handlePostCreation);
}

function handlePostCreation(e) {
    e.preventDefault();
    console.log('Processing post creation...');

    const formData = new FormData(this);
    const submitBtn = this.querySelector('button[type="submit"]');
    const originalText = submitBtn.textContent;

    setButtonState(submitBtn, 'Processing...', true);
    submitPostForm(formData, submitBtn, originalText, this);
}

function submitPostForm(formData, submitBtn, originalText, form) {
    fetch('/Post/Create', {
        method: 'POST',
        body: formData
    })
        .then(response => response.text())
        .then(text => {
            handlePostCreationResponse(text, form, submitBtn, originalText);
        })
        .catch(error => {
            console.error("Fetch error:", error);
            showNotification('Network error occurred', 'error');
        })
        .finally(() => {
            setButtonState(submitBtn, originalText, false);
        });
}

function handlePostCreationResponse(text, form, submitBtn, originalText) {
    try {
        const result = JSON.parse(text);

        if (result.success) {
            showNotification('Post created successfully!', 'success');
            form.reset();
            document.getElementById('createPostModal').classList.add('hidden');
            setTimeout(() => window.location.reload(), 1000);
        } else {
            showNotification(result.message || 'Failed to create post', 'error');
        }
    } catch (e) {
        console.error("Failed to parse response as JSON:", e);
        showNotification('Unexpected server response', 'error');
    }
}

// =====================================================
// POST EDITING SYSTEM
// =====================================================

function initializeEditPost() {
    console.log('Initializing post editing...');

    const saveEditButton = document.getElementById('saveEdit');
    if (!saveEditButton) return;

    saveEditButton.addEventListener('click', handlePostEdit);
}

function loadPostForEditing(postId) {
    console.log(`Loading post ${postId} for editing...`);

    const formElements = getEditFormElements();
    if (!validateEditFormElements(formElements)) return;

    resetEditForm(formElements);
    setEditFormLoadingState(formElements, true);
    fetchPostForEdit(postId, formElements);
}

function getEditFormElements() {
    return {
        editPostId: document.getElementById('editPostId'),
        editPostContent: document.getElementById('editPostContent'),
        editIsShare: document.getElementById('editIsShare'),
        editAccessModifier: document.getElementById('editAccessModifier'),
        editImagePreview: document.getElementById('editImagePreview'),
        currentPostImage: document.getElementById('currentPostImage'),
        editImageThumbnails: document.getElementById('editImageThumbnails'),
        saveEditButton: document.getElementById('saveEdit')
    };
}

function validateEditFormElements(elements) {
    if (!elements.editPostId || !elements.editPostContent) {
        console.error('Required edit form elements not found');
        showNotification('Unable to load editing interface', 'error');
        return false;
    }
    return true;
}

function resetEditForm(elements) {
    elements.editPostId.value = '';
    elements.editPostContent.value = '';
    elements.editIsShare.value = 'false';
    if (elements.editAccessModifier) elements.editAccessModifier.value = 'Public';
    elements.editImagePreview.classList.add('hidden');
    if (elements.editImageThumbnails) elements.editImageThumbnails.innerHTML = '';
}

function setEditFormLoadingState(elements, isLoading) {
    elements.editPostContent.placeholder = isLoading ? 'Loading content...' : 'Edit your post...';
    if (elements.saveEditButton) {
        elements.saveEditButton.disabled = isLoading;
    }
}

function fetchPostForEdit(postId, elements) {
    fetch(`/Post/GetPostDetails?id=${postId}`)
        .then(response => {
            if (!response.ok) {
                throw new Error(`API error: ${response.status}`);
            }
            return response.json();
        })
        .then(result => {
            if (result.success && result.post) {
                populateEditForm(result.post, postId, elements);
            } else {
                handleEditLoadError(result, elements);
            }
        })
        .catch(error => {
            console.error('Error during post data fetch:', error);
            showNotification('Error loading post data. Please try again.', 'error');
            elements.editPostContent.placeholder = 'Error loading content';
        })
        .finally(() => {
            setEditFormLoadingState(elements, false);
        });
}

function populateEditForm(post, postId, elements) {
    elements.editPostId.value = postId;

    if (post.sharedPostId) {
        elements.editIsShare.value = 'true';
        elements.editPostContent.value = post.customContent || '';
    } else {
        elements.editIsShare.value = 'false';
        elements.editPostContent.value = post.content || '';
    }

    if (elements.editAccessModifier && post.accessModifier) {
        elements.editAccessModifier.value = post.accessModifier;
    }

    if (!post.sharedPostId) {
        setupEditImagePreview(post, postId, elements);
    }
}

function setupEditImagePreview(post, postId, elements) {
    const images = prepareImageArray(post);

    if (images.length > 0) {
        if (elements.currentPostImage) {
            elements.currentPostImage.src = images[0];
            elements.currentPostImage.onerror = () => handleImageError(elements.currentPostImage);
        }

        setupEditThumbnails(images, elements);
        addImageNote(elements, images.length);
        window.postImagesMap[postId] = [...images];
        elements.editImagePreview.classList.remove('hidden');
    }
}

function prepareImageArray(post) {
    const images = post.imageUrls || [];
    if (post.mediaUrl && !images.includes(post.mediaUrl)) {
        images.unshift(post.mediaUrl);
    }
    return images;
}

function handleImageError(imgElement) {
    imgElement.onerror = null;
    imgElement.src = '/img/placeholder.jpg';
}

function setupEditThumbnails(images, elements) {
    if (!elements.editImageThumbnails || images.length <= 1) return;

    images.forEach((img, index) => {
        const thumbDiv = createEditThumbnail(img, index, elements);
        elements.editImageThumbnails.appendChild(thumbDiv);
    });
}

function createEditThumbnail(img, index, elements) {
    const thumbDiv = document.createElement('div');
    thumbDiv.className = `h-16 w-16 overflow-hidden rounded-lg border cursor-pointer hover:shadow-md transition ${index === 0 ? "ring-2 ring-blue-500" : ""}`;

    thumbDiv.onclick = function () {
        updateEditMainImage(img, index, elements);
    };

    const thumbImg = document.createElement('img');
    thumbImg.src = img;
    thumbImg.className = "object-cover w-full h-full";
    thumbImg.alt = `Thumbnail ${index}`;
    thumbImg.onerror = () => handleImageError(thumbImg);

    thumbDiv.appendChild(thumbImg);
    return thumbDiv;
}

function updateEditMainImage(img, index, elements) {
    if (elements.currentPostImage) {
        elements.currentPostImage.src = img;
    }

    elements.editImageThumbnails.querySelectorAll('div').forEach((div, i) => {
        if (i === index) {
            div.classList.add('ring-2', 'ring-blue-500');
        } else {
            div.classList.remove('ring-2', 'ring-blue-500');
        }
    });
}

function addImageNote(elements, imageCount) {
    if (elements.editImagePreview.querySelector('.image-note')) return;

    const noteElem = document.createElement('p');
    noteElem.className = 'text-xs text-gray-500 mt-1 image-note';
    noteElem.textContent = `This post has ${imageCount} image${imageCount > 1 ? 's' : ''}. Note: Images cannot be changed when editing a post.`;
    elements.editImagePreview.appendChild(noteElem);
}

function handleEditLoadError(result, elements) {
    console.error('Failed to load post data for editing:', result);
    showNotification(result.message || 'Failed to load post data', 'error');
    elements.editPostContent.placeholder = 'Unable to load post content';

    if (elements.editImagePreview) {
        elements.editImagePreview.innerHTML = `
            <div class="p-4 text-center text-red-500">
                <p>Unable to load post images</p>
            </div>`;
        elements.editImagePreview.classList.remove('hidden');
    }
}

function handlePostEdit() {
    console.log('Processing post edit...');

    const editData = getEditFormData();
    if (!validateEditData(editData)) return;

    const originalText = this.textContent;
    setButtonState(this, 'Saving...', true);
    submitPostEdit(editData, this, originalText);
}

function getEditFormData() {
    return {
        postId: document.getElementById('editPostId').value,
        content: document.getElementById('editPostContent').value,
        isShare: document.getElementById('editIsShare').value === 'true',
        accessModifier: document.getElementById('editAccessModifier').value
    };
}

function validateEditData(data) {
    if (!data.postId || !data.content.trim()) {
        showNotification('Please enter post content', 'warning');
        return false;
    }
    return true;
}

function submitPostEdit(data, button, originalText) {
    const token = document.querySelector('#editPostForm input[name="__RequestVerificationToken"]').value;

    fetch('/Post/Edit', {
        method: 'PUT',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': token
        },
        body: JSON.stringify({
            postId: parseInt(data.postId),
            content: data.content,
            accessModifier: data.accessModifier,
            isShare: data.isShare
        })
    })
        .then(response => {
            if (!response.ok) {
                return response.text().then(text => {
                    try {
                        return JSON.parse(text);
                    } catch (e) {
                        throw new Error(`Server error: ${text}`);
                    }
                });
            }
            return response.json();
        })
        .then(result => {
            if (result.success) {
                document.getElementById('editPostModal').classList.add('hidden');
                updatePostContentInDOM(data.postId, data.content, data.isShare, data.accessModifier);
                showNotification(result.message || 'Post updated successfully', 'success');
            } else {
                showNotification(result.message || 'Failed to update post', 'error');
            }
        })
        .catch(error => {
            console.error('Error updating post:', error);
            showNotification('Error updating post. Please try again.', 'error');
        })
        .finally(() => {
            setButtonState(button, originalText, false);
        });
}

function updatePostContentInDOM(postId, content, isShare, accessModifier) {
    try {
        const postElement = document.querySelector(`article[data-post-id="${postId}"]`);
        if (!postElement) {
            console.warn(`Post element with ID ${postId} not found in DOM`);
            return;
        }

        if (isShare) {
            updateSharedPostContent(postElement, content);
        } else {
            updateRegularPostContent(postElement, content);
        }

        updateAccessModifier(postElement, accessModifier);
        updateModalContent(postId, content, isShare, accessModifier);

    } catch (error) {
        console.error('Error updating post content in DOM:', error);
    }
}

function updateSharedPostContent(postElement, content) {
    const customContentElement = postElement.querySelector('.text-gray-800.mb-4');
    if (customContentElement) {
        customContentElement.textContent = content;
    }
}

function updateRegularPostContent(postElement, content) {
    const contentElement = postElement.querySelector('.text-gray-800.mb-2');
    if (contentElement) {
        contentElement.textContent = content;
    } else {
        const anyContentElement = postElement.querySelector('p.text-gray-800');
        if (anyContentElement) {
            anyContentElement.textContent = content;
        }
    }
}

function updateAccessModifier(postElement, accessModifier) {
    const accessModifierElement = postElement.querySelector('.access-indicator');
    if (accessModifierElement) {
        // Update classes
        accessModifierElement.className = `flex items-center gap-1 px-2 py-1 rounded-full text-xs font-medium access-indicator ${getAccessModifierClasses(accessModifier)}`;

        // Update content with icon
        accessModifierElement.innerHTML = `<span>${getAccessModifierIcon(accessModifier)}</span>`;
    }
}


function updateModalContent(postId, content, isShare, accessModifier) {
    const modalContent = document.querySelector('#viewCommentPostModal article');
    if (!modalContent) return;

    const modalPostId = modalContent.querySelector('button[data-post-id]')?.getAttribute('data-post-id');
    if (modalPostId !== postId) return;

    if (isShare) {
        const modalCustomContent = modalContent.querySelector('.text-gray-800.mb-4');
        if (modalCustomContent) modalCustomContent.textContent = content;
    } else {
        const modalContentElement = modalContent.querySelector('.text-gray-800.mb-2');
        if (modalContentElement) modalContentElement.textContent = content;
    }

    // Update access modifier in modal
    const modalAccessModifier = modalContent.querySelector('.access-indicator');
    if (modalAccessModifier) {
        modalAccessModifier.className = `flex items-center gap-1 px-2 py-1 rounded-full text-xs font-medium access-indicator ${getAccessModifierClasses(accessModifier)}`;
        modalAccessModifier.innerHTML = `<span>${getAccessModifierIcon(accessModifier)}</span>`;
    }
}

document.addEventListener('DOMContentLoaded', function () {
    // Add tooltips for access modifiers
    const accessModifiers = document.querySelectorAll('.access-indicator');
    accessModifiers.forEach(indicator => {
        const accessType = indicator.querySelector('span')?.textContent?.trim();
        let tooltipText = '';

        switch (accessType) {
            case 'Public':
                tooltipText = 'This post is visible to everyone';
                break;
            case 'Friends':
                tooltipText = 'This post is visible to friends only';
                break;
            case 'Only me':
                tooltipText = 'This post is private and only visible to the author';
                break;
        }

        if (tooltipText) {
            indicator.setAttribute('title', tooltipText);
        }
    });

    // Log access control statistics (for debugging)
    const posts = document.querySelectorAll('[data-post-id]');
    const stats = {
        public: 0,
        friends: 0,
        private: 0
    };

    posts.forEach(post => {
        const accessSpan = post.querySelector('.access-indicator span');
        if (accessSpan) {
            const accessType = accessSpan.textContent.trim().toLowerCase();
            if (accessType === 'public') stats.public++;
            else if (accessType === 'friends') stats.friends++;
            else if (accessType === 'only me') stats.private++;
        }
    });

    console.log('Post access statistics:', stats);
});


// =====================================================
// POST DELETION SYSTEM
// =====================================================

function initializeDeletePost() {
    console.log('Initializing post deletion...');

    const confirmDeleteButton = document.getElementById('confirmDelete');
    if (!confirmDeleteButton) return;

    confirmDeleteButton.addEventListener('click', handlePostDeletion);
}

/**
 * ENHANCED: Handle post deletion with improved shared post removal
 */
function handlePostDeletion() {
    const postId = document.getElementById('postIdToDelete').value;

    if (!postId) {
        showNotification('Không xác định được bài viết cần xóa', 'error');
        return;
    }

    const originalText = this.textContent;
    setButtonState(this, 'Đang xóa...', true);

    const token = document.querySelector('input[name="__RequestVerificationToken"]').value;

    fetch(`/Post/Delete?id=${postId}`, {
        method: 'DELETE',
        headers: {
            'RequestVerificationToken': token,
            'Content-Type': 'application/json'
        }
    })
        .then(response => response.json())
        .then(result => {
            if (result.success) {
                // ✅ Use the enhanced soft deletion handler
                handleSuccessfulSoftDeletion(postId);
                showNotification(result.message || 'The post has been successfully deleted', 'success');
            } else {
                showNotification(result.message || 'An error occurred while deleting the post', 'error');
            }
        })
        .catch(error => {
            console.error('Error deleting post:', error);
            showNotification('An error occurred while deleting the post', 'error');
        })
        .finally(() => {
            setButtonState(this, originalText, false);
        });
}


/**
 * ENHANCED: Handle successful soft deletion with immediate UI updates
 */
function handleSuccessfulSoftDeletion(postId) {
    const modal = document.getElementById('deletePostModal');
    if (modal) modal.classList.add('hidden');

    console.log(`Processing soft deletion for post ${postId}`);

    // 1. Remove the main post immediately
    const postElement = document.querySelector(`article[data-post-id="${postId}"]`);
    if (postElement) {
        console.log(`Removing main post ${postId}`);
        animatePostRemoval(postElement);
    }

    // 2. CRITICAL: Immediately remove all shared posts referencing this post
    setTimeout(() => {
        removeAllSharedPostsOfDeletedPost(postId);
    }, 100);

    // 3. Check if no posts remain and show create post area
    setTimeout(() => {
        checkIfNoPostsRemaining();
    }, 1000);
}

/**
 * ENHANCED: Remove all shared posts that reference the deleted original post
 */
function removeAllSharedPostsOfDeletedPost(originalPostId) {
    console.log(`Looking for shared posts referencing deleted post: ${originalPostId}`);

    // Method 1: Find by data attribute (if exists)
    const sharedPostsByAttribute = document.querySelectorAll(`article[data-shared-post-id="${originalPostId}"]`);
    console.log(`Found ${sharedPostsByAttribute.length} shared posts by data attribute`);

    // Method 2: Find by content analysis (check for shared post structure)
    const allPosts = document.querySelectorAll('article[data-post-id]');
    const sharedPostsByContent = [];

    allPosts.forEach(post => {
        const postId = post.getAttribute('data-post-id');
        if (postId === originalPostId.toString()) return; // Skip the original post

        // Check if this post contains shared content structure
        const sharedContainer = post.querySelector('.border.rounded.p-4.bg-gray-50');
        if (sharedContainer) {
            // This looks like a shared post
            console.log(`Found potential shared post: ${postId}`);
            sharedPostsByContent.push(post);
        }
    });

    console.log(`Found ${sharedPostsByContent.length} shared posts by content analysis`);

    // Combine both methods and remove duplicates
    const allSharedPosts = new Set([...sharedPostsByAttribute, ...sharedPostsByContent]);

    console.log(`Total shared posts to remove: ${allSharedPosts.size}`);

    // Remove all found shared posts
    allSharedPosts.forEach((sharedPost, index) => {
        const sharedPostId = sharedPost.getAttribute('data-post-id');
        console.log(`Removing shared post ${sharedPostId} (${index + 1}/${allSharedPosts.size})`);

        // Add a slight delay for cascade effect
        setTimeout(() => {
            animatePostRemoval(sharedPost);
        }, index * 100);
    });

    // If no shared posts found, try a more aggressive search
    if (allSharedPosts.size === 0) {
        console.log('No shared posts found by normal methods, trying aggressive search...');
        findAndRemoveSharedPostsAggressive(originalPostId);
    }
}

/**
 * Aggressive method to find shared posts when normal methods fail
 */
function findAndRemoveSharedPostsAggressive(originalPostId) {
    const allPosts = document.querySelectorAll('article[data-post-id]');

    allPosts.forEach(post => {
        const postId = post.getAttribute('data-post-id');
        if (postId === originalPostId.toString()) return;

        // Check for shared post indicators in the HTML content
        const postContent = post.innerHTML;

        // Look for shared post patterns
        const hasSharedIndicators =
            postContent.includes('Original poster') ||
            postContent.includes('Original User') ||
            postContent.includes('border rounded p-4 bg-gray-50') ||
            postContent.includes('Original post');

        if (hasSharedIndicators) {
            console.log(`Found shared post via aggressive search: ${postId}`);
            setTimeout(() => {
                animatePostRemoval(post);
            }, Math.random() * 500);
        }
    });
}

/**
 * 🆕 NEW: Update UI for shared posts to show "Original post no longer available"
 */
function updateSharedPostsUI(deletedPostId) {
    // Find any shared posts that might be showing the deleted content
    const sharedPostContainers = document.querySelectorAll('.shared-post-container, .original-post-preview');

    sharedPostContainers.forEach(container => {
        // Check if this container is showing content from the deleted post
        const postIdAttribute = container.getAttribute('data-original-post-id') ||
            container.getAttribute('data-shared-post-id');

        if (postIdAttribute === deletedPostId.toString()) {
            updateSharedPostToShowDeleted(container);
        }
    });
}

/**
 * 🆕 NEW: Update a shared post container to show deleted message
 */
function updateSharedPostToShowDeleted(container) {
    // Create a "no longer available" message
    const deletedMessage = `
        <div class="border rounded-lg p-6 bg-gray-100 text-center">
            <div class="text-gray-500 mb-2">
                <i class="bx bx-info-circle text-2xl"></i>
            </div>
            <p class="text-gray-600 font-medium">Original post is no longer available</p>
            <p class="text-gray-500 text-sm mt-1">This post has been removed by the author</p>
        </div>
    `;

    // Animate the change
    container.style.transition = 'opacity 0.3s ease';
    container.style.opacity = '0.5';

    setTimeout(() => {
        container.innerHTML = deletedMessage;
        container.style.opacity = '1';
    }, 300);
}

/**
 * Enhanced post removal animation with better cleanup
 */
function animatePostRemoval(postElement) {
    if (!postElement || postElement.classList.contains('removing')) {
        return; // Already being removed
    }

    console.log(`Animating removal of post: ${postElement.getAttribute('data-post-id')}`);

    postElement.classList.add('removing');

    // Enhanced animation
    postElement.style.transition = "all 0.6s ease-out";
    postElement.style.transform = "translateY(-20px) scale(0.95)";
    postElement.style.opacity = "0";
    postElement.style.filter = "blur(2px)";
    postElement.style.maxHeight = postElement.offsetHeight + "px";

    // Start collapsing height after initial fade
    setTimeout(() => {
        postElement.style.maxHeight = "0";
        postElement.style.paddingTop = "0";
        postElement.style.paddingBottom = "0";
        postElement.style.marginTop = "0";
        postElement.style.marginBottom = "0";
        postElement.style.borderWidth = "0";
    }, 300);

    // Remove element completely
    setTimeout(() => {
        if (postElement.parentNode) {
            postElement.remove();
            console.log(`Post removed from DOM`);
        }
    }, 600);
}


/**
 * ENHANCED: Check and handle empty feed state
 */
function checkIfNoPostsRemaining() {
    const remainingPosts = document.querySelectorAll('main article:not(.removing)').length;
    console.log(`Remaining posts after deletion: ${remainingPosts}`);

    if (remainingPosts === 0) {
        setTimeout(() => {
            showCreatePostArea();
        }, 600); // Wait for all animations to complete
    }
}


/**
 * Show create post area when no posts remain
 */
function showCreatePostArea() {
    const createPostArea = `
        <div class="bg-white rounded-lg shadow-md p-8 text-center mb-7 animate-fade-in">
            <div class="text-gray-400 mb-4">
                <i class="bx bx-edit text-5xl"></i>
            </div>
            <h3 class="text-lg font-semibold text-gray-700 mb-3">No posts yet</h3>
            <p class="text-gray-500 mb-6">Share your thoughts with the community</p>
            <button data-target="createPostModal"
                    class="open-modal bg-yellow-500 text-white px-6 py-3 rounded-lg hover:bg-yellow-600 transition-colors flex items-center justify-center mx-auto">
                <i class="bx bx-plus-circle mr-2 text-xl"></i>
                Create your first post
            </button>
        </div>
    `;

    const mainElement = document.querySelector('main');
    if (mainElement) {
        mainElement.innerHTML = createPostArea;
        // Reinitialize modal handlers for the new button
        initializeModals();
        console.log('Create post area displayed');
    }
}


// =====================================================
// ENHANCED REAL-TIME UI UPDATES FOR SOFT DELETE
// =====================================================

/**
 * 🆕 NEW: Monitor for soft-deleted posts and update UI accordingly
 */
function monitorSoftDeletedPosts() {
    // This could be called periodically or triggered by server events
    // For now, we'll implement it as a manual refresh mechanism

    const posts = document.querySelectorAll('article[data-post-id]');

    posts.forEach(post => {
        const postId = post.getAttribute('data-post-id');

        // Check if this post or its original post has been soft deleted
        checkPostStatus(postId).then(isDeleted => {
            if (isDeleted) {
                handleSoftDeletedPostDiscovery(post);
            }
        });
    });
}

/**
 * 🆕 NEW: Check if a post has been soft deleted
 * Thay vì tạo endpoint mới, sử dụng GetPostDetails và kiểm tra response
 */
async function checkPostStatus(postId) {
    try {
        const response = await fetch(`/Post/GetPostDetails?id=${postId}`, {
            method: 'GET',
            credentials: 'include'
        });

        if (!response.ok) {
            return true; // If we can't fetch, assume it's deleted
        }

        const result = await response.json();

        // If the API returns success but no post, it's likely deleted
        if (!result.success || !result.post) {
            return true;
        }

        // Check if the post itself is marked as deleted (if API returns this info)
        return result.post.isDeleted || false;
    } catch (error) {
        console.error('Error checking post status:', error);
        return false;
    }
}

/**
 * 🆕 NEW: Handle discovery of a soft-deleted post
 */
function handleSoftDeletedPostDiscovery(postElement) {
    console.log('Discovered soft-deleted post, removing from UI...');

    // Add a subtle indicator before removal
    postElement.style.border = '2px solid #ef4444';
    postElement.style.backgroundColor = '#fee2e2';

    // Add a notice
    const notice = document.createElement('div');
    notice.className = 'bg-red-100 border border-red-300 rounded p-2 mb-2';
    notice.innerHTML = `
        <div class="flex items-center text-red-700 text-sm">
            <i class="bx bx-info-circle mr-2"></i>
            This post is no longer available
        </div>
    `;

    postElement.insertBefore(notice, postElement.firstChild);

    // Remove after a short delay
    setTimeout(() => {
        animatePostRemoval(postElement);
    }, 2000);
}

// =====================================================
// LIKE SYSTEM
// =====================================================
/**
 * ENHANCED: Initialize like buttons with better server state detection
 */
function initializeLikeButtons() {
    console.log('Initializing improved like system...');

    // First, set initial states from server
    setInitialLikeStates();

    // Then initialize all like buttons
    const allLikeButtons = document.querySelectorAll('.like-button, .like-button-modal');

    allLikeButtons.forEach(button => {
        // Remove old listeners to prevent duplicates
        const newButton = button.cloneNode(true);
        button.parentNode.replaceChild(newButton, button);

        newButton.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopPropagation();
            handleLikeClick(this);
        });
    });

    console.log(`Initialized ${allLikeButtons.length} like buttons`);
}

/**
 * ENHANCED: Handle like click with improved state detection
 */
function handleLikeClick(clickedButton) {
    const postId = clickedButton.getAttribute('data-post-id');

    if (!postId) {
        showNotification('Cannot identify post', 'error');
        return;
    }

    // Prevent multiple clicks
    if (clickedButton.classList.contains('processing')) {
        return;
    }

    // Get current state using improved detection
    const isCurrentlyLiked = isButtonLiked(clickedButton);
    const targetState = !isCurrentlyLiked;

    console.log(`Like action: Post ${postId}, Currently: ${isCurrentlyLiked}, Target: ${targetState}`);

    // Optimistic UI update - update all buttons immediately
    updateAllLikeButtons(postId, targetState);

    // Add processing state
    clickedButton.classList.add('processing');

    // Make API request
    submitLikeRequest(postId, clickedButton, isCurrentlyLiked);
}


/**
 * FIXED: Check if button is in liked state
 */
function isButtonLiked(button) {
    const icon = button.querySelector('i');
    if (!icon) return false;

    // Priority check order:
    // 1. Check data-is-liked attribute (most current)
    const dataIsLiked = button.getAttribute('data-is-liked');
    if (dataIsLiked === 'true') return true;
    if (dataIsLiked === 'false') return false;

    // 2. Check icon state
    const hasLikedIcon = icon.classList.contains('bxs-like') &&
        icon.classList.contains('text-blue-500');
    if (hasLikedIcon) return true;

    // 3. Check button classes
    const hasLikedClass = button.classList.contains('liked') ||
        button.classList.contains('text-blue-500');

    return hasLikedClass;
}

/**
 * FIXED: Update all like buttons for a post consistently
 */
function updateAllLikeButtons(postId, isLiked) {
    console.log(`Updating all like buttons for post ${postId} to liked=${isLiked}`);

    // Find all like buttons for this post
    const allButtons = document.querySelectorAll(
        `.like-button[data-post-id="${postId}"], .like-button-modal[data-post-id="${postId}"]`
    );

    console.log(`Found ${allButtons.length} buttons to update`);

    allButtons.forEach((button, index) => {
        console.log(`Updating button ${index + 1}/${allButtons.length}`);
        updateSingleLikeButton(button, isLiked);
    });
}

/**
 * ENHANCED: Update single button state with better state management
 */
function updateSingleLikeButton(button, isLiked) {
    const icon = button.querySelector('i');
    if (!icon) return;

    console.log(`Updating button state: isLiked = ${isLiked}`);

    // Clear all previous states first
    button.classList.remove('liked', 'text-blue-500');
    icon.classList.remove('bx-like', 'bxs-like', 'text-blue-500');

    // Set new state based on isLiked parameter
    if (isLiked) {
        // Liked state - MAIN FEED
        if (button.classList.contains('like-button')) {
            button.classList.add('liked');
            icon.classList.add('bxs-like', 'text-blue-500');
        }
        // Liked state - MODAL
        else if (button.classList.contains('like-button-modal')) {
            button.classList.add('text-blue-500');
            icon.classList.add('bxs-like', 'text-blue-500');
        }
        button.setAttribute('data-is-liked', 'true');
    } else {
        // Not liked state
        icon.classList.add('bx-like');
        button.setAttribute('data-is-liked', 'false');
    }

    console.log(`Button updated: liked=${isLiked}, classes=${button.className}, icon=${icon.className}`);
}

/**
 * FIXED: Submit like request with proper error handling
 */
function submitLikeRequest(postId, clickedButton, originalState) {
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

    if (!token) {
        console.error('CSRF token not found');
        // Revert UI changes
        updateAllLikeButtons(postId, originalState);
        showNotification('Security token missing. Please refresh the page.', 'error');
        clickedButton.classList.remove('processing');
        return;
    }

    fetch(`/Post/Like?id=${postId}`, {
        method: 'POST',
        headers: {
            'RequestVerificationToken': token,
            'Content-Type': 'application/json'
        }
    })
        .then(response => {
            if (!response.ok) {
                throw new Error(`HTTP ${response.status}: ${response.statusText}`);
            }
            return response.json();
        })
        .then(result => {
            console.log('Like API response:', result);

            if (result.success && result.likeCount !== undefined) {
                // Update like count display
                updateLikeCountDisplay(postId, result.likeCount);

                // CRITICAL: Determine final state from API response
                const finalState = !originalState; // Our optimistic state should be correct

                // Verify and update all buttons to ensure consistency
                updateAllLikeButtons(postId, finalState);

                // Store the new server state
                document.querySelectorAll(`.like-button[data-post-id="${postId}"], .like-button-modal[data-post-id="${postId}"]`)
                    .forEach(btn => {
                        btn.setAttribute('data-server-liked', finalState ? 'true' : 'false');
                    });

            } else {
                // API failed - revert to original state
                console.error('Like API failed:', result);
                updateAllLikeButtons(postId, originalState);
                showNotification(result.message || 'Failed to update like', 'error');
            }
        })
        .catch(error => {
            console.error('Like request error:', error);

            // Revert to original state
            updateAllLikeButtons(postId, originalState);
            showNotification('Network error occurred', 'error');
        })
        .finally(() => {
            // Remove processing state
            clickedButton.classList.remove('processing');
        });
}


function handleLikeError(result, postId, originalState, button, targetLikedState) {
    console.error('Error in like API:', result.error);

    const errorDetail = result.error.details || result.error.message || 'Unknown error';

    if (errorDetail.includes('duplicate') || errorDetail.includes('already exists')) {
        console.log(`Ignoring likely duplicate like/unlike operation for post ${postId}`);
    } else {
        revertLikeState(postId, originalState, button);
        showNotification(`Unable to ${targetLikedState ? 'like' : 'unlike'} the post: ${errorDetail}`, 'error');
    }
}

function revertLikeState(postId, originalState, button) {
    updateLikeButtonState(button, originalState);
    syncOtherLikeButtons(postId, originalState);
}

function updateLikeButtonState(button, isLiked) {
    const icon = button.querySelector('i');
    if (!icon) return;

    const isMainButton = button.classList.contains('like-button');
    const isModalButton = button.classList.contains('like-button-modal');

    if (isLiked) {
        if (isMainButton) button.classList.add('liked');
        if (isModalButton) button.classList.add('text-blue-500');

        icon.classList.remove('bx-like');
        icon.classList.add('bxs-like', 'text-blue-500');
    } else {
        if (isMainButton) button.classList.remove('liked');
        if (isModalButton) button.classList.remove('text-blue-500');

        icon.classList.remove('bxs-like', 'text-blue-500');
        icon.classList.add('bx-like');
    }

    button.setAttribute('data-is-liked', isLiked ? 'true' : 'false');
}

function syncOtherLikeButtons(postId, isLiked) {
    const allButtons = document.querySelectorAll(`.like-button[data-post-id="${postId}"], .like-button-modal[data-post-id="${postId}"]`);

    allButtons.forEach(button => {
        updateLikeButtonState(button, isLiked);
    });
}

/**
 * FIXED: Update like count display consistently
 */
function updateLikeCountDisplay(postId, likeCount) {
    console.log(`Updating like count for post ${postId} to ${likeCount}`);

    // Update main feed like count
    const feedLikeElements = document.querySelectorAll(`.like-count[data-post-id="${postId}"]`);
    feedLikeElements.forEach(element => {
        const span = element.querySelector('span');
        if (span) {
            span.innerHTML = `❤️ ${likeCount} Likes`;
        } else {
            element.innerHTML = `❤️ ${likeCount} Likes`;
        }

        // Add animation
        element.style.transition = 'transform 0.2s ease';
        element.style.transform = 'scale(1.05)';
        setTimeout(() => {
            element.style.transform = 'scale(1)';
        }, 200);
    });

    // Update modal like count
    const modalLikeCount = document.querySelector('#viewCommentPostModal .text-pink-600');
    if (modalLikeCount) {
        modalLikeCount.innerHTML = `❤️ ${likeCount} Likes`;

        // Add animation
        modalLikeCount.style.transition = 'transform 0.2s ease';
        modalLikeCount.style.transform = 'scale(1.05)';
        setTimeout(() => {
            modalLikeCount.style.transform = 'scale(1)';
        }, 200);
    }
}

/**
 * FIXED: Initialize like buttons when new content is loaded
 */
function reinitializeLikeButtons(container) {
    console.log('Reinitializing like buttons in container...');

    const likeButtons = container.querySelectorAll('.like-button, .like-button-modal');
    console.log(`Found ${likeButtons.length} like buttons to reinitialize`);

    likeButtons.forEach((button, index) => {
        console.log(`Reinitializing button ${index + 1}/${likeButtons.length}`);

        // Remove old listeners
        const newButton = button.cloneNode(true);
        button.parentNode.replaceChild(newButton, button);

        // Set initial state if it's a new button
        const postElement = newButton.closest('[data-post-id]');
        if (postElement) {
            const serverState = checkServerLikedState(newButton, postElement);
            updateSingleLikeButton(newButton, serverState);
            newButton.setAttribute('data-server-liked', serverState ? 'true' : 'false');
        }

        newButton.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopPropagation();
            handleLikeClick(this);
        });
    });
}

/**
 * CRITICAL FIX: Ensure main feed like buttons reflect server state on page load
 */
function setInitialLikeStates() {
    console.log('Setting initial like states from server data...');

    document.querySelectorAll('article[data-post-id]').forEach(postElement => {
        const postId = postElement.getAttribute('data-post-id');
        const likeButtons = postElement.querySelectorAll('.like-button');

        likeButtons.forEach(button => {
            // CRITICAL: Check multiple indicators for server-provided liked state
            const serverIsLiked = checkServerLikedState(button, postElement);

            console.log(`Post ${postId}: Server liked state = ${serverIsLiked}`);

            // Set initial UI state based on server data
            updateSingleLikeButton(button, serverIsLiked);

            // Store the server state as reference
            button.setAttribute('data-server-liked', serverIsLiked ? 'true' : 'false');
        });
    });
}


/**
 * CRITICAL FIX: Check server liked state from multiple sources
 */
function checkServerLikedState(button, postElement) {
    // Method 1: Check data-server-liked attribute (most reliable)
    const serverLiked = button.getAttribute('data-server-liked');
    if (serverLiked === 'true') {
        console.log('Found server liked state from data-server-liked attribute');
        return true;
    }
    if (serverLiked === 'false') {
        console.log('Found server NOT liked state from data-server-liked attribute');
        return false;
    }

    // Method 2: Check if icon already has liked classes (from Razor rendering)
    const icon = button.querySelector('i');
    if (icon) {
        const hasLikedIcon = icon.classList.contains('bxs-like') ||
            icon.classList.contains('text-blue-500');
        if (hasLikedIcon) {
            console.log('Found liked state from icon classes');
            return true;
        }
    }

    // Method 3: Check if button has liked class
    if (button.classList.contains('liked')) {
        console.log('Found liked state from button class');
        return true;
    }

    // Method 4: Check data-is-liked attribute
    const dataIsLiked = button.getAttribute('data-is-liked');
    if (dataIsLiked === 'true') {
        console.log('Found liked state from data-is-liked attribute');
        return true;
    }

    console.log('No liked state found, defaulting to false');
    return false;
}

function initializeGetLikers() {
    console.log('Initializing get likers...');

    document.querySelectorAll('.like-count').forEach(button => {
        button.addEventListener('click', function () {
            const postId = this.getAttribute('data-post-id');
            if (!postId) {
                showNotification('Không xác định được bài viết', 'error');
                return;
            }

            const likersModal = document.getElementById('likersModal');
            likersModal.classList.remove('hidden');
            loadLikers(postId);
        });
    });
}

function loadLikers(postId) {
    console.log(`Loading likers for post ${postId}...`);

    const likersContent = document.getElementById('likersContent');
    likersContent.innerHTML = '<div class="text-center p-4">Loading list...</div>';

    fetch(`/Post/GetLikers?id=${postId}`)
        .then(response => response.json())
        .then(result => {
            if (result.success && result.users && result.users.length > 0) {
                displayLikersList(result.users, likersContent);
            } else {
                likersContent.innerHTML = '<div class="text-center p-4">No one has liked this post yet</div>';
            }
        })
        .catch(error => {
            console.error('Error loading likers list:', error);
            likersContent.innerHTML = '<div class="text-center p-4 text-red-500">An error occurred while loading the list</div>';
        });
}

function displayLikersList(users, container) {
    let likersHTML = '';
    users.forEach(user => {
        likersHTML += `
            <div class="flex items-center p-3 border-b border-gray-100">
                <img src="${user.profilePicture || '/img/avatar.jpg'}" alt="${user.fullName}" 
                     class="w-10 h-10 rounded-full object-cover">
                <div class="ml-3">
                    <h4 class="font-medium">${user.fullName}</h4>
                    <p class="text-sm text-gray-500">${user.email || ''}</p>
                </div>
            </div>
        `;
    });
    container.innerHTML = likersHTML;
}

// =====================================================
// SHARE SYSTEM
// =====================================================

function initializeSharePost() {
    console.log('Initializing share post...');

    const shareSubmitButton = document.getElementById('shareSubmitBtn');
    if (!shareSubmitButton) return;

    shareSubmitButton.addEventListener('click', handleShareSubmission);
}

function loadPostForSharing(postId) {
    console.log(`Loading post ${postId} for sharing...`);

    const shareElements = getShareElements();
    if (!validateShareElements(shareElements)) return;

    resetShareForm(shareElements);
    fetchPostForShare(postId, shareElements);
}

function getShareElements() {
    return {
        originalPostId: document.getElementById('originalPostId'),
        originalPostPreview: document.getElementById('originalPostPreview'),
        shareForm: document.getElementById('shareForm'),
        shareButton: document.getElementById('shareSubmitBtn')
    };
}

function validateShareElements(elements) {
    if (!elements.originalPostId || !elements.originalPostPreview || !elements.shareForm) {
        console.error('Required share modal elements not found');
        showNotification('Unable to initialize sharing interface', 'error');
        return false;
    }
    return true;
}

function resetShareForm(elements) {
    elements.originalPostId.value = '';
    document.getElementById('shareComment').value = '';
    elements.originalPostPreview.innerHTML = '<div class="flex justify-center items-center p-6"><div class="animate-spin inline-block w-8 h-8 border-4 rounded-full text-yellow-500 border-current border-r-transparent"></div></div>';
}

function fetchPostForShare(postId, elements) {
    fetch(`/Post/GetPostDetails?id=${postId}`)
        .then(response => {
            if (!response.ok) {
                throw new Error(`API error: ${response.status}`);
            }
            return response.json();
        })
        .then(result => {
            if (result.success) {
                // 🔥 KEY FIX: Get the original post for sharing
                const originalPost = getOriginalPostForSharing(result.post);
                setupSharePreview(originalPost, originalPost.postId, elements);
            } else {
                handleShareLoadError(elements);
            }
        })
        .catch(error => {
            console.error('Error loading post data for sharing:', error);
            handleShareLoadError(elements);
        });
}

// 🔥 NEW: Function to get the original post for sharing
function getOriginalPostForSharing(post) {
    console.log('Getting original post for sharing...', post);

    // If this is already an original post (not a share)
    if (!post.sharedPostId) {
        console.log('This is an original post');
        return post;
    }

    // If this is a shared post, traverse to find the original
    let currentPost = post;
    let depth = 0;
    const maxDepth = 10; // Prevent infinite loops

    while (currentPost.sharedPostId && depth < maxDepth) {
        console.log(`Traversing share chain, depth: ${depth}, current shared post ID: ${currentPost.sharedPostId}`);

        if (currentPost.originalPost) {
            // Check if the original post is also a shared post
            if (currentPost.originalPost.sharedPostId) {
                // Continue traversing
                currentPost = currentPost.originalPost;
                depth++;
                console.log(`Found another shared post, continuing traversal...`);
            } else {
                // Found the original post
                console.log('Found original post:', currentPost.originalPost);
                return currentPost.originalPost;
            }
        } else {
            console.warn('No original post data available, breaking chain');
            break;
        }
    }

    console.log('Final post for sharing:', currentPost);
    return currentPost;
}

// 🔥 FIXED: Updated setupSharePreview to use correct post data
function setupSharePreview(originalPost, originalPostId, elements) {
    console.log('Setting up share preview with original post:', originalPost);

    // 🔥 KEY FIX: Set the original post ID correctly
    elements.originalPostId.value = originalPostId;

    let previewHTML = createSharePreviewHTML(originalPost, originalPostId);
    elements.originalPostPreview.innerHTML = previewHTML;

    if (elements.shareButton) {
        elements.shareButton.disabled = false;
    }
}

// 🔥 FIXED: Updated createSharePreviewHTML to show correct user info
function createSharePreviewHTML(originalPost, originalPostId) {
    console.log('Creating share preview HTML for original post:', originalPost);

    // 🔥 KEY FIX: Use original post's user information
    let previewHTML = `
        <div class="flex items-center mb-2">
            <img src="${originalPost.userProfilePicture || '/img/avatar.jpg'}" alt="Original Author Avatar" 
                 class="w-8 h-8 rounded-full">
            <span class="ml-2 font-medium text-sm">
                ${originalPost.userFullName || 'Original Author'}
            </span>
        </div>
        <p class="text-gray-800 text-sm">
            ${originalPost.content || 'No content'}
        </p>
    `;

    // Handle images from original post
    const images = prepareShareImages(originalPost);
    if (images.length > 0) {
        previewHTML += createShareImagePreview(images, originalPostId);
        window.sharePreviewImagesMap[originalPostId] = [...images];
    }

    // 🔥 NEW: Handle Event from original post
    if (originalPost.event && !originalPost.event.isDelete) {
        previewHTML += `
            <div class="mt-3 p-3 bg-blue-50 rounded-lg border border-blue-200">
                <div class="flex items-center gap-2 mb-2">
                    <i class="bx bx-calendar-event text-blue-600"></i>
                    <span class="font-medium text-blue-800">Event: ${originalPost.event.name}</span>
                </div>
                <p class="text-sm text-blue-700">${originalPost.event.description || ''}</p>
                ${originalPost.event.startDate ? `
                    <p class="text-xs text-blue-600 mt-1">
                        📅 ${new Date(originalPost.event.startDate).toLocaleDateString('vi-VN')}
                    </p>
                ` : ''}
            </div>
        `;
    }

    // 🔥 NEW: Handle Document from original post
    if (originalPost.document && !originalPost.document.isDeleted) {
        previewHTML += `
            <div class="mt-3 p-3 bg-green-50 rounded-lg border border-green-200">
                <div class="flex items-center gap-2 mb-2">
                    <i class="bx bx-file text-green-600"></i>
                    <span class="font-medium text-green-800">Document: ${originalPost.document.title}</span>
                </div>
                <p class="text-sm text-green-700">${originalPost.document.description || ''}</p>
                <div class="flex items-center gap-4 mt-2 text-xs text-green-600">
                    <span>📄 ${originalPost.document.fileType?.toUpperCase()}</span>
                    <span>⬇️ ${originalPost.document.downloadCount} downloads</span>
                </div>
            </div>
        `;
    }

    return previewHTML;
}

function prepareShareImages(post) {
    const images = post.imageUrls || [];
    if (post.mediaUrl && !images.includes(post.mediaUrl)) {
        images.unshift(post.mediaUrl);
    }
    return images;
}

function createShareImagePreview(images, postId) {
    let imageHTML = `
        <div class="main-img-container rounded-lg shadow-lg w-full overflow-hidden my-2">
            <img id="sharePreviewMainImage-${postId}" src="${images[0]}" alt="Post Image"
                 class="w-full h-full object-cover max-h-56">
        </div>
    `;

    if (images.length > 1) {
        imageHTML += `<div class="flex justify-center space-x-2 overflow-x-auto py-2">`;
        images.forEach((img, index) => {
            imageHTML += `
                <div class="h-12 w-12 overflow-hidden rounded-lg border cursor-pointer hover:shadow-md transition
                          ${index === 0 ? "ring-2 ring-blue-500" : ""}" 
                     onclick="changeSharePreviewImage('${postId}', ${index})">
                    <img src="${img}"
                         data-index="${index}"
                         alt="Thumbnail ${index}"
                         class="object-cover w-full h-full share-thumbnail-${postId}">
                </div>
            `;
        });
        imageHTML += `</div>`;
    }

    return imageHTML;
}

function handleShareLoadError(elements) {
    elements.originalPostPreview.innerHTML = `
        <div class="p-4 text-center text-red-500">
            <i class="bx bx-error-circle text-3xl mb-2"></i>
            <p>Error loading post</p>
        </div>`;

    if (elements.shareButton) {
        elements.shareButton.disabled = true;
    }
}

function handleShareSubmission() {
    const shareData = getShareFormData();
    if (!validateShareData(shareData)) return;

    const originalText = this.textContent;
    setButtonState(this, 'Đang chia sẻ...', true);
    submitShareRequest(shareData, this, originalText);
}

function getShareFormData() {
    return {
        originalPostId: document.getElementById('originalPostId').value,
        customContent: document.getElementById('shareComment').value,
        accessModifier: document.querySelector('#shareForm select[name="AccessModifier"]').value
    };
}

function validateShareData(data) {
    if (!data.originalPostId) {
        showNotification('Không xác định được bài viết cần chia sẻ', 'error');
        return false;
    }
    return true;
}

function submitShareRequest(data, button, originalText) {
    const token = document.querySelector('#shareForm input[name="__RequestVerificationToken"]').value;

    fetch('/Post/Share', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': token
        },
        body: JSON.stringify({
            originalPostId: parseInt(data.originalPostId),
            customContent: data.customContent,
            accessModifier: data.accessModifier
        })
    })
        .then(response => response.json())
        .then(result => {
            if (result.success) {
                document.getElementById('shareModal').classList.add('hidden');
                showNotification(result.message, 'success');
                setTimeout(() => window.location.reload(), 1000);
            } else {
                showNotification(result.message, 'error');
            }
        })
        .catch(error => {
            console.error('Error while sharing the post:', error);
            showNotification('An error occurred while sharing the post', 'error');
        })
        .finally(() => {
            setButtonState(button, originalText, false);
        });
}

// =====================================================
// IMAGE NAVIGATION FUNCTIONS
// =====================================================

function changePostMainImage(postId, imageIndex, event) {
    if (event) {
        event.preventDefault();
        event.stopPropagation();
    }

    const images = window.postImagesMap[postId];
    if (!images || images.length <= imageIndex) return false;

    const mainImage = document.getElementById(`mainPostImage-${postId}`);
    if (mainImage) {
        mainImage.src = images[imageIndex];
        mainImage.setAttribute('onclick', `openImageGallery(${postId}, ${imageIndex}, event)`);
    }

    updateThumbnailSelection(postId, imageIndex, 'thumbnail');
    return false;
}

function changeSharedPostMainImage(postId, imageIndex) {
    const images = window.postImagesMap[postId];
    if (!images || images.length <= imageIndex) return;

    const mainImage = document.getElementById(`mainSharedImage-${postId}`);
    if (mainImage) {
        mainImage.src = images[imageIndex];
        mainImage.setAttribute('onclick', `openImageGallery(${postId}, ${imageIndex})`);
    }

    updateThumbnailSelection(postId, imageIndex, 'shared-thumbnail');
}

// 🔥 FIXED: Update window function
window.changeSharePreviewImage = function (postId, imageIndex) {
    const images = window.sharePreviewImagesMap[postId];
    if (!images || images.length <= imageIndex) return;

    const mainImage = document.getElementById(`sharePreviewMainImage-${postId}`);
    if (mainImage) {
        mainImage.src = images[imageIndex];
    }

    updateThumbnailSelection(postId, imageIndex, 'share-thumbnail');
}

// Helper function to update thumbnail selection
function updateThumbnailSelection(postId, selectedIndex, thumbnailClass) {
    const thumbnails = document.querySelectorAll(`.${thumbnailClass}-${postId}`);
    thumbnails.forEach(thumb => {
        const thumbContainer = thumb.parentElement;
        const thumbIndex = parseInt(thumb.getAttribute('data-index'));

        if (thumbIndex === selectedIndex) {
            thumbContainer.classList.add('ring-2', 'ring-blue-500');
        } else {
            thumbContainer.classList.remove('ring-2', 'ring-blue-500');
        }
    });
}

// =====================================================
// ENHANCED COMMENT SYSTEM WITH REAL-TIME UPDATES, MENTION SUPPORT & AUTO-SHOW REPLY BRANCHES
// =====================================================

function initializeComments() {
    console.log('Initializing enhanced comment system with real-time updates, mention support, and auto-show reply branches...');

    setupMainFeedCommentSubmission();
    setupCommentActions();
    setupCommentModals();
}

function setupMainFeedCommentSubmission() {
    document.querySelectorAll('.comment-input:not(#viewCommentPostModal .commentInput)').forEach(input => {
        const newInput = input.cloneNode(true);
        input.parentNode.replaceChild(newInput, input);

        // Setup mention functionality
        setupMentionInput(newInput);

        newInput.addEventListener('keypress', function (e) {
            if (e.key === 'Enter') {
                e.preventDefault();
                const postId = this.getAttribute('data-post-id');
                const content = this.value.trim();

                if (content && postId) {
                    // Extract mentioned users and submit comment
                    const mentionedUsers = extractMentionedUsers(content);
                    addComment(postId, content, this, null, mentionedUsers);
                }
            }
        });
    });
}

function setupCommentActions() {
    document.addEventListener('click', function (e) {
        // Edit comment button
        if (e.target.closest('.edit-comment-btn')) {
            e.preventDefault();
            e.stopPropagation();

            const button = e.target.closest('.edit-comment-btn');
            const commentId = button.getAttribute('data-comment-id');

            if (commentId) {
                openEditCommentModal(commentId);
            }
        }

        // Delete comment button
        if (e.target.closest('.delete-comment-btn')) {
            e.preventDefault();
            e.stopPropagation();

            const button = e.target.closest('.delete-comment-btn');
            const commentId = button.getAttribute('data-comment-id');

            if (commentId) {
                openDeleteCommentModal(commentId);
            }
        }

        // Like comment button
        if (e.target.closest('.like-comment-button')) {
            e.preventDefault();
            e.stopPropagation();

            const button = e.target.closest('.like-comment-button');
            const commentId = button.getAttribute('data-comment-id');

            if (commentId) {
                likeComment(commentId, button);
            }
        }

        // Reply button
        if (e.target.closest('.reply-comment-btn')) {
            e.preventDefault();
            e.stopPropagation();

            const button = e.target.closest('.reply-comment-btn');
            const commentId = button.getAttribute('data-comment-id');
            const userName = button.getAttribute('data-user-name');
            const depth = parseInt(button.getAttribute('data-depth') || '0');

            if (commentId) {
                showReplyForm(commentId, userName, depth);
            }
        }

        // Toggle comment replies button
        if (e.target.closest('.toggle-comment-replies')) {
            e.preventDefault();
            e.stopPropagation();

            const button = e.target.closest('.toggle-comment-replies');
            const commentId = button.getAttribute('data-comment-id');

            if (commentId) {
                toggleCommentReplies(commentId);
            }
        }

        // Toggle nested replies button
        if (e.target.closest('.toggle-nested-replies')) {
            e.preventDefault();
            e.stopPropagation();

            const button = e.target.closest('.toggle-nested-replies');
            const commentId = button.getAttribute('data-comment-id');

            if (commentId) {
                toggleNestedReplies(commentId);
            }
        }

        // Close dropdown when clicking outside
        if (!e.target.closest('.chat-dropdown') && !e.target.closest('button[onclick*="toggleDropdown"]')) {
            document.querySelectorAll('.chat-dropdown').forEach(dropdown => {
                dropdown.classList.add('hidden');
            });
        }
    });
}

/**
 * ENHANCED: Store UI state with better tracking
 */
function storeCommentUIState() {
    commentUIState.openReplies.clear();
    commentUIState.openNestedReplies.clear();

    // Store open main reply containers
    document.querySelectorAll('.replies-container:not(.hidden)').forEach(container => {
        const commentId = container.id.replace('replies-container-', '');
        commentUIState.openReplies.add(commentId);
    });

    // Store open nested reply containers  
    document.querySelectorAll('.nested-replies-container:not(.hidden)').forEach(container => {
        const commentId = container.id.replace('nested-replies-container-', '');
        commentUIState.openNestedReplies.add(commentId);
    });

    console.log('Stored UI state:', {
        openReplies: Array.from(commentUIState.openReplies),
        openNestedReplies: Array.from(commentUIState.openNestedReplies)
    });
}

/**
 * ENHANCED: Restore UI state with improved nested replies handling
 */
function restoreCommentUIState() {
    console.log('Restoring UI state:', {
        openReplies: Array.from(commentUIState.openReplies),
        openNestedReplies: Array.from(commentUIState.openNestedReplies),
        autoShowReplies: Array.from(commentUIState.autoShowReplies)
    });

    // First restore regular reply containers
    commentUIState.openReplies.forEach(commentId => {
        const container = document.getElementById(`replies-container-${commentId}`);
        const button = document.querySelector(`[data-comment-id="${commentId}"] .toggle-comment-replies`);

        if (container && button) {
            container.classList.remove('hidden');
            const replyCount = parseInt(button.getAttribute('data-reply-count') || '0');
            const icon = button.querySelector('i');
            if (icon) icon.className = 'bx bx-chevron-up mr-1';
            button.innerHTML = `<i class="bx bx-chevron-up mr-1"></i>Hide ${replyCount} ${replyCount === 1 ? 'reply' : 'replies'}`;
        }
    });

    // Auto-show replies that were just created
    commentUIState.autoShowReplies.forEach(commentId => {
        const container = document.getElementById(`replies-container-${commentId}`);
        const button = document.querySelector(`[data-comment-id="${commentId}"] .toggle-comment-replies`);

        if (container && button && container.classList.contains('hidden')) {
            container.classList.remove('hidden');
            const replyCount = parseInt(button.getAttribute('data-reply-count') || '0');
            const icon = button.querySelector('i');
            if (icon) icon.className = 'bx bx-chevron-up mr-1';
            button.innerHTML = `<i class="bx bx-chevron-up mr-1"></i>Hide ${replyCount} ${replyCount === 1 ? 'reply' : 'replies'}`;
        }
    });

    // Delay nested replies restoration to ensure DOM is ready
    setTimeout(() => {
        commentUIState.openNestedReplies.forEach(commentId => {
            const container = document.getElementById(`nested-replies-container-${commentId}`);
            const button = document.querySelector(`[data-comment-id="${commentId}"] .toggle-nested-replies`);

            if (container) {
                console.log(`Found nested container for comment ${commentId}, showing it...`);
                container.classList.remove('hidden');
                container.style.opacity = '0';
                container.style.transform = 'translateY(-10px)';

                requestAnimationFrame(() => {
                    container.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
                    container.style.opacity = '1';
                    container.style.transform = 'translateY(0)';
                });

                if (button) {
                    const replyCount = parseInt(button.getAttribute('data-reply-count') || '0');
                    const icon = button.querySelector('i');
                    if (icon) icon.className = 'bx bx-chevron-up mr-1';
                    button.innerHTML = `<i class="bx bx-chevron-up mr-1"></i>Hide ${replyCount} ${replyCount === 1 ? 'reply' : 'replies'}`;
                }
            }
        });

        // Clear auto-show state after restoration
        commentUIState.autoShowReplies.clear();

        // Initialize mention handlers only once after UI is fully restored
        setTimeout(() => {
            if (!window.mentionsInitialized) {
                setupMentionClickHandlers();
                processExistingComments();
                window.mentionsInitialized = true;
            }
        }, 300);
    }, 200);
}

/**
 * ENHANCED: Real-time comment addition with immediate UI updates, mention support, and auto-show reply branches
 */
function addComment(postId, content, inputElement, parentCommentId = null, mentionedUsers = []) {
    if (isSubmittingComment) {
        console.log('Comment submission already in progress');
        return;
    }

    if (!postId || !content || !inputElement) {
        console.error('Invalid parameters for addComment');
        return;
    }

    const isReply = parentCommentId !== null;
    const actionType = isReply ? 'reply' : 'comment';

    const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
    if (!token) {
        console.error('CSRF token not found');
        showNotification('Security token missing. Please refresh the page.', 'error');
        return;
    }

    isSubmittingComment = true;

    // Show loading state
    inputElement.disabled = true;
    const originalPlaceholder = inputElement.placeholder;
    inputElement.placeholder = `Đang gửi ${actionType}...`;

    const requestData = {
        postId: parseInt(postId),
        content: content
    };

    if (parentCommentId) {
        requestData.parentCommentId = parseInt(parentCommentId);
    }

    // Add mentioned users if any
    if (mentionedUsers && mentionedUsers.length > 0) {
        requestData.mentionedUsers = mentionedUsers;
    }

    fetch('/Comment/AddComment', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': token
        },
        body: JSON.stringify(requestData)
    })
        .then(response => {
            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }
            return response.json();
        })
        .then(result => {
            if (result.success) {
                inputElement.value = '';
                // Clear mentioned users from input
                if (inputElement.mentionedUsers) {
                    inputElement.mentionedUsers = [];
                }
                showNotification(result.message || `Successfully added ${actionType}`, 'success');

                if (isReply) {
                    hideReplyForm(parentCommentId);
                    handleReplyAddedRealTimeWithAutoShow(parentCommentId, postId, result.comment);
                } else {
                    updateCommentCountRealTime(postId, 1);
                    refreshCommentsWithState(postId);
                }
            } else {
                showNotification(result.message || `An error occurred while adding ${actionType}`, 'error');
            }
        })
        .catch(error => {
            console.error(`Error adding ${actionType}:`, error);
            showNotification(`An error occurred while adding ${actionType}`, 'error');
        })
        .finally(() => {
            inputElement.disabled = false;
            inputElement.placeholder = originalPlaceholder;
            isSubmittingComment = false;
        });
}

/**
 * ENHANCED: Handle reply addition with better parent detection and auto-show
 */
function handleReplyAddedRealTimeWithAutoShow(parentCommentId, postId, newComment) {
    console.log(`Handling reply addition for parent: ${parentCommentId}, post: ${postId}`);

    const replyDepth = determineReplyDepth(parentCommentId);
    console.log(`Determined reply depth: ${replyDepth} for parent comment: ${parentCommentId}`);

    if (replyDepth > 0) {
        // This is a nested reply (reply to a reply)
        console.log(`Processing as nested reply...`);
        handleNestedReplyAddedRealTimeWithAutoShow(parentCommentId, postId);
    } else {
        // This is a direct reply to root comment
        console.log(`Processing as direct reply...`);
        handleDirectReplyAddedRealTimeWithAutoShow(parentCommentId, postId);
    }
}


/**
 * ENHANCED: Handle direct reply with immediate UI update and auto-show
 */
function handleDirectReplyAddedRealTimeWithAutoShow(parentCommentId, postId) {
    console.log(`Handling direct reply for parent: ${parentCommentId}`);

    const toggleButton = document.querySelector(`[data-comment-id="${parentCommentId}"] .toggle-comment-replies`);

    if (toggleButton) {
        const currentCount = parseInt(toggleButton.getAttribute('data-reply-count') || '0');
        const newCount = currentCount + 1;

        // Update button immediately
        updateToggleButtonRealTime(toggleButton, newCount, true);

        // Mark this comment for auto-show after refresh
        commentUIState.autoShowReplies.add(parentCommentId);
        commentUIState.openReplies.add(parentCommentId);

        console.log(`Updated direct reply button for ${parentCommentId}, new count: ${newCount}`);
    } else {
        // Create new toggle button and mark for auto-show
        addToggleButtonToParentComment(parentCommentId, 1);
        commentUIState.autoShowReplies.add(parentCommentId);
        commentUIState.openReplies.add(parentCommentId);

        console.log(`Created new toggle button for ${parentCommentId}`);
    }

    // Update comment count and refresh
    updateCommentCountRealTime(postId, 1);
    refreshCommentsWithState(postId);
}

/**
 * ENHANCED: Handle nested reply addition with real-time updates and auto-show functionality
 * Fixed to properly auto-show all levels of nested replies
 */
function handleNestedReplyAddedRealTimeWithAutoShow(parentCommentId, postId) {
    console.log(`Handling nested reply for parent: ${parentCommentId}`);

    // Find the root comment ID (top-level comment in the thread)
    const rootCommentId = findRootCommentId(parentCommentId);
    console.log(`Root comment ID: ${rootCommentId}`);

    if (rootCommentId) {
        // Ensure root replies container is open and marked for auto-show
        commentUIState.openReplies.add(rootCommentId);
        commentUIState.autoShowReplies.add(rootCommentId);
        console.log(`Added root comment ${rootCommentId} to auto-show`);

        // Also ensure all parent containers in the hierarchy are open
        const parentHierarchy = getParentCommentHierarchy(parentCommentId);
        console.log(`Parent hierarchy:`, parentHierarchy);

        parentHierarchy.forEach(parentId => {
            commentUIState.openReplies.add(parentId);
            commentUIState.openNestedReplies.add(parentId);
            commentUIState.autoShowReplies.add(parentId);
            console.log(`Added parent comment ${parentId} to auto-show`);
        });
    }

    // Update nested reply count for parent and ensure it's visible
    const nestedToggleButton = document.querySelector(`[data-comment-id="${parentCommentId}"] .toggle-nested-replies`);
    if (nestedToggleButton) {
        const currentCount = parseInt(nestedToggleButton.getAttribute('data-reply-count') || '0');
        const newCount = currentCount + 1;

        updateToggleButtonRealTime(nestedToggleButton, newCount, true);
        console.log(`Updated nested toggle button for ${parentCommentId}, new count: ${newCount}`);

        // CRITICAL FIX: Mark nested container for auto-show
        commentUIState.openNestedReplies.add(parentCommentId);
        console.log(`Added parent comment ${parentCommentId} to nested replies`);

        // ADDITIONAL FIX: Auto-show nested container immediately if it exists
        const nestedContainer = document.getElementById(`nested-replies-container-${parentCommentId}`);
        if (nestedContainer) {
            if (nestedContainer.classList.contains('hidden')) {
                nestedContainer.classList.remove('hidden');
                nestedContainer.style.opacity = '0';
                nestedContainer.style.transform = 'translateY(-10px)';

                requestAnimationFrame(() => {
                    nestedContainer.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
                    nestedContainer.style.opacity = '1';
                    nestedContainer.style.transform = 'translateY(0)';
                });
                console.log(`Auto-showed nested container for ${parentCommentId}`);
            }
        } else {
            console.log(`No nested container found for ${parentCommentId}, will create one`);
            // Create a new nested container if it doesn't exist
            const parentCommentElement = document.querySelector(`[data-comment-id="${parentCommentId}"]`);
            if (parentCommentElement) {
                const newNestedContainer = document.createElement('div');
                newNestedContainer.id = `nested-replies-container-${parentCommentId}`;
                newNestedContainer.className = 'nested-replies-container mt-2 hidden';
                parentCommentElement.appendChild(newNestedContainer);
                console.log(`Created new nested container for ${parentCommentId}`);
            }
        }
    } else {
        console.log(`No nested toggle button found for ${parentCommentId}`);
        // If no nested toggle button exists, still mark for auto-show
        commentUIState.openNestedReplies.add(parentCommentId);

        // Try to find or create the nested container
        const parentCommentElement = document.querySelector(`[data-comment-id="${parentCommentId}"]`);
        if (parentCommentElement) {
            let nestedContainer = parentCommentElement.querySelector('.nested-replies-container');
            if (!nestedContainer) {
                // Create a new nested container if it doesn't exist
                nestedContainer = document.createElement('div');
                nestedContainer.id = `nested-replies-container-${parentCommentId}`;
                nestedContainer.className = 'nested-replies-container mt-2';
                parentCommentElement.appendChild(nestedContainer);
                console.log(`Created new nested container for ${parentCommentId}`);
            }

            // Show the container
            nestedContainer.classList.remove('hidden');
            nestedContainer.style.opacity = '0';
            nestedContainer.style.transform = 'translateY(-10px)';

            requestAnimationFrame(() => {
                nestedContainer.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
                nestedContainer.style.opacity = '1';
                nestedContainer.style.transform = 'translateY(0)';
            });
            console.log(`Auto-showed nested container for ${parentCommentId}`);
        }
    }

    // Update root comment total count
    const parentToggleButton = document.querySelector(`[data-comment-id="${rootCommentId}"] .toggle-comment-replies`);
    if (parentToggleButton) {
        const currentTotal = parseInt(parentToggleButton.getAttribute('data-reply-count') || '0');
        const newTotal = currentTotal + 1;
        updateToggleButtonRealTime(parentToggleButton, newTotal, true);
        console.log(`Updated root comment ${rootCommentId} count to ${newTotal}`);
    }

    updateCommentCountRealTime(postId, 1);
    refreshCommentsWithState(postId);
}

/**
 * Get the hierarchy of parent comments for a given comment ID
 */
function getParentCommentHierarchy(commentId) {
    const hierarchy = [];
    let currentId = commentId;

    while (currentId) {
        const parentId = getParentCommentId(currentId);
        if (parentId) {
            hierarchy.push(parentId);
            currentId = parentId;
        } else {
            break;
        }
    }

    return hierarchy;
}

/**
 * ENHANCED: Update toggle button state in real-time
 */
function updateToggleButtonRealTime(button, newCount, isOpen) {
    button.setAttribute('data-reply-count', newCount);
    const icon = button.querySelector('i');

    if (isOpen) {
        if (icon) icon.className = 'bx bx-chevron-up mr-1';
        button.innerHTML = `<i class="bx bx-chevron-up mr-1"></i>Hide ${newCount} ${newCount === 1 ? 'reply' : 'replies'}`;
    } else {
        if (icon) icon.className = 'bx bx-chevron-down mr-1';
        button.innerHTML = `<i class="bx bx-chevron-down mr-1"></i>${newCount} ${newCount === 1 ? 'reply' : 'replies'}`;
    }
}

/**
 * ENHANCED: Update comment count in real-time across all locations
 */
function updateCommentCountRealTime(postId, change) {
    // Update main feed comment count
    updateMainFeedCommentCount(postId, change);

    // Update modal comment count
    const modalCountElement = document.querySelector('#viewCommentPostModal .text-yellow-600');
    if (modalCountElement) {
        const matches = modalCountElement.textContent.match(/(\d+)/);
        const currentCount = matches ? parseInt(matches[1]) : 0;
        const newCount = Math.max(0, currentCount + change);

        // Animate the change
        modalCountElement.style.transition = 'transform 0.2s ease';
        modalCountElement.style.transform = 'scale(1.1)';
        modalCountElement.textContent = `💬 ${newCount} Comments`;

        setTimeout(() => {
            modalCountElement.style.transform = 'scale(1)';
        }, 200);
    }
}

/**
 * ENHANCED: Refresh comments while preserving UI state and auto-show functionality
 */
function refreshCommentsWithState(postId) {
    storeCommentUIState();

    setTimeout(() => {
        loadPostComments(postId);
    }, 300);
}

/**
 * ENHANCED: Determine reply depth with improved DOM analysis
 */
function determineReplyDepth(commentId) {
    const commentElement = document.querySelector(`[data-comment-id="${commentId}"]`);
    if (!commentElement) {
        console.warn(`Comment element not found for depth determination: ${commentId}`);
        return 0;
    }

    // Method 1: Check explicit depth attribute
    if (commentElement.hasAttribute('data-depth')) {
        const depth = parseInt(commentElement.getAttribute('data-depth') || '0');
        console.log(`Found explicit depth for comment ${commentId}: ${depth}`);
        return depth;
    }

    // Method 2: Check if it's in a nested-replies-container
    if (commentElement.closest('.nested-replies-container')) {
        console.log(`Comment ${commentId} is in nested container, depth > 0`);
        return 1; // At least depth 1 if in nested container
    }

    // Method 3: Check if it has nested-reply class
    if (commentElement.classList.contains('nested-reply')) {
        const depth = parseInt(commentElement.getAttribute('data-depth') || '1');
        console.log(`Comment ${commentId} has nested-reply class, depth: ${depth}`);
        return depth;
    }

    // Method 4: Count nested levels by DOM structure
    let depth = 0;
    let currentElement = commentElement;

    while (currentElement && currentElement !== document.body) {
        if (currentElement.classList.contains('nested-replies-container') ||
            currentElement.classList.contains('replies-container')) {
            depth++;
        }
        currentElement = currentElement.parentElement;
    }

    console.log(`Calculated depth for comment ${commentId}: ${depth}`);
    return Math.max(0, depth - 1); // Subtract 1 because replies-container doesn't count as depth
}

/**
 * ENHANCED: Find root comment ID for nested replies with improved logic
 */
function findRootCommentId(commentId) {
    console.log(`Finding root comment for ${commentId}`);

    const commentElement = document.querySelector(`[data-comment-id="${commentId}"]`);
    if (!commentElement) {
        console.warn(`Comment element not found for ID: ${commentId}`);
        return null;
    }

    // Method 1: Look for the comment thread container (most reliable)
    const commentThread = commentElement.closest('.comment-thread');
    if (commentThread) {
        const rootId = commentThread.getAttribute('data-comment-id');
        if (rootId) {
            console.log(`Found root comment ID via comment-thread: ${rootId} for comment: ${commentId}`);
            return rootId;
        }
    }

    // Method 2: Look for replies container and extract parent ID
    const repliesContainer = commentElement.closest('.replies-container');
    if (repliesContainer) {
        const containerId = repliesContainer.id;
        const rootId = containerId.replace('replies-container-', '');
        console.log(`Found root comment ID via replies-container: ${rootId} for comment: ${commentId}`);
        return rootId;
    }

    // Method 3: Look for nested-replies container and work backwards
    const nestedContainer = commentElement.closest('.nested-replies-container');
    if (nestedContainer) {
        const parentRepliesContainer = nestedContainer.closest('.replies-container');
        if (parentRepliesContainer) {
            const rootId = parentRepliesContainer.id.replace('replies-container-', '');
            console.log(`Found root comment ID via nested container: ${rootId} for comment: ${commentId}`);
            return rootId;
        }
    }

    // Method 4: Traverse up DOM to find root level comment
    let currentElement = commentElement;
    while (currentElement && currentElement !== document.body) {
        if (currentElement.classList.contains('comment-thread')) {
            const rootId = currentElement.getAttribute('data-comment-id');
            if (rootId) {
                console.log(`Found root comment ID via DOM traversal: ${rootId} for comment: ${commentId}`);
                return rootId;
            }
        }
        currentElement = currentElement.parentElement;
    }

    console.warn(`Could not find root comment ID for comment: ${commentId}`);
    return null;
}

/**
 * ENHANCED: Toggle comment replies with smooth animations
 */
function toggleCommentReplies(commentId) {
    const container = document.getElementById(`replies-container-${commentId}`);
    const button = document.querySelector(`[data-comment-id="${commentId}"] .toggle-comment-replies`);

    if (!container || !button) return;

    const isHidden = container.classList.contains('hidden');
    const replyCount = parseInt(button.getAttribute('data-reply-count') || '0');

    if (isHidden) {
        // Show replies with animation
        container.classList.remove('hidden');
        container.style.opacity = '0';
        container.style.transform = 'translateY(-10px)';

        requestAnimationFrame(() => {
            container.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
            container.style.opacity = '1';
            container.style.transform = 'translateY(0)';
        });

        updateToggleButtonRealTime(button, replyCount, true);
        commentUIState.openReplies.add(commentId);
    } else {
        // Hide replies with animation
        container.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
        container.style.opacity = '0';
        container.style.transform = 'translateY(-10px)';

        setTimeout(() => {
            container.classList.add('hidden');
            container.style.removeProperty('opacity');
            container.style.removeProperty('transform');
            container.style.removeProperty('transition');
        }, 300);

        updateToggleButtonRealTime(button, replyCount, false);
        commentUIState.openReplies.delete(commentId);
    }
}

/**
 * ENHANCED: Toggle nested replies with smooth animations
 */
function toggleNestedReplies(commentId) {
    console.log(`Toggling nested replies for comment ${commentId}...`);

    const container = document.getElementById(`nested-replies-container-${commentId}`);
    const button = document.querySelector(`[data-comment-id="${commentId}"] .toggle-nested-replies`);

    if (!container || !button) {
        console.warn(`Could not find nested container or button for comment ${commentId}`);
        return;
    }

    const isHidden = container.classList.contains('hidden');
    const replyCount = parseInt(button.getAttribute('data-reply-count') || '0');

    if (isHidden) {
        // Show nested replies with animation
        container.classList.remove('hidden');
        container.style.opacity = '0';
        container.style.transform = 'translateY(-10px)';

        requestAnimationFrame(() => {
            container.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
            container.style.opacity = '1';
            container.style.transform = 'translateY(0)';
        });

        updateToggleButtonRealTime(button, replyCount, true);
        commentUIState.openNestedReplies.add(commentId);
    } else {
        // Hide nested replies with animation
        container.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
        container.style.opacity = '0';
        container.style.transform = 'translateY(-10px)';

        setTimeout(() => {
            container.classList.add('hidden');
            container.style.removeProperty('opacity');
            container.style.removeProperty('transform');
            container.style.removeProperty('transition');
        }, 300);

        updateToggleButtonRealTime(button, replyCount, false);
        commentUIState.openNestedReplies.delete(commentId);
    }
}

function setupCommentModals() {
    // Save comment edit
    const saveCommentEditBtn = document.getElementById('saveCommentEdit');
    if (saveCommentEditBtn) {
        const newSaveBtn = saveCommentEditBtn.cloneNode(true);
        saveCommentEditBtn.parentNode.replaceChild(newSaveBtn, saveCommentEditBtn);
        newSaveBtn.addEventListener('click', updateComment);
    }

    // Confirm delete comment
    const confirmDeleteBtn = document.getElementById('confirmDeleteComment');
    if (confirmDeleteBtn) {
        const newDeleteBtn = confirmDeleteBtn.cloneNode(true);
        confirmDeleteBtn.parentNode.replaceChild(newDeleteBtn, confirmDeleteBtn);
        newDeleteBtn.addEventListener('click', deleteCommentEnhanced);
    }

    // Close modal handlers
    document.querySelectorAll('#editCommentModal .close-modal, #deleteCommentModal .close-modal').forEach(btn => {
        const newBtn = btn.cloneNode(true);
        btn.parentNode.replaceChild(newBtn, btn);

        newBtn.addEventListener('click', function () {
            this.closest('.modal').classList.add('hidden');
        });
    });

    // Close on outside click
    document.querySelectorAll('#editCommentModal, #deleteCommentModal').forEach(modal => {
        modal.onclick = null;

        modal.addEventListener('click', function (e) {
            if (e.target === this) {
                this.classList.add('hidden');
            }
        });
    });
}

function addToggleButtonToParentComment(commentId, replyCount = 1) {
    const commentFooter = document.querySelector(`[data-comment-id="${commentId}"] .flex.items-center.mt-2`);

    if (commentFooter && !commentFooter.querySelector('.toggle-comment-replies')) {
        const toggleButtonHTML = createToggleRepliesButton(commentId, replyCount);
        commentFooter.insertAdjacentHTML('beforeend', toggleButtonHTML);
    }
}

function createToggleRepliesButton(commentId, replyCount) {
    return `
        <button class="toggle-comment-replies text-blue-600 hover:underline font-medium" 
                data-comment-id="${commentId}"
                data-reply-count="${replyCount}">
            <i class="bx bx-chevron-down mr-1"></i>${replyCount} ${replyCount === 1 ? 'reply' : 'replies'}
        </button>
    `;
}

function openEditCommentModal(commentId) {
    // ✅ ENHANCED: Try to get raw content first, then processed content
    let commentContent = '';

    // Method 1: Try to get from modal (most current)
    const modalCommentElement = document.querySelector(`#viewCommentPostModal [data-comment-id="${commentId}"] p.text-gray-700`);

    if (modalCommentElement) {
        // Check if element has raw content stored
        const rawContent = modalCommentElement.getAttribute('data-raw-content');
        if (rawContent) {
            commentContent = rawContent;
        } else {
            // Extract from processed HTML - convert back to **Username** format
            commentContent = extractRawContentFromHTML(modalCommentElement);
        }
    } else {
        // Method 2: Try main feed
        const mainFeedComment = document.querySelector(`.like-comment-button[data-comment-id="${commentId}"]`)
            ?.closest('.flex')
            ?.querySelector('p.text-gray-700');

        if (mainFeedComment) {
            const rawContent = mainFeedComment.getAttribute('data-raw-content');
            if (rawContent) {
                commentContent = rawContent;
            } else {
                commentContent = extractRawContentFromHTML(mainFeedComment);
            }
        }
    }

    if (commentContent) {
        populateEditCommentModal(commentId, commentContent);
    } else {
        showNotification('Cannot find comment to edit', 'error');
    }
}

/**
 * ✅ NEW: Extract raw content from processed HTML
 */
function extractRawContentFromHTML(element) {
    // Clone element to avoid modifying original
    const clone = element.cloneNode(true);

    // Convert mention links back to **Username** format
    const mentionLinks = clone.querySelectorAll('.mention-link, strong[data-mention-user-id]');
    mentionLinks.forEach(link => {
        const userName = link.textContent.trim();
        const mentionText = `**${userName}**`;
        link.outerHTML = mentionText;
    });

    // Also handle regular strong tags that might be mentions
    const strongTags = clone.querySelectorAll('strong:not([data-mention-user-id])');
    strongTags.forEach(strong => {
        const text = strong.textContent.trim();
        if (friendsList && friendsList.some(f => f.fullName === text)) {
            strong.outerHTML = `**${text}**`;
        }
    });

    return clone.textContent || clone.innerText || '';
}

function populateEditCommentModal(commentId, commentContent) {
    const editCommentId = document.getElementById('editCommentId');
    const editCommentContent = document.getElementById('editCommentContent');
    const modal = document.getElementById('editCommentModal');

    if (!editCommentId || !editCommentContent || !modal) {
        console.error('Edit comment modal elements not found');
        showNotification('Edit comment modal not available', 'error');
        return;
    }

    editCommentId.value = commentId;

    // ✅ ENHANCED: Set raw content (with **Username** format) for editing
    editCommentContent.value = commentContent;
    modal.classList.remove('hidden');

    // ✅ CRITICAL: Setup mention functionality for edit comment textarea
    setupMentionInput(editCommentContent);

    // ✅ NEW: Extract and preserve existing mentions
    const existingMentions = extractMentionedUsers(commentContent);
    if (existingMentions && existingMentions.length > 0) {
        editCommentContent.mentionedUsers = existingMentions;
        console.log('Preserved existing mentions for edit:', existingMentions);
    }

    setTimeout(() => {
        editCommentContent.focus();
        editCommentContent.setSelectionRange(editCommentContent.value.length, editCommentContent.value.length);
    }, 100);
}

function updateComment() {
    const commentId = document.getElementById('editCommentId').value;
    const content = document.getElementById('editCommentContent').value.trim();

    if (!commentId || !content) {
        showNotification('Please enter your comment.', 'warning');
        return;
    }

    const saveButton = document.getElementById('saveCommentEdit');
    const originalText = saveButton.textContent;
    setButtonState(saveButton, 'Saving...', true);

    const token = document.querySelector('#editCommentForm input[name="__RequestVerificationToken"]').value;

    if (!token) {
        console.error('CSRF token not found');
        showNotification('Security token missing. Please refresh the page.', 'error');
        setButtonState(saveButton, originalText, false);
        return;
    }

    // ✅ NEW: Extract mentioned users from updated content
    const mentionedUsers = extractMentionedUsers(content);

    const requestData = {
        commentId: parseInt(commentId),
        content: content
    };

    // ✅ NEW: Add mentioned users if any
    if (mentionedUsers && mentionedUsers.length > 0) {
        requestData.mentionedUsers = mentionedUsers;
        console.log('Updating comment with mentions:', mentionedUsers);
    }

    fetch('/Comment/UpdateComment', {
        method: 'PUT',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': token
        },
        body: JSON.stringify(requestData)
    })
        .then(response => {
            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }
            return response.json();
        })
        .then(result => {
            if (result.success) {
                // ✅ ENHANCED: Update comment with mention processing
                updateCommentInModalRealTimeWithMentions(commentId, content);
                updateCommentInMainFeedWithMentions(commentId, content);
                document.getElementById('editCommentModal').classList.add('hidden');
                showNotification('Comment updated successfully', 'success');
            } else {
                showNotification(result.message || 'An error occurred while updating the comment', 'error');
            }
        })
        .catch(error => {
            console.error('Error updating comment:', error);
            showNotification('An error occurred while updating the comment', 'error');
        })
        .finally(() => {
            setButtonState(saveButton, originalText, false);
        });
}

/**
 * ✅ NEW: Update comment content with mention processing
 */
function updateCommentInModalRealTimeWithMentions(commentId, content) {
    const modalCommentElement = document.querySelector(`#viewCommentPostModal [data-comment-id="${commentId}"] p.text-gray-700`);
    if (modalCommentElement) {
        // Process mentions in the content
        const processedContent = renderCommentContentWithMentions(content);

        // Animate the update
        modalCommentElement.style.transition = 'background-color 0.3s ease';
        modalCommentElement.style.backgroundColor = '#fef3c7'; // yellow highlight
        modalCommentElement.innerHTML = processedContent; // Use innerHTML to render mentions
        modalCommentElement.setAttribute('data-mentions-processed', 'true');

        // Setup mention click handlers
        setTimeout(() => {
            const mentions = modalCommentElement.querySelectorAll('.mention-link, strong');
            mentions.forEach(mention => {
                if (isMentionElement(mention) && !mention.hasAttribute('data-mention-initialized')) {
                    addMentionClickHandler(mention);
                }
            });
        }, 100);

        setTimeout(() => {
            modalCommentElement.style.backgroundColor = '';
        }, 1000);
    }
}

/**
 * ✅ NEW: Update comment in main feed with mention processing
 */
function updateCommentInMainFeedWithMentions(commentId, content) {
    const mainFeedCommentElement = document.querySelector(`.like-comment-button[data-comment-id="${commentId}"]`)
        ?.closest('.flex')
        ?.querySelector('p.text-gray-700');

    if (mainFeedCommentElement) {
        // Process mentions in the content
        const processedContent = renderCommentContentWithMentions(content);
        mainFeedCommentElement.innerHTML = processedContent; // Use innerHTML to render mentions
        mainFeedCommentElement.setAttribute('data-mentions-processed', 'true');

        // Setup mention click handlers
        setTimeout(() => {
            const mentions = mainFeedCommentElement.querySelectorAll('.mention-link, strong');
            mentions.forEach(mention => {
                if (isMentionElement(mention) && !mention.hasAttribute('data-mention-initialized')) {
                    addMentionClickHandler(mention);
                }
            });
        }, 100);
    }
}


/**
 * ENHANCED: Delete comment with real-time updates and no modal refresh needed
 */
function deleteCommentEnhanced() {
    const commentId = document.getElementById('commentIdToDelete').value;

    if (!commentId) {
        showNotification('Không tìm thấy bình luận', 'error');
        return;
    }

    const deleteButton = document.getElementById('confirmDeleteComment');
    const originalText = deleteButton.textContent;
    setButtonState(deleteButton, 'Đang xóa...', true);

    const token = document.querySelector('#deleteCommentModal input[name="__RequestVerificationToken"]').value;

    if (!token) {
        console.error('CSRF token not found');
        showNotification('Security token missing. Please refresh the page.', 'error');
        setButtonState(deleteButton, originalText, false);
        return;
    }

    // Get info before deletion for real-time updates
    const commentElement = document.querySelector(`#viewCommentPostModal [data-comment-id="${commentId}"]`);
    const postElement = commentElement?.closest('article');
    const postId = postElement?.getAttribute('data-post-id');

    // ENHANCED: Determine comment type and parent relationships
    const commentInfo = analyzeCommentForDeletion(commentId);
    console.log('Comment deletion info:', commentInfo);

    fetch(`/Comment/DeleteComment?id=${commentId}`, {
        method: 'DELETE',
        headers: {
            'RequestVerificationToken': token,
            'Content-Type': 'application/json'
        }
    })
        .then(response => {
            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }
            return response.json();
        })
        .then(result => {
            if (result.success) {
                // ENHANCED: Handle deletion with proper count updates
                handleCommentDeletionRealTimeEnhanced(commentId, postId, commentInfo);

                document.getElementById('deleteCommentModal').classList.add('hidden');
                showNotification('Comment deleted successfully', 'success');
            } else {
                showNotification(result.message || 'An error occurred while deleting the comment', 'error');
            }
        })
        .catch(error => {
            console.error('Error while deleting the comment:', error);
            showNotification('An error occurred while deleting the comment', 'error');
        })
        .finally(() => {
            setButtonState(deleteButton, originalText, false);
        });
}

/**
 * ENHANCED: Analyze comment structure before deletion to determine update strategy
 */
function analyzeCommentForDeletion(commentId) {
    const commentElement = document.querySelector(`[data-comment-id="${commentId}"]`);
    if (!commentElement) {
        console.warn(`Comment element not found for ID: ${commentId}`);
        return {isReply: false, isNestedReply: false, parentCommentId: null, rootCommentId: null};
    }

    const isInRepliesContainer = commentElement.closest('.replies-container') !== null;
    const isInNestedContainer = commentElement.closest('.nested-replies-container') !== null;
    const hasNestedReplyClass = commentElement.classList.contains('nested-reply');
    const depth = parseInt(commentElement.getAttribute('data-depth') || '0');

    let parentCommentId = null;
    let rootCommentId = null;

    if (isInRepliesContainer) {
        const repliesContainer = commentElement.closest('.replies-container');
        rootCommentId = repliesContainer?.id.replace('replies-container-', '');

        if (isInNestedContainer || hasNestedReplyClass || depth > 0) {
            // This is a nested reply - find immediate parent
            parentCommentId = findImmediateParentCommentId(commentElement);
        } else {
            // This is a direct reply to root comment
            parentCommentId = rootCommentId;
        }
    }

    return {
        isReply: isInRepliesContainer,
        isNestedReply: isInNestedContainer || hasNestedReplyClass || depth > 0,
        parentCommentId: parentCommentId,
        rootCommentId: rootCommentId,
        depth: depth
    };
}

/**
 * ENHANCED: Find the immediate parent comment ID for nested replies
 */
function findImmediateParentCommentId(commentElement) {
    // Method 1: Look for reply form container with parent ID
    const replyForm = commentElement.querySelector(`[id^="reply-form-"]`);
    if (replyForm) {
        const parentId = replyForm.id.replace('reply-form-', '');
        if (parentId && parentId !== commentElement.getAttribute('data-comment-id')) {
            return parentId;
        }
    }

    // Method 2: Find the closest parent comment in the DOM hierarchy
    let currentElement = commentElement.parentElement;
    while (currentElement && !currentElement.classList.contains('comment-thread')) {
        if (currentElement.hasAttribute('data-comment-id')) {
            const potentialParentId = currentElement.getAttribute('data-comment-id');
            if (potentialParentId !== commentElement.getAttribute('data-comment-id')) {
                return potentialParentId;
            }
        }
        currentElement = currentElement.parentElement;
    }

    // Method 3: Look at nested container structure
    const nestedContainer = commentElement.closest('.nested-replies-container');
    if (nestedContainer) {
        const containerId = nestedContainer.id.replace('nested-replies-container-', '');
        return containerId;
    }

    console.warn(`Could not find immediate parent for comment ${commentElement.getAttribute('data-comment-id')}`);
    return null;
}

/**
 * ENHANCED: Handle comment deletion with comprehensive real-time UI updates
 */
function handleCommentDeletionRealTimeEnhanced(commentId, postId, commentInfo) {
    console.log('Handling enhanced comment deletion:', {commentId, postId, commentInfo});

    // IMMEDIATE UPDATE: Update comment count first
    if (postId) {
        updateCommentCountRealTime(postId, -1);

        // ADDITIONAL UPDATE: Force update main feed after a delay to ensure changes are applied
        setTimeout(() => {
            updateMainFeedCommentCount(postId, 0); // Force refresh with 0 change to fix any missed updates
        }, 200);
    }

    // Handle reply-specific updates
    if (commentInfo.isReply && commentInfo.parentCommentId) {
        if (commentInfo.isNestedReply) {
            // Handle nested reply deletion
            handleNestedReplyDeletionRealTime(commentInfo.parentCommentId, commentInfo.rootCommentId);
        } else {
            // Handle direct reply deletion  
            handleDirectReplyDeletionRealTime(commentInfo.parentCommentId);
        }
    }

    // Remove comment from UI with animation
    removeCommentFromModalRealTime(commentId);
    removeCommentFromMainFeed(commentId);

    // Store state and refresh to get accurate server data
    storeCommentUIState();
    if (postId) {
        setTimeout(() => {
            loadPostComments(postId);
        }, 500);
    }
}

/**
 * ENHANCED: Update main feed comment count with comprehensive search and fixes
 */
function updateMainFeedCommentCount(postId, change) {
    console.log(`Updating main feed comment count for post ${postId} with change: ${change}`);

    let updated = false;

    // Method 1: Direct selector approach - most reliable
    const directSelectors = [
        `article[data-post-id="${postId}"] .comment-count`,
        `[data-post-id="${postId}"] .comment-count`,
        `article[data-post-id="${postId}"] button[onclick*="comment"]`,
        `article[data-post-id="${postId}"] button[data-target*="comment"]`,
        `button[data-post-id="${postId}"][onclick*="comment"]`,
        `button[data-post-id="${postId}"][data-target*="comment"]`
    ];

    directSelectors.forEach(selector => {
        try {
            const elements = document.querySelectorAll(selector);
            elements.forEach(element => {
                const text = element.textContent || element.innerText || '';
                if (text && text.match(/\d+.*comment/i)) {
                    const matches = text.match(/(\d+)/);
                    if (matches) {
                        const currentCount = parseInt(matches[1]);
                        const newCount = Math.max(0, currentCount + change);

                        // Update with emoji format
                        element.textContent = `💬 ${newCount} Comments`;
                        addUpdateAnimation(element);
                        updated = true;
                        console.log(`Updated via direct selector: ${element.textContent}`);
                    }
                }
            });
        } catch (e) {
            console.log(`Direct selector failed: ${selector}`);
        }
    });

    // Method 2: Find the specific post article and update its comment count elements
    if (!updated) {
        const postArticle = document.querySelector(`article[data-post-id="${postId}"]`);
        if (postArticle) {
            // Look for any element containing comment count within this specific post
            const allElements = postArticle.querySelectorAll('*');
            allElements.forEach(element => {
                const text = element.textContent || '';
                // Check if this is a leaf node (no child elements) and contains comment count
                if (!element.querySelector('*') && text && text.match(/\d+.*comment/i)) {
                    const matches = text.match(/(\d+)/);
                    if (matches) {
                        const currentCount = parseInt(matches[1]);
                        const newCount = Math.max(0, currentCount + change);

                        element.textContent = `💬 ${newCount} Comments`;
                        addUpdateAnimation(element);
                        updated = true;
                        console.log(`Updated via post article search: ${element.textContent}`);
                    }
                }
            });
        }
    }

    // Method 3: Attribute-based search
    if (!updated) {
        const attributeSelectors = [
            `[data-post-id="${postId}"]`,
            `[onclick*="comment"][onclick*="${postId}"]`,
            `[data-target*="comment"]`
        ];

        attributeSelectors.forEach(selector => {
            try {
                const elements = document.querySelectorAll(selector);
                elements.forEach(element => {
                    const text = element.textContent || '';
                    if (text && text.match(/\d+.*comment/i)) {
                        const matches = text.match(/(\d+)/);
                        if (matches) {
                            const currentCount = parseInt(matches[1]);
                            const newCount = Math.max(0, currentCount + change);

                            element.textContent = `💬 ${newCount} Comments`;
                            addUpdateAnimation(element);
                            updated = true;
                            console.log(`Updated via attribute search: ${element.textContent}`);
                        }
                    }
                });
            } catch (e) {
                console.log(`Attribute selector failed: ${selector}`);
            }
        });
    }

    // Method 4: Last resort - comprehensive search
    if (!updated) {
        console.log('Using comprehensive search method for comment count update');

        // Find all elements that might contain comment counts
        const potentialElements = document.querySelectorAll('button, span, div, a');
        potentialElements.forEach(element => {
            const text = element.textContent || '';
            if (text && text.match(/\d+.*comment/i)) {
                // Check if this element is within the target post
                const parentPost = element.closest(`[data-post-id="${postId}"]`);
                if (parentPost) {
                    const matches = text.match(/(\d+)/);
                    if (matches) {
                        const currentCount = parseInt(matches[1]);
                        const newCount = Math.max(0, currentCount + change);

                        element.textContent = `💬 ${newCount} Comments`;
                        addUpdateAnimation(element);
                        updated = true;
                        console.log(`Updated via comprehensive search: ${element.textContent}`);
                    }
                }
            }
        });
    }

    // Method 5: Force update using innerHTML search
    if (!updated) {
        console.log('Using innerHTML force update method');

        const postElement = document.querySelector(`article[data-post-id="${postId}"], [data-post-id="${postId}"]`);
        if (postElement) {
            const originalHTML = postElement.innerHTML;
            const commentPattern = /(\d+)\s*(Comments?)/gi;

            if (commentPattern.test(originalHTML)) {
                const updatedHTML = originalHTML.replace(commentPattern, (match, count, word) => {
                    const currentCount = parseInt(count);
                    const newCount = Math.max(0, currentCount + change);
                    return `${newCount} ${word}`;
                });

                if (updatedHTML !== originalHTML) {
                    postElement.innerHTML = updatedHTML;
                    updated = true;
                    console.log(`Updated via innerHTML replacement for post ${postId}`);

                    // Reinitialize event handlers after innerHTML change
                    setTimeout(() => {
                        reinitializePostEventHandlers(postElement);
                    }, 100);
                }
            }
        }
    }

    if (!updated) {
        console.warn(`Could not find comment count element to update for post ${postId}`);
    }

    return updated;
}

/**
 * Reinitialize event handlers after innerHTML replacement
 */
function reinitializePostEventHandlers(postElement) {
    // Reinitialize modal buttons
    const modalButtons = postElement.querySelectorAll('.open-modal');
    modalButtons.forEach(button => {
        if (button.getAttribute('data-target') === 'reportPostModal' ||
            button.getAttribute('data-target') === 'reportCommentModal') {
            return;
        }

        button.addEventListener('click', function () {
            const modalId = this.getAttribute('data-target');
            const postId = this.getAttribute('data-post-id');
            const modal = document.getElementById(modalId);

            if (!modal) return;

            handleModalOpening(modalId, postId);
            modal.classList.remove('hidden');
        });
    });

    // Reinitialize like buttons
    const likeButtons = postElement.querySelectorAll('.like-button');
    likeButtons.forEach(button => {
        button.addEventListener('click', function () {
            handleLikeClick(this);
        });
    });

    // Reinitialize comment buttons
    const commentButtons = postElement.querySelectorAll('.comment-button');
    commentButtons.forEach(button => {
        button.addEventListener('click', function (e) {
            e.preventDefault();
            const postId = this.getAttribute('data-post-id');
            if (postId) {
                openPostDetailModal(postId);
            }
        });
    });
}

/**
 * Add visual animation to indicate update
 */
function addUpdateAnimation(element) {
    element.style.transition = 'all 0.3s ease';
    element.style.backgroundColor = '#fef3c7'; // yellow highlight
    element.style.transform = 'scale(1.05)';

    setTimeout(() => {
        element.style.backgroundColor = '';
        element.style.transform = 'scale(1)';
    }, 600);
}

/**
 * ENHANCED: Handle direct reply deletion with proper button updates and count fixes
 */
function handleDirectReplyDeletionRealTime(parentCommentId) {
    console.log(`Handling direct reply deletion for parent: ${parentCommentId}`);

    const toggleButton = document.querySelector(`[data-comment-id="${parentCommentId}"] .toggle-comment-replies`);

    if (toggleButton) {
        const currentCount = parseInt(toggleButton.getAttribute('data-reply-count') || '0');
        const newCount = Math.max(0, currentCount - 1);

        console.log(`Updating direct reply count from ${currentCount} to ${newCount} for comment ${parentCommentId}`);

        if (newCount === 0) {
            // Remove the toggle button with animation
            toggleButton.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
            toggleButton.style.opacity = '0';
            toggleButton.style.transform = 'scale(0.8)';

            setTimeout(() => {
                if (toggleButton.parentNode) {
                    toggleButton.remove();
                }
            }, 300);

            // Hide the replies container
            const container = document.getElementById(`replies-container-${parentCommentId}`);
            if (container) {
                container.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
                container.style.opacity = '0';
                container.style.transform = 'translateY(-10px)';

                setTimeout(() => {
                    container.classList.add('hidden');
                    container.style.removeProperty('opacity');
                    container.style.removeProperty('transform');
                    container.style.removeProperty('transition');
                }, 300);
            }

            // Remove from UI state
            commentUIState.openReplies.delete(parentCommentId);
            commentUIState.autoShowReplies.delete(parentCommentId);
        } else {
            // Update button count with animation
            const container = document.getElementById(`replies-container-${parentCommentId}`);
            const isVisible = container && !container.classList.contains('hidden');

            // Add a brief highlight animation to show the change
            toggleButton.style.transition = 'background-color 0.3s ease, transform 0.2s ease';
            toggleButton.style.backgroundColor = '#fef3c7'; // yellow highlight
            toggleButton.style.transform = 'scale(1.05)';

            updateToggleButtonRealTime(toggleButton, newCount, isVisible);

            setTimeout(() => {
                toggleButton.style.backgroundColor = '';
                toggleButton.style.transform = 'scale(1)';
            }, 500);

            // Update UI state
            if (isVisible) {
                commentUIState.openReplies.add(parentCommentId);
            }
        }
    } else {
        console.warn(`No toggle button found for parent comment ${parentCommentId}`);
    }
}


/**
 * ENHANCED: Handle nested reply deletion with proper hierarchy updates and count fixes
 */
function handleNestedReplyDeletionRealTime(parentCommentId, rootCommentId) {
    console.log(`Handling nested reply deletion for parent: ${parentCommentId}, root: ${rootCommentId}`);

    // Update immediate parent's nested reply count
    if (parentCommentId) {
        const nestedToggleButton = document.querySelector(`[data-comment-id="${parentCommentId}"] .toggle-nested-replies`);

        if (nestedToggleButton) {
            const currentCount = parseInt(nestedToggleButton.getAttribute('data-reply-count') || '0');
            const newCount = Math.max(0, currentCount - 1);

            console.log(`Updating nested reply count from ${currentCount} to ${newCount} for comment ${parentCommentId}`);

            if (newCount === 0) {
                // Remove nested toggle button with animation
                nestedToggleButton.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
                nestedToggleButton.style.opacity = '0';
                nestedToggleButton.style.transform = 'scale(0.8)';

                setTimeout(() => {
                    if (nestedToggleButton.parentNode) {
                        nestedToggleButton.remove();
                    }
                }, 300);

                // Hide nested container
                const nestedContainer = document.getElementById(`nested-replies-container-${parentCommentId}`);
                if (nestedContainer) {
                    nestedContainer.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
                    nestedContainer.style.opacity = '0';
                    nestedContainer.style.transform = 'translateY(-10px)';

                    setTimeout(() => {
                        nestedContainer.classList.add('hidden');
                        nestedContainer.style.removeProperty('opacity');
                        nestedContainer.style.removeProperty('transform');
                        nestedContainer.style.removeProperty('transition');
                    }, 300);
                }

                // Remove from UI state
                commentUIState.openNestedReplies.delete(parentCommentId);
            } else {
                // Update nested button count with animation
                const nestedContainer = document.getElementById(`nested-replies-container-${parentCommentId}`);
                const isVisible = nestedContainer && !nestedContainer.classList.contains('hidden');

                // Add highlight animation
                nestedToggleButton.style.transition = 'background-color 0.3s ease, transform 0.2s ease';
                nestedToggleButton.style.backgroundColor = '#fef3c7';
                nestedToggleButton.style.transform = 'scale(1.05)';

                updateToggleButtonRealTime(nestedToggleButton, newCount, isVisible);

                setTimeout(() => {
                    nestedToggleButton.style.backgroundColor = '';
                    nestedToggleButton.style.transform = 'scale(1)';
                }, 500);

                // Update UI state
                if (isVisible) {
                    commentUIState.openNestedReplies.add(parentCommentId);
                }
            }
        }
    }

    // Update root comment's total reply count  
    if (rootCommentId && rootCommentId !== parentCommentId) {
        const rootToggleButton = document.querySelector(`[data-comment-id="${rootCommentId}"] .toggle-comment-replies`);

        if (rootToggleButton) {
            const currentTotal = parseInt(rootToggleButton.getAttribute('data-reply-count') || '0');
            const newTotal = Math.max(0, currentTotal - 1);

            console.log(`Updating root comment ${rootCommentId} total count from ${currentTotal} to ${newTotal}`);

            if (newTotal === 0) {
                // Remove root toggle button
                rootToggleButton.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
                rootToggleButton.style.opacity = '0';
                rootToggleButton.style.transform = 'scale(0.8)';

                setTimeout(() => {
                    if (rootToggleButton.parentNode) {
                        rootToggleButton.remove();
                    }
                }, 300);

                // Hide root replies container
                const rootContainer = document.getElementById(`replies-container-${rootCommentId}`);
                if (rootContainer) {
                    rootContainer.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
                    rootContainer.style.opacity = '0';
                    rootContainer.style.transform = 'translateY(-10px)';

                    setTimeout(() => {
                        rootContainer.classList.add('hidden');
                        rootContainer.style.removeProperty('opacity');
                        rootContainer.style.removeProperty('transform');
                        rootContainer.style.removeProperty('transition');
                    }, 300);
                }

                // Remove from UI state
                commentUIState.openReplies.delete(rootCommentId);
                commentUIState.autoShowReplies.delete(rootCommentId);
            } else {
                // Update root button count with animation
                const rootContainer = document.getElementById(`replies-container-${rootCommentId}`);
                const isVisible = rootContainer && !rootContainer.classList.contains('hidden');

                // Add highlight animation
                rootToggleButton.style.transition = 'background-color 0.3s ease, transform 0.2s ease';
                rootToggleButton.style.backgroundColor = '#fef3c7';
                rootToggleButton.style.transform = 'scale(1.05)';

                updateToggleButtonRealTime(rootToggleButton, newTotal, isVisible);

                setTimeout(() => {
                    rootToggleButton.style.backgroundColor = '';
                    rootToggleButton.style.transform = 'scale(1)';
                }, 500);

                // Update UI state
                if (isVisible) {
                    commentUIState.openReplies.add(rootCommentId);
                }
            }
        }
    }
}

/**
 * ENHANCED: Remove comment with smooth animation and better cleanup
 */
function removeCommentFromModalRealTime(commentId) {
    const modalCommentElement = document.querySelector(`#viewCommentPostModal [data-comment-id="${commentId}"]`);
    if (modalCommentElement) {
        // Enhanced slide out animation
        modalCommentElement.style.transition = 'opacity 0.4s ease, transform 0.4s ease, max-height 0.4s ease';
        modalCommentElement.style.opacity = '0';
        modalCommentElement.style.transform = 'translateX(-20px) scale(0.95)';
        modalCommentElement.style.maxHeight = modalCommentElement.offsetHeight + 'px';

        // Collapse height after initial fade
        setTimeout(() => {
            modalCommentElement.style.maxHeight = '0';
            modalCommentElement.style.marginBottom = '0';
            modalCommentElement.style.paddingTop = '0';
            modalCommentElement.style.paddingBottom = '0';
        }, 200);

        setTimeout(() => {
            modalCommentElement.remove();
        }, 400);
    }
}

/**
 * ENHANCED: Remove comment from main feed with improved animation
 */
function removeCommentFromMainFeed(commentId) {
    const mainFeedCommentElement = document.querySelector(`.like-comment-button[data-comment-id="${commentId}"]`)?.closest('.flex.items-start');

    if (mainFeedCommentElement) {
        mainFeedCommentElement.style.transition = 'opacity 0.4s ease, transform 0.4s ease, max-height 0.4s ease';
        mainFeedCommentElement.style.opacity = '0';
        mainFeedCommentElement.style.transform = 'translateX(-20px) scale(0.95)';
        mainFeedCommentElement.style.maxHeight = mainFeedCommentElement.offsetHeight + 'px';

        setTimeout(() => {
            mainFeedCommentElement.style.maxHeight = '0';
            mainFeedCommentElement.style.marginBottom = '0';
            mainFeedCommentElement.style.paddingTop = '0';
            mainFeedCommentElement.style.paddingBottom = '0';
        }, 200);

        setTimeout(() => {
            mainFeedCommentElement.remove();
        }, 400);
    }
}

/**
 * Get parent comment ID for a reply
 */
function getParentCommentId(commentId) {
    const commentElement = document.querySelector(`[data-comment-id="${commentId}"]`);
    if (!commentElement) return null;

    const repliesContainer = commentElement.closest('.replies-container');
    if (repliesContainer) {
        const containerId = repliesContainer.id;
        return containerId.replace('replies-container-', '');
    }

    return null;
}

function openDeleteCommentModal(commentId) {
    const commentIdInput = document.getElementById('commentIdToDelete');
    const modal = document.getElementById('deleteCommentModal');

    if (!commentIdInput || !modal) {
        console.error('Delete comment modal elements not found');
        showNotification('Delete comment modal not available', 'error');
        return;
    }

    commentIdInput.value = commentId;
    modal.classList.remove('hidden');
}

// postScripts.js - Enhanced likeComment function
function likeComment(commentId, buttonElement) {
    if (!commentId || !buttonElement) {
        console.error('Invalid commentId or buttonElement');
        return;
    }

    // Enhanced processing check
    if (buttonElement.classList.contains('processing-like') || buttonElement.disabled) {
        console.log('Like already processing, ignoring click');
        return;
    }

    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
    if (!token) {
        showNotification('Security token missing. Please refresh the page.', 'error');
        return;
    }

    const isCurrentlyLiked = isCommentLiked(buttonElement);
    console.log(`Like comment action: Comment ${commentId}, Currently: ${isCurrentlyLiked}`);

    // Store original icon state BEFORE any changes
    const originalIcon = buttonElement.querySelector('i');
    const originalIconClass = originalIcon ? originalIcon.className : '';
    const originalButtonHTML = buttonElement.innerHTML;

    // Enhanced processing state
    buttonElement.classList.add('processing-like', 'opacity-50');
    buttonElement.disabled = true;
    buttonElement.style.pointerEvents = 'none';

    // Show loading indicator - FIXED: Keep original icon structure
    if (originalIcon) {
        // Create a temporary loading icon without destroying the original structure
        const loadingIcon = document.createElement('i');
        loadingIcon.className = 'bx bx-loader-alt animate-spin mr-1';
        loadingIcon.setAttribute('data-loading-icon', 'true');

        // Hide original icon and insert loading icon
        originalIcon.style.display = 'none';
        originalIcon.parentNode.insertBefore(loadingIcon, originalIcon);
    }

    // Optimistic UI update
    updateAllCommentLikeButtons(commentId, !isCurrentlyLiked, null);

    fetch(`/Comment/LikeComment?id=${commentId}`, {
        method: 'POST',
        headers: {
            'RequestVerificationToken': token,
            'Content-Type': 'application/json'
        }
    })
        .then(response => {
            if (!response.ok) {
                return response.text().then(text => {
                    try {
                        const result = JSON.parse(text);
                        throw new Error(result.message || `HTTP ${response.status}`);
                    } catch (parseError) {
                        throw new Error(`Server error: ${response.status} - ${text.substring(0, 100)}`);
                    }
                });
            }
            return response.json();
        })
        .then(result => {
            console.log('Like comment API response:', result);

            if (result.success && typeof result.likeCount === 'number') {
                updateAllCommentLikeButtons(commentId, result.isLiked, result.likeCount);
                addCommentLikeAnimation(buttonElement);
                console.log(`✅ Comment ${commentId} like success: ${result.isLiked}, count: ${result.likeCount}`);
            } else {
                console.error('❌ Like comment API failed:', result);
                updateAllCommentLikeButtons(commentId, isCurrentlyLiked, null);
                showNotification(result.message || 'Failed to like comment', 'error');
            }
        })
        .catch(error => {
            console.error('❌ Like comment network error:', error);
            updateAllCommentLikeButtons(commentId, isCurrentlyLiked, null);
            showNotification('Network error occurred', 'error');
        })
        .finally(() => {
            // CRITICAL FIX: Proper cleanup of loading state
            cleanupCommentLikeLoading(buttonElement, originalIconClass, originalButtonHTML);
        });
}

// NEW: Dedicated function to clean up loading state
function cleanupCommentLikeLoading(buttonElement, originalIconClass, originalButtonHTML) {
    try {
        // Remove processing states
        buttonElement.classList.remove('processing-like', 'opacity-50');
        buttonElement.disabled = false;
        buttonElement.style.pointerEvents = 'auto';

        // Remove loading icon if it exists
        const loadingIcon = buttonElement.querySelector('i[data-loading-icon="true"]');
        if (loadingIcon) {
            loadingIcon.remove();
        }

        // Restore original icon
        const originalIcon = buttonElement.querySelector('i[style*="display: none"]');
        if (originalIcon) {
            originalIcon.style.display = '';
            // Restore original classes if they were changed
            if (originalIconClass && originalIcon.className !== originalIconClass) {
                // Only restore if the icon classes haven't been intentionally updated by the like state change
                const currentIcon = buttonElement.querySelector('i:not([data-loading-icon])');
                if (currentIcon && !currentIcon.classList.contains('bxs-like') && !currentIcon.classList.contains('bx-like')) {
                    currentIcon.className = originalIconClass;
                }
            }
        }

        // Final fallback: if button still looks broken, restore from original HTML
        const hasValidIcon = buttonElement.querySelector('i.bx-like, i.bxs-like');
        if (!hasValidIcon && originalButtonHTML) {
            console.warn('Button appears broken, restoring from original HTML');
            // Don't restore completely, just ensure we have a valid icon
            if (!buttonElement.querySelector('i')) {
                const tempDiv = document.createElement('div');
                tempDiv.innerHTML = originalButtonHTML;
                const iconFromOriginal = tempDiv.querySelector('i');
                if (iconFromOriginal) {
                    buttonElement.insertBefore(iconFromOriginal.cloneNode(), buttonElement.firstChild);
                }
            }
        }

        console.log('Cleanup completed for comment like button');
    } catch (error) {
        console.error('Error during cleanup:', error);
        // Ultimate fallback
        if (originalButtonHTML) {
            buttonElement.innerHTML = originalButtonHTML;
            buttonElement.classList.remove('processing-like', 'opacity-50');
            buttonElement.disabled = false;
            buttonElement.style.pointerEvents = 'auto';
        }
    }
}

// Update all comment like buttons for a post consistently
function updateAllCommentLikeButtons(commentId, isLiked, likeCount) {
    console.log(`Updating all like buttons for comment ${commentId} to liked=${isLiked}`);

    // Find all like buttons for this comment
    const allButtons = document.querySelectorAll(`.like-comment-button[data-comment-id="${commentId}"]`);

    console.log(`Found ${allButtons.length} buttons to update`);

    allButtons.forEach((button, index) => {
        console.log(`Updating button ${index + 1}/${allButtons.length}`);
        updateCommentLikeButton(button, isLiked, likeCount);
    });
}

// Check if comment button is in liked state
function isCommentLiked(button) {
    if (!button) return false;

    const icon = button.querySelector('i:not([data-loading-icon])');
    if (!icon) return false;

    // Check various indicators of liked state
    return button.classList.contains('text-blue-500') ||
        button.classList.contains('font-semibold') ||
        icon.classList.contains('bxs-like') ||
        icon.classList.contains('text-blue-500');
}

/**
 * Update comment like button state
 */
// ENHANCED: Update comment like button with better state management
function updateCommentLikeButton(button, isLiked, likeCount) {
    const icon = button.querySelector('i:not([data-loading-icon])');
    if (!icon) {
        console.warn('No icon found in comment like button');
        return;
    }

    // Clear previous states
    button.classList.remove('text-blue-500', 'font-semibold');
    icon.classList.remove('bx-like', 'bxs-like', 'text-blue-500');

    if (isLiked) {
        // Liked state
        button.classList.add('text-blue-500', 'font-semibold');
        icon.classList.add('bxs-like', 'text-blue-500');
    } else {
        // Not liked state
        icon.classList.add('bx-like');
    }

    // Update text with count if provided
    if (likeCount !== null && likeCount !== undefined) {
        const countText = likeCount > 0 ? ` (${likeCount})` : '';
        // Preserve the icon and update the text
        const iconElement = icon.outerHTML;
        button.innerHTML = `${iconElement} Like${countText}`;
    }

    console.log(`Comment button updated: liked=${isLiked}, count=${likeCount}`);
}

/**
 * Add subtle animation to comment like button
 */
// Add subtle animation to comment like button
function addCommentLikeAnimation(button) {
    // Only animate if not currently processing
    if (!button.classList.contains('processing-like')) {
        button.style.transition = 'transform 0.2s ease';
        button.style.transform = 'scale(1.05)';

        setTimeout(() => {
            button.style.transform = 'scale(1)';
            setTimeout(() => {
                button.style.removeProperty('transition');
                button.style.removeProperty('transform');
            }, 200);
        }, 150);
    }
}

/**
 * ENHANCED: Show reply form with improved UX, mention support, and auto-show preparation
 */
function showReplyForm(commentId, userName = null, depth = 0) {
    // Hide any existing reply forms first
    document.querySelectorAll('.reply-form-container').forEach(container => {
        container.classList.add('hidden');
        container.innerHTML = '';
    });

    const container = document.getElementById(`reply-form-${commentId}`);
    if (!container) {
        console.error(`Reply form container not found for comment ${commentId}`);
        return;
    }

    container.classList.remove('hidden');

    // Get current user info using the existing function
    const currentUser = getCurrentUserInfo();

    const placeholder = userName ? `Reply to ${userName}...` : 'Write a reply...';
    const avatarSize = depth > 2 ? 'w-6 h-6' : 'w-8 h-8';

    // Pre-populate with mention if replying to someone
    const initialText = userName ? `**${userName}** ` : '';

    const formHTML = `
        <div class="flex items-start space-x-2 mt-3 reply-form-active animate-fade-in">
         <img src="${currentUser.profilePicture || '/img/default-avatar.png'}" alt="Your Avatar"
             class="${avatarSize} rounded-full object-cover border border-gray-300 shadow-sm flex-shrink-0"
             onerror="this.onerror=null;this.src='/img/default-avatar.png'">
            <div class="relative flex-grow min-w-0">
                <input type="text" 
                       value="${initialText}"
                       placeholder="${placeholder}" 
                       data-parent-id="${commentId}"
                       data-depth="${depth}"
                       class="reply-input w-full p-2 pl-3 pr-10 border border-gray-300 rounded-full focus:outline-none focus:ring-2 focus:ring-blue-500 text-sm bg-gray-50 transition-all duration-200">
                <button class="absolute right-3 top-1/2 transform -translate-y-1/2 text-blue-500 hover:text-blue-700 transition"
                        onclick="submitReply(${commentId})">
                    <i class="bx bx-send"></i>
                </button>
            </div>
            <button class="text-gray-400 hover:text-gray-600 text-sm p-1 flex-shrink-0 transition" 
                    onclick="hideReplyForm(${commentId})">
                <i class="bx bx-x"></i>
            </button>
        </div>
    `;

    container.innerHTML = formHTML;

    // Focus with slight delay for better UX
    setTimeout(() => {
        const input = container.querySelector('.reply-input');
        if (input) {
            // Setup mention functionality
            setupMentionInput(input);

            input.focus();

            // Set cursor position after the pre-filled mention
            if (initialText) {
                input.setSelectionRange(initialText.length, initialText.length);
            }

            input.addEventListener('keypress', function (e) {
                if (e.key === 'Enter') {
                    e.preventDefault();
                    submitReply(commentId);
                }
            });
        }
    }, 100);
}

function hideReplyForm(commentId) {
    const container = document.getElementById(`reply-form-${commentId}`);
    if (container) {
        // Fade out animation
        const form = container.querySelector('.reply-form-active');
        if (form) {
            form.style.transition = 'opacity 0.2s ease';
            form.style.opacity = '0';

            setTimeout(() => {
                container.classList.add('hidden');
                container.innerHTML = '';
            }, 200);
        } else {
            container.classList.add('hidden');
            container.innerHTML = '';
        }
    }
}

function submitReply(parentId) {
    const input = document.querySelector(`#reply-form-${parentId} .reply-input`);
    if (!input) {
        console.error(`Reply input not found for comment ${parentId}`);
        return;
    }

    const content = input.value.trim();
    if (!content) {
        showNotification('Please enter a reply', 'warning');
        return;
    }

    let postId = document.querySelector('#viewCommentPostModal .commentInput')?.getAttribute('data-post-id');

    if (!postId) {
        const commentElement = input.closest('[data-post-id]');
        postId = commentElement?.getAttribute('data-post-id');
    }

    if (!postId) {
        console.error('Could not determine post ID for reply');
        showNotification('Không thể xác định bài viết', 'error');
        return;
    }

    // Extract mentioned users from reply content
    const mentionedUsers = extractMentionedUsers(content);

    addComment(postId, content, input, parentId, mentionedUsers);
}

function getCurrentUserInfo() {
    try {
        console.log('Getting current user info...');

        // Method 1: Try to get from meta tags (PREFERRED METHOD)
        const profilePictureMeta = document.querySelector('meta[name="user-profile-picture"]');
        const fullNameMeta = document.querySelector('meta[name="user-full-name"]');
        const userIdMeta = document.querySelector('meta[name="user-id"]');

        console.log('Meta tags found:', {
            profilePicture: profilePictureMeta?.getAttribute('content'),
            fullName: fullNameMeta?.getAttribute('content'),
            userId: userIdMeta?.getAttribute('content')
        });

        if (profilePictureMeta && fullNameMeta) {
            const userInfo = {
                profilePicture: profilePictureMeta.getAttribute('content') || '/img/default-avatar.png',
                fullName: fullNameMeta.getAttribute('content') || 'User',
                userId: userIdMeta ? parseInt(userIdMeta.getAttribute('content')) : 0
            };
            console.log('User info from meta tags:', userInfo);
            return userInfo;
        }

        // Method 2: Try to get from navigation bar
        const navAvatar = document.querySelector('nav img[alt*="avatar" i], nav img[src*="avatar"], .navbar img');
        const navName = document.querySelector('nav .font-semibold, nav .user-name, .navbar .user-name');

        if (navAvatar) {
            console.log('Found nav avatar:', navAvatar.src);
            const userInfo = {
                profilePicture: navAvatar.src || '/img/default-avatar.png',
                fullName: navName?.textContent?.trim() || 'User',
                userId: 0
            };
            console.log('User info from navigation:', userInfo);
            return userInfo;
        }

        // Method 3: Try to get from any user post/comment that belongs to current user
        const currentUserPost = document.querySelector('[data-is-owner="true"] img, .post-owner img');
        const currentUserName = document.querySelector('[data-is-owner="true"] .font-semibold, .post-owner .font-semibold');

        if (currentUserPost) {
            console.log('Found user post avatar:', currentUserPost.src);
            const userInfo = {
                profilePicture: currentUserPost.src || '/img/default-avatar.png',
                fullName: currentUserName?.textContent?.trim() || 'User',
                userId: 0
            };
            console.log('User info from user posts:', userInfo);
            return userInfo;
        }

        // Method 4: Try to find any profile image with specific classes
        const profileImg = document.querySelector('.profile-picture, .user-avatar, .current-user-img, [alt*="profile" i]');
        if (profileImg) {
            console.log('Found profile image:', profileImg.src);
            const userInfo = {
                profilePicture: profileImg.src || '/img/default-avatar.png',
                fullName: 'User',
                userId: 0
            };
            console.log('User info from profile image:', userInfo);
            return userInfo;
        }

        // Fallback
        console.warn('Could not determine current user info, using defaults');
        const defaultInfo = {
            profilePicture: '/img/default-avatar.png',
            fullName: 'User',
            userId: 0
        };
        console.log('Using default user info:', defaultInfo);
        return defaultInfo;

    } catch (error) {
        console.error('Error getting current user info:', error);
        const errorInfo = {
            profilePicture: '/img/default-avatar.png',
            fullName: 'User',
            userId: 0
        };
        console.log('Error fallback user info:', errorInfo);
        return errorInfo;
    }
}

// =====================================================
// POST DETAIL VIEW SYSTEM
// =====================================================

function initializeViewPostComments() {
    console.log('Initializing view post comments with Event and Document support...');

    document.querySelectorAll('.comment-button').forEach(button => {
        button.addEventListener('click', function (e) {
            e.preventDefault();

            const postId = this.getAttribute('data-post-id');
            if (!postId) {
                showNotification('Không thể xác định bài viết', 'error');
                return;
            }

            openPostDetailModal(postId);
        });
    });
}

/**
 * ENHANCED: Handle post detail modal for potentially deleted posts
 */
function openPostDetailModal(postId) {
    const modal = document.getElementById('viewCommentPostModal');
    if (!modal) {
        console.error('Modal element not found');
        return;
    }

    modal.classList.remove('hidden');

    const modalContent = modal.querySelector('article');
    if (!modalContent) {
        console.error('Modal content element not found');
        return;
    }

    showModalLoading(modalContent, modal);
    setCurrentUserId();

    fetchPostDetailsWithDeleteCheck(postId, modalContent, modal);
}

/**
 * 🆕 NEW: Fetch post details with soft delete checking
 */
function fetchPostDetailsWithDeleteCheck(postId, modalContent, modal) {
    fetch(`/Post/GetPostDetails?id=${postId}`)
        .then(response => {
            if (!response.ok) {
                throw new Error(`API error: ${response.status}`);
            }
            return response.json();
        })
        .then(result => {
            if (result.success === true && result.post) {
                // Check if the original post (if this is a share) is deleted
                if (result.post.sharedPostId && result.post.originalPost?.isDeleted) {
                    handleDeletedOriginalPostInModal(result.post, modalContent, modal);
                } else {
                    handleSuccessfulPostLoad(result.post, modalContent, modal, postId);
                }
            } else {
                handlePostLoadError(result, modalContent, modal);
            }
        })
        .catch(error => {
            console.error('Error during fetch or processing:', error);
            handlePostLoadError({message: error.message}, modalContent, modal);
        });
}

/**
 * 🆕 NEW: Handle modal display when original post is deleted
 */
function handleDeletedOriginalPostInModal(post, modalContent, modal) {
    const modalHeader = modal.querySelector('.flex-1.text-center');
    if (modalHeader) {
        modalHeader.textContent = `${post.userFullName}'s Shared Post (Original Removed)`;
    }

    // Render the shared post but with a notice about the original
    const deletedOriginalHTML = `
        <!-- Post Header -->
        <header class="flex items-center justify-between mb-4">
            <div class="flex items-center space-x-4">
                <img src="${post.userProfilePicture || '/img/avatar.jpg'}" alt="Avatar"
                     class="w-11 h-11 rounded-full object-cover border-2 border-gray-300 shadow-md ring-2 ring-white">
                <div>
                    <h3 class="text-base font-semibold text-gray-800 leading-tight">${post.userFullName}</h3>
                    <div class="flex items-center text-sm text-gray-500 space-x-3 mt-0.5">
                        <span class="flex items-center gap-1">
                            <i class="bx bx-globe text-base"></i>
                            <span>${post.accessModifier || 'Public'}</span>
                        </span>
                        <span>${getTimeAgo(new Date(post.createdAt))}</span>
                    </div>
                </div>
            </div>
        </header>

        <!-- Shared Post Content -->
        <div class="mb-4">
            ${post.customContent ? `<p class="text-gray-800 mb-4">${post.customContent}</p>` : ''}
            
            <!-- Deleted Original Post Notice -->
            <div class="border-2 border-dashed border-gray-300 rounded-lg p-6 bg-gray-50 text-center">
                <div class="text-gray-400 mb-3">
                    <i class="bx bx-info-circle text-3xl"></i>
                </div>
                <h4 class="text-lg font-medium text-gray-600 mb-2">Original post no longer available</h4>
                <p class="text-gray-500 text-sm">The original post has been removed by the author</p>
            </div>
        </div>

        <!-- Reactions (Limited for deleted original) -->
        <div class="grid grid-cols-2 text-sm text-gray-600 mb-4 text-center gap-2">
            <span class="inline-flex justify-center items-center px-3 py-2 font-semibold text-pink-600 bg-pink-50 rounded-full">
                ❤️ ${post.likeCount || 0} Likes
            </span>
            <span class="inline-flex justify-center items-center px-3 py-2 font-semibold text-yellow-600 bg-yellow-50 rounded-full">
                💬 ${post.commentCount || 0} Comments
            </span>
        </div>

        <!-- Limited Actions -->
        <div class="flex justify-around border-t border-gray-200 pt-3 text-gray-500 text-sm font-medium">
            <button class="like-button-modal w-full flex items-center justify-center gap-2 hover:text-pink-600 transition ${post.isLikedByCurrentUser ? 'text-blue-500' : ''}" 
                    data-post-id="${post.postId}">
                <i class="bx ${post.isLikedByCurrentUser ? 'bxs-like text-blue-500' : 'bx-like'} text-base"></i>
                Like
            </button>
            <button class="w-full flex items-center justify-center gap-2 hover:text-sky-600 transition text-sky-600">
                <i class="bx bx-comment text-base"></i>
                Comment
            </button>
        </div>

        <!-- Comments Section -->
        <div class="mt-6">
            <div class="border-t border-gray-200 pt-4">
                <h3 class="text-lg font-semibold text-gray-800 mb-3">Comments</h3>
            </div>
            
            <div class="comment-container mt-4 space-y-4">
                <div class="flex justify-center py-6">
                    <div class="animate-spin inline-block w-8 h-8 border-4 rounded-full text-yellow-500 border-current border-r-transparent" role="status">
                        <span class="sr-only">Loading comments...</span>
                    </div>
                </div>
            </div>
        </div>
    `;

    modalContent.innerHTML = deletedOriginalHTML;

    // Initialize the limited functionality
    reinitializeButtonsInContainer(modalContent);
    loadPostComments(post.postId);
    setupCommentInput(modal, post.postId);
}

// =====================================================
// PERIODIC CLEANUP FOR SOFT DELETED POSTS
// =====================================================

/**
 * Periodically check for soft-deleted posts and clean up UI
 * This helps catch cases where posts were deleted from other sessions
 */
function startPeriodicCleanup() {
    // Check every 30 seconds for orphaned shared posts
    setInterval(() => {
        cleanupOrphanedSharedPosts();
    }, 30000);
}

/**
 * Clean up shared posts that reference deleted original posts
 */
function cleanupOrphanedSharedPosts() {
    const allPosts = document.querySelectorAll('article[data-post-id]');

    allPosts.forEach(post => {
        const sharedContainer = post.querySelector('.border.rounded.p-4.bg-gray-50');
        if (sharedContainer) {
            // Check if this shared post shows "no longer available" message
            const noLongerAvailable = sharedContainer.textContent.includes('no longer available') ||
                sharedContainer.textContent.includes('Original post no longer exists');

            if (noLongerAvailable) {
                console.log('Found orphaned shared post, removing...');
                setTimeout(() => {
                    animatePostRemoval(post);
                }, Math.random() * 1000);
            }
        }
    });
}

// =====================================================
// INITIALIZATION
// =====================================================

/**
 * Initialize enhanced soft delete handling
 */
document.addEventListener('DOMContentLoaded', function () {
    console.log('Initializing enhanced soft delete handling...');

    // Start periodic cleanup
    startPeriodicCleanup();

    // Add CSS for smooth animations
    addSoftDeleteCSS();

    console.log('Enhanced soft delete handling initialized');
});

/**
 * Add CSS for smooth deletion animations
 */
function addSoftDeleteCSS() {
    const style = document.createElement('style');
    style.textContent = `
        .removing {
            pointer-events: none;
        }
        
        .animate-fade-in {
            animation: fadeIn 0.5s ease-in;
        }
        
        @keyframes fadeIn {
            from { opacity: 0; transform: translateY(20px); }
            to { opacity: 1; transform: translateY(0); }
        }
    `;
    document.head.appendChild(style);
}


function showModalLoading(modalContent, modal) {
    modalContent.innerHTML = `
        <div class="flex justify-center items-center h-full py-8">
            <div class="text-center">
                <div class="animate-spin inline-block w-12 h-12 border-4 rounded-full text-yellow-500 border-current border-r-transparent mb-4" role="status">
                    <span class="sr-only">Loading...</span>
                </div>
                <p class="text-gray-600">Loading post details...</p>
            </div>
        </div>`;

    const modalHeader = modal.querySelector('.flex-1.text-center');
    if (modalHeader) {
        modalHeader.textContent = 'Loading post...';
    }
}

function setCurrentUserId() {
    const currentUserMeta = document.querySelector('meta[name="user-id"]');
    if (currentUserMeta) {
        window.currentUserId = parseInt(currentUserMeta.getAttribute('content'), 10);
    }
}

function fetchPostDetails(postId, modalContent, modal) {
    return fetch(`/Post/GetPostDetails?id=${postId}`)
        .then(response => {
            if (!response.ok) {
                throw new Error(`API error: ${response.status}`);
            }
            return response.json();
        })
        .then(result => {
            if (result.success === true && result.post) {
                handleSuccessfulPostLoad(result.post, modalContent, modal, postId);
                return Promise.resolve();
            } else {
                handlePostLoadError(result, modalContent, modal);
                return Promise.reject(new Error('Post load failed'));
            }
        })
        .catch(error => {
            console.error('Error during fetch or processing:', error);
            handlePostLoadError({message: error.message}, modalContent, modal);
            return Promise.reject(error);
        });
}

function handleSuccessfulPostLoad(post, modalContent, modal, postId) {
    const modalHeader = modal.querySelector('.flex-1.text-center');
    if (modalHeader) {
        let headerText = `${post.userFullName}'s Post`;

        if (post.event && !post.event.isDelete) {
            headerText = `${post.userFullName}'s Event Post`;
        } else if (post.document && !post.document.isDeleted) {
            headerText = `${post.userFullName}'s Document Post`;
        } else if (post.sharedPostId) {
            headerText = `${post.userFullName}'s Shared Post`;
        }

        modalHeader.textContent = headerText;
    }

    // Render based on post type
    if (post.event && !post.event.isDelete) {
        renderEventPostDetail(modalContent, post);
    } else if (post.document && !post.document.isDeleted) {
        renderDocumentPostDetail(modalContent, post);
    } else {
        renderPostDetail(modalContent, post);
    }

    initializeLikeButtons();
    loadPostComments(postId);
    setupCommentInput(modal, postId);
}

function setupCommentInput(modal, postId) {
    const commentInput = modal.querySelector('.commentInput');
    if (!commentInput) {
        console.error('Comment input not found in modal');
        return;
    }

    commentInput.removeAttribute('data-post-id');

    const newCommentInput = commentInput.cloneNode(true);
    commentInput.parentNode.replaceChild(newCommentInput, commentInput);

    newCommentInput.setAttribute('data-post-id', postId);
    newCommentInput.value = '';

    // Setup mention functionality for main comment input
    setupMentionInput(newCommentInput);

    const handleKeyPress = function (e) {
        if (e.key === 'Enter') {
            e.preventDefault();
            const content = this.value.trim();
            if (content) {
                // Extract mentioned users and submit comment
                const mentionedUsers = extractMentionedUsers(content);
                addComment(postId, content, this, null, mentionedUsers);
            }
        }
    };

    newCommentInput.addEventListener('keypress', handleKeyPress);
    newCommentInput._handleKeyPress = handleKeyPress;
}

function cleanupCommentInput(modal) {
    const commentInput = modal.querySelector('.commentInput');
    if (commentInput && commentInput._handleKeyPress) {
        commentInput.removeEventListener('keypress', commentInput._handleKeyPress);
        commentInput._handleKeyPress = null;
        commentInput.removeAttribute('data-post-id');
        commentInput.value = '';

        // Clear mention-related data
        if (commentInput.mentionedUsers) {
            commentInput.mentionedUsers = [];
        }
    }
}

function handlePostLoadError(result, modalContent, modal) {
    console.error('Failed to load post details:', result);

    modalContent.innerHTML = `
        <div class="flex flex-col justify-center items-center h-64 text-red-500 p-8">
            <i class="bx bx-error-circle text-5xl mb-4"></i>
            <h3 class="text-lg font-semibold mb-2">Unable to load post</h3>
            <p class="text-center">There was a problem loading this post. ${result.message || 'Please try again.'}</p>
            <button class="mt-4 bg-yellow-500 text-white px-4 py-2 rounded hover:bg-yellow-600 transition"
                    onclick="location.reload()">Refresh Page</button>
        </div>`;

    const modalHeader = modal.querySelector('.flex-1.text-center');
    if (modalHeader) {
        modalHeader.textContent = 'Error Loading Post';
    }
}

function renderPostDetail(container, post) {
    try {
        const createdAt = new Date(post.createdAt);
        const timeAgo = getTimeAgo(createdAt);
        const isLiked = !!post.isLikedByCurrentUser;
        const isOwner = post.isOwner || false;

        let postHTML = createPostDetailHTML(post, timeAgo, isLiked, isOwner);
        container.innerHTML = postHTML;

        reinitializeButtonsInContainer(container);
    } catch (error) {
        console.error('Error rendering post detail:', error);
        container.innerHTML = `
            <div class="flex flex-col items-center justify-center py-8 text-red-500">
                <i class="bx bx-error-circle text-4xl mb-2"></i>
                <p>Error displaying post content. Please try again later.</p>
            </div>`;
    }
}

function createPostDetailHTML(post, timeAgo, isLiked, isOwner) {
    let postHTML = `
        <!-- Post Header -->
        <header class="flex items-center justify-between mb-4">
            <div class="flex items-center space-x-4">
                <img src="${post.userProfilePicture || '/img/avatar.jpg'}" alt="Avatar"
                     class="w-11 h-11 rounded-full object-cover border-2 border-gray-300 shadow-md ring-2 ring-white">
                <div>
                    <h3 class="text-base font-semibold text-gray-800 leading-tight">${post.userFullName}</h3>
                    <div class="flex items-center text-sm text-gray-500 space-x-3 mt-0.5">
                        <!-- UPDATED: Access Modifier with Icons -->
                        <span class="flex items-center gap-1 px-2 py-1 rounded-full text-xs font-medium access-indicator
                            ${getAccessModifierClasses(post.accessModifier)}">
                            ${getAccessModifierIcon(post.accessModifier)}
                        </span>
                        <span>${timeAgo}</span>
                    </div>
                </div>
            </div>
            ${createPostDetailDropdown(isOwner, post.postId)}
        </header>
    `;

    postHTML += createPostDetailContent(post);
    postHTML += createPostDetailReactions(post);
    postHTML += createPostDetailActions(post, isLiked);
    postHTML += createPostDetailComments();

    return postHTML;
}

// Helper function to get access modifier CSS classes
function getAccessModifierClasses(accessModifier) {
    switch (accessModifier) {
        case 'Public':
            return 'bg-green-100 text-green-700';
        case 'Friends':
            return 'bg-blue-100 text-blue-700';
        case 'Private':
        case 'Only Me':
            return 'bg-gray-100 text-gray-700';
        default:
            return 'bg-green-100 text-green-700'; // Default to public
    }
}

// Helper function to get access modifier icon and text
function getAccessModifierIcon(accessModifier) {
    switch (accessModifier) {
        case 'Public':
            return '🌍 Public';
        case 'Friends':
            return '👥 Friends';
        case 'Private':
        case 'Only Me':
            return '🔒 Only Me';
        default:
            return '🌍 Public'; // Default to public
    }
}

function createPostDetailDropdown(isOwner, postId) {
    let dropdownHTML = `
        <div class="relative ml-auto">
            <button class="text-gray-600 hover:text-black focus:outline-none mr-5"
                    onclick="toggleDropdown(this)">
                <i class="bx bx-dots-vertical-rounded"></i>
            </button>
            <div class="chat-dropdown absolute hidden mt-2 right-0 z-50 w-44 translate-x-2 rounded-xl bg-white shadow-xl ring-1 ring-gray-200 transition-all">
    `;

    if (isOwner) {
        dropdownHTML += `
            <button data-target="editPostModal" data-post-id="${postId}"
                    class="open-modal flex items-center gap-2 w-full px-4 py-2 text-sm text-gray-700 hover:bg-gray-100 transition-colors">
                <i class="bx bx-edit text-base"></i>
                <span>Edit Post</span>
            </button>
            <button data-target="deletePostModal" data-post-id="${postId}"
                    class="open-modal flex items-center gap-2 w-full px-4 py-2 text-sm text-red-600 hover:bg-red-50 transition-colors">
                <i class="bx bx-trash text-base"></i>
                <span>Delete Post</span>
            </button>
        `;
    } else {
        dropdownHTML += `
            <button data-target="reportPostModal" data-post-id="${postId}"
                    class="open-modal flex items-center gap-2 w-full px-4 py-2 text-sm text-gray-700 hover:bg-gray-100 transition-colors">
                <i class="bx bx-flag text-base"></i>
                <span>Report Post</span>
            </button>
        `;
    }

    dropdownHTML += `</div></div>`;
    return dropdownHTML;
}

function createPostDetailContent(post) {
    let contentHTML = `<div class="mb-4">`;

    if (post.sharedPostId) {
        if (post.customContent) {
            contentHTML += `<p class="text-gray-800 mb-4">${post.customContent}</p>`;
        }

        if (post.originalPost) {
            contentHTML += createOriginalPostPreview(post.originalPost);
        } else {
            contentHTML += `
                <div class="border rounded-lg p-4 bg-gray-200">
                    <p class="text-gray-600 text-sm italic text-center">
                        Original post is no longer available
                    </p>
                </div>
            `;
        }
    } else {
        contentHTML += `<p class="text-gray-800 mb-2">${post.content || ''}</p>`;

        let images = post.imageUrls || [];
        if (post.mediaUrl && !images.includes(post.mediaUrl)) {
            images.unshift(post.mediaUrl);
        }

        if (images.length > 0) {
            window.postImagesMap[post.postId] = [...images];
            contentHTML += renderImages(post.postId, images, 'modal');
        }
    }

    contentHTML += `</div>`;
    return contentHTML;
}

function createOriginalPostPreview(originalPost) {
    let previewHTML = `
        <div class="border rounded-lg p-4 bg-gray-50">
            <div class="flex items-center mb-2">
                <img src="${originalPost.userProfilePicture || '/img/avatar.jpg'}"
                     alt="Original poster"
                     class="w-8 h-8 rounded-full object-cover">
                <span class="ml-2 font-medium text-sm">
                    ${originalPost.userFullName || 'Original User'}
                </span>
            </div>
            <p class="text-gray-800 text-sm">
                ${originalPost.content || 'Original post content is not available'}
            </p>
    `;

    const originalImages = originalPost.imageUrls || [];
    if (originalPost.mediaUrl && !originalImages.includes(originalPost.mediaUrl)) {
        originalImages.unshift(originalPost.mediaUrl);
    }

    if (originalImages.length > 0) {
        window.postImagesMap[originalPost.postId] = [...originalImages];
        previewHTML += renderImages(originalPost.postId, originalImages, 'shared');
    }

    // Handle Event in shared post
    if (originalPost.event && !originalPost.event.isDelete) {
        previewHTML += `
            <div class="mt-3 p-3 bg-blue-50 rounded-lg border border-blue-200">
                <div class="flex items-center gap-2 mb-2">
                    <i class="bx bx-calendar-event text-blue-600"></i>
                    <span class="font-medium text-blue-800">Event: ${originalPost.event.name}</span>
                </div>
                <p class="text-sm text-blue-700">${originalPost.event.description || ''}</p>
                ${originalPost.event.startDate ? `
                    <p class="text-xs text-blue-600 mt-1">
                        📅 ${new Date(originalPost.event.startDate).toLocaleDateString('vi-VN')}
                    </p>
                ` : ''}
            </div>
        `;
    }

    // Handle Document in shared post
    if (originalPost.document && !originalPost.document.isDeleted) {
        previewHTML += `
            <div class="mt-3 p-3 bg-green-50 rounded-lg border border-green-200">
                <div class="flex items-center gap-2 mb-2">
                    <i class="bx bx-file text-green-600"></i>
                    <span class="font-medium text-green-800">Document: ${originalPost.document.title}</span>
                </div>
                <p class="text-sm text-green-700">${originalPost.document.description || ''}</p>
                <div class="flex items-center gap-4 mt-2 text-xs text-green-600">
                    <span>📄 ${originalPost.document.fileType?.toUpperCase()}</span>
                    <span>⬇️ ${originalPost.document.downloadCount} downloads</span>
                </div>
            </div>
        `;
    }

    previewHTML += `</div>`;
    return previewHTML;
}

function createPostDetailReactions(post) {
    const hasEventOrDoc = (post.event && !post.event.isDelete) || (post.document && !post.document.isDeleted);

    return `
        <div class="grid grid-cols-${hasEventOrDoc ? '2' : '4'} text-sm text-gray-600 mb-4 text-center gap-2">
            <span data-target="likersModal" data-post-id="${post.postId}"
                  class="open-modal cursor-pointer inline-flex justify-center items-center px-3 py-2 font-semibold text-pink-600 bg-pink-50 rounded-full hover:bg-pink-100 transition-colors">
                ❤️ ${post.likeCount || 0} Likes
            </span>
            
            ${hasEventOrDoc ? '' : '<div></div>'}
            
             <span class="inline-flex justify-center items-center px-3 py-2 font-semibold text-yellow-600 bg-yellow-50 rounded-full">
                💬 ${post.commentCount || 0} Comments
            </span>
            
            ${hasEventOrDoc ? '' : `
                <span class="inline-flex justify-center items-center px-3 py-2 font-semibold text-indigo-600 bg-indigo-50 rounded-full">
                    🔁 ${post.shareCount || 0} Shares
                </span>
            `}
        </div>
    `;
}

function createPostDetailActions(post, isLiked) {
    const hasEventOrDoc = (post.event && !post.event.isDelete) || (post.document && !post.document.isDeleted);

    if (hasEventOrDoc) {
        return createEventPostActions(post, isLiked);
    }

    return `
                   <div class="grid grid-cols-3 border-t border-gray-200 pt-3 text-gray-500 text-sm font-medium text-center">
                <button class="like-button-modal w-full flex items-center justify-center gap-2 hover:text-pink-600 transition ${isLiked ? 'text-blue-500' : ''}" 
                        data-post-id="${post.postId}" data-is-liked="${isLiked}">
                    <i class="bx ${isLiked ? 'bxs-like text-blue-500' : 'bx-like'} text-base"></i>
                    Like
                </button>
                <button class="w-full flex items-center justify-center gap-2 hover:text-sky-600 transition text-sky-600">
                    <i class="bx bx-comment text-base"></i>
                    Comment
                </button>
                <button data-target="shareModal" data-post-id="${post.postId}"
                        class="w-full open-modal flex items-center justify-center gap-2 hover:text-indigo-600 transition">
                    <i class="bx bx-share text-base"></i>
                    Share
                </button>
            </div>
    `;
}

function createPostDetailComments() {
    return `
        <div class="mt-6">
            <div class="border-t border-gray-200 pt-4">
                <h3 class="text-lg font-semibold text-gray-800 mb-3">Comments</h3>
            </div>
            
            <div class="comment-container mt-4 space-y-4">
                <div class="flex justify-center py-6">
                    <div class="animate-spin inline-block w-8 h-8 border-4 rounded-full text-yellow-500 border-current border-r-transparent" role="status">
                        <span class="sr-only">Loading comments...</span>
                    </div>
                </div>
            </div>
        </div>
    `;
}

function reinitializeButtonsInContainer(container) {
    console.log('Reinitializing buttons in container...');

    // Reinitialize comment like buttons - FIX DOUBLE LISTENERS
    const commentLikeButtons = container.querySelectorAll('.like-comment-button');
    commentLikeButtons.forEach((button, index) => {
        console.log(`Reinitializing comment like button ${index + 1}/${commentLikeButtons.length}`);

        // ✅ CRITICAL: Remove old listeners by cloning
        const newButton = button.cloneNode(true);
        button.parentNode.replaceChild(newButton, button);

        // ✅ Add single event listener with stopPropagation
        newButton.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopPropagation(); // Prevent event bubbling
            e.stopImmediatePropagation(); // Prevent other listeners

            const commentId = this.getAttribute('data-comment-id');
            if (commentId) {
                likeComment(commentId, this);
            }
        });
    });

    // Reinitialize like buttons
    const likeButtons = container.querySelectorAll('.like-button-modal');
    likeButtons.forEach(button => {
        const newButton = button.cloneNode(true);
        button.parentNode.replaceChild(newButton, button);

        newButton.addEventListener('click', function () {
            handleLikeClick(this);
        });
    });

    // ✅ NEW: Initialize comment like states
    initializeCommentLikeStates(container);

    // Force reinitialize mention handlers after a delay
    setTimeout(() => {
        setupMentionClickHandlers();
        processExistingComments();

        // Handle report buttons if available
        if (typeof window.reinitializeReportButtons === 'function') {
            try {
                window.reinitializeReportButtons();
            } catch (error) {
                console.error('Error calling reinitializeReportButtons:', error);
            }
        }

        if (typeof initializeReportButtons === 'function') {
            try {
                initializeReportButtons();
            } catch (error) {
                console.error('Error in fallback report initialization:', error);
            }
        }
    }, 150);
}

/**
 * ✅ FIXED: Initialize comment like states when modal opens
 */
function initializeCommentLikeStates(container) {
    console.log('🔵 Initializing comment like states...');

    const commentButtons = container.querySelectorAll('.like-comment-button');
    console.log(`🔍 Found ${commentButtons.length} comment like buttons to initialize`);

    commentButtons.forEach((button, index) => {
        const commentId = button.getAttribute('data-comment-id');

        // ✅ CRITICAL: Check server data for initial liked state
        const serverLikedState = getServerCommentLikedState(button, commentId);

        console.log(`🔵 Comment ${commentId} (${index + 1}/${commentButtons.length}): Server liked state = ${serverLikedState}`);

        // Set initial UI state based on server data
        updateCommentLikeButton(button, serverLikedState, null);

        // Store the server state as reference
        button.setAttribute('data-server-liked', serverLikedState ? 'true' : 'false');
    });

    console.log(`✅ Initialized ${commentButtons.length} comment like buttons`);
}

/**
 * ✅ NEW: Get server liked state for comment
 */
function getServerCommentLikedState(button, commentId) {
    // Method 1: Check data-server-liked attribute
    const serverLiked = button.getAttribute('data-server-liked');
    if (serverLiked === 'true') return true;
    if (serverLiked === 'false') return false;

    // Method 2: Check if icon already has liked classes (from server rendering)
    const icon = button.querySelector('i');
    if (icon) {
        const hasLikedIcon = icon.classList.contains('bxs-like') ||
            icon.classList.contains('text-blue-500');
        if (hasLikedIcon) {
            console.log(`Found comment ${commentId} liked state from icon classes`);
            return true;
        }
    }

    // Method 3: Check if button has liked classes
    if (button.classList.contains('text-blue-500') ||
        button.classList.contains('font-semibold')) {
        console.log(`Found comment ${commentId} liked state from button classes`);
        return true;
    }

    // Method 4: Check text content for like count indication
    const buttonText = button.textContent;
    if (buttonText.includes('(') && button.classList.contains('text-blue-500')) {
        console.log(`Found comment ${commentId} liked state from text content`);
        return true;
    }

    console.log(`No liked state found for comment ${commentId}, defaulting to false`);
    return false;
}

/**
 * ENHANCED: Load comments with real-time state preservation and auto-show functionality
 */
function loadPostComments(postId, page = 1, pageSize = 50) {
    console.log(`Loading comments for post ${postId}, page ${page}...`);

    const commentContainer = document.querySelector('#viewCommentPostModal .comment-container');
    if (!commentContainer) return;

    if (page === 1) {
        commentContainer.innerHTML = '<div class="text-center text-sm text-gray-500">Loading comments...</div>';
    }

    fetch(`/Comment/GetComments?postId=${postId}&page=${page}&pageSize=${pageSize}&includeReplies=true&loadAllNested=true`, {
        method: 'GET',
        credentials: 'include',
        headers: {
            'Content-Type': 'application/json'
        }
    })
        .then(response => {
            if (!response.ok) {
                throw new Error(`HTTP ${response.status}: ${response.statusText}`);
            }
            return response.json();
        })
        .then(result => {
            if (page === 1) {
                commentContainer.innerHTML = '';
            }

            if (result.success && result.comments && result.comments.length > 0) {
                processParentCommentsOnly(result.comments, commentContainer, postId, page, pageSize);

                // ENHANCED: Restore UI state after comments are loaded
                setTimeout(() => {
                    restoreCommentUIState();

                    // 🆕 CRITICAL: Reinitialize mention handlers after comments loaded
                    setTimeout(() => {
                        setupMentionClickHandlers();
                        processExistingComments();
                    }, 200);
                }, 100);
            } else if (result.success && (!result.comments || result.comments.length === 0)) {
                if (page === 1) {
                    commentContainer.innerHTML = '<div class="text-center text-sm text-gray-500">No comments yet. Be the first to comment!</div>';
                }
            } else {
                console.error('API returned error:', result);
                if (page === 1) {
                    commentContainer.innerHTML = `<div class="text-center text-sm text-red-500">Failed to load comments: ${result.message || 'Unknown error'}</div>`;
                }
            }
        })
        .catch(error => {
            console.error('Error loading comments:', error);
            if (page === 1) {
                commentContainer.innerHTML = `<div class="text-center text-sm text-red-500">Failed to load comments: ${error.message}</div>`;
            }
        });
}

/**
 * Force reinitialize all mention handlers
 */
function forceReinitializeMentions() {
    console.log('Force reinitializing all mention handlers...');

    // Clear existing handlers to prevent duplicates
    document.querySelectorAll('.mention-link').forEach(element => {
        element.removeAttribute('data-mention-initialized');
    });

    document.querySelectorAll('strong, b').forEach(element => {
        if (isMentionElement(element)) {
            element.removeAttribute('data-mention-initialized');
        }
    });

    // Reinitialize all handlers
    setupMentionClickHandlers();
    processExistingComments();
}

// Make available globally
window.forceReinitializeMentions = forceReinitializeMentions;


function processParentCommentsOnly(comments, container, postId, page, pageSize) {
    comments.forEach(comment => {
        const commentHTML = createParentCommentHTML(comment);
        container.insertAdjacentHTML('beforeend', commentHTML);
    });

    if (comments.length === pageSize) {
        const loadMoreBtn = document.createElement('button');
        loadMoreBtn.className = 'text-blue-500 text-sm hover:underline mt-2 w-full text-center py-2';
        loadMoreBtn.textContent = 'Load more comments';
        loadMoreBtn.addEventListener('click', function () {
            loadPostComments(postId, page + 1, pageSize);
            this.remove();
        });
        container.appendChild(loadMoreBtn);
    }
}

/**
 * ✅ UPDATED: Enhanced createParentCommentHTML với proper liked state
 */
function createParentCommentHTML(comment) {
    const timeAgo = getTimeAgo(new Date(comment.createdAt));
    const isOwner = comment.isOwner || false;
    const totalReplyCount = comment.replyCount || countAllReplies(comment);

    // ✅ CRITICAL: Check if comment is liked by current user
    const isLiked = comment.isLikedByCurrentUser || false;
    const likeCount = comment.likeCount || 0;

    let commentHTML = `
        <div class="comment-thread mb-6" data-comment-id="${comment.commentId}">
            <!-- Parent Comment -->
            <div class="flex items-start relative group" data-comment-id="${comment.commentId}">
                <!-- Avatar -->
                <img src="${comment.userProfilePicture || '/img/avatar.jpg'}" alt="Avatar"
                     class="w-10 h-10 rounded-full object-cover border-2 border-gray-500 shadow-md">

                <!-- Comment Content -->
                <div class="ml-3 flex-1">
                    <h4 class="font-semibold text-sm">${comment.userFullName}</h4>
                    <p class="text-gray-700 text-sm mt-1">${comment.content}</p>

                    <!-- Comment Footer -->
                    <div class="flex items-center mt-2 space-x-4 text-xs text-gray-500">
                        <span>${timeAgo}</span>
                        <!-- ✅ FIXED: Set proper initial state for comment like button -->
                        <button class="like-comment-button hover:text-blue-500 transition ${isLiked ? 'text-blue-500 font-semibold' : ''}" 
                                data-comment-id="${comment.commentId}"
                                data-server-liked="${isLiked}"
                                onclick="likeComment(${comment.commentId}, this)">
                            <i class="bx ${isLiked ? 'bxs-like' : 'bx-like'} mr-1"></i>
                            Like${likeCount > 0 ? ` (${likeCount})` : ''}
                        </button>
                        <button class="reply-comment-btn hover:text-green-500" 
                                data-comment-id="${comment.commentId}"
                                data-user-name="${comment.userFullName}"
                                data-depth="0">
                            Reply
                        </button>
                        ${totalReplyCount > 0 ? createToggleRepliesButton(comment.commentId, totalReplyCount) : ''}
                    </div>

                    <!-- Reply form container -->
                    <div class="reply-form-container hidden" id="reply-form-${comment.commentId}"></div>

                    <!-- Replies container - INITIALLY HIDDEN -->
                    ${totalReplyCount > 0 ? createHiddenRepliesContainer(comment) : ''}
                </div>

                ${createCommentDropdown(comment, isOwner)}
            </div>
        </div>
    `;

    return commentHTML;
}

function createHiddenRepliesContainer(comment) {
    const repliesHTML = comment.replies && comment.replies.length > 0 ?
        renderAllNestedReplies(comment.replies, 0) : '';

    return `
        <div class="replies-container mt-3 hidden" 
             id="replies-container-${comment.commentId}"
             data-replies-loaded="true">
            ${repliesHTML}
        </div>
    `;
}

function renderAllNestedReplies(replies, depth = 0) {
    if (!replies || replies.length === 0) return '';

    let repliesHTML = '';
    const maxDepth = 5;

    replies.forEach(reply => {
        repliesHTML += createNestedReplyHTML(reply, depth, maxDepth);
    });

    return repliesHTML;
}

/**
 * ENHANCED: Create nested reply HTML with proper container structure
 */
// Fix trong phần createNestedReplyHTML - dòng 2680
function createNestedReplyHTML(reply, depth = 0, maxDepth = 5) {
    const timeAgo = getTimeAgo(new Date(reply.createdAt));
    const isOwner = reply.isOwner || false;
    const marginLeft = Math.min(depth * 2, 8);
    const nestedRepliesCount = countAllReplies(reply);

    const depthIndicator = depth > 0 ?
        `<div class="w-0.5 bg-gray-300 absolute left-4 top-0 bottom-0" style="margin-left: ${(depth - 1) * 2}rem;"></div>` : '';

    const parentMention = reply.parentCommentUserName && depth > 0 ?
        `<span class="text-xs text-blue-600 mb-1 block">↳ Replying to ${reply.parentCommentUserName}</span>` : '';

    let replyHTML = `
        <div class="relative">
            ${depthIndicator}
            <div class="flex items-start relative group mt-2 mb-3 nested-reply" 
                 data-comment-id="${reply.commentId}" 
                 data-depth="${depth}"
                 style="margin-left: ${marginLeft}rem;">
                <!-- Reply Avatar -->
                <img src="${reply.userProfilePicture || '/img/avatar.jpg'}" alt="Avatar"
                     class="w-8 h-8 rounded-full object-cover border border-gray-300 shadow-sm flex-shrink-0">

                <!-- Reply Content -->
                <div class="ml-3 flex-1 min-w-0">
                    ${parentMention}
                    <div class="bg-gray-100 rounded-lg px-3 py-2">
                        <h5 class="font-medium text-sm">${reply.userFullName}</h5>
                        <p class="text-gray-700 text-sm break-words">${reply.content}</p>
                    </div>

                    <!-- Reply Footer -->
                    <div class="flex items-center mt-1 space-x-4 text-xs text-gray-500">
                        <span>${timeAgo}</span>
                        <!-- ✅ FIX: Sử dụng reply thay vì comment -->
                        <button class="like-comment-button hover:text-blue-500 transition ${reply.isLikedByCurrentUser ? 'text-blue-500 font-semibold' : ''}" 
                                data-comment-id="${reply.commentId}"
                                onclick="likeComment(${reply.commentId}, this)">
                            <i class="bx ${reply.isLikedByCurrentUser ? 'bxs-like' : 'bx-like'} mr-1"></i>
                            Like${reply.likeCount > 0 ? ` (${reply.likeCount})` : ''}
                        </button>
                        ${depth < maxDepth ? `
                            <button class="reply-comment-btn hover:text-green-500" 
                                    data-comment-id="${reply.commentId}"
                                    data-user-name="${reply.userFullName}"
                                    data-depth="${depth + 1}">
                                Reply
                            </button>
                        ` : ''}
                        ${nestedRepliesCount > 0 && depth < maxDepth ? `
                            <button class="toggle-nested-replies text-blue-600 hover:underline" 
                                    data-comment-id="${reply.commentId}"
                                    data-reply-count="${nestedRepliesCount}">
                                <i class="bx bx-chevron-down mr-1"></i>${nestedRepliesCount} ${nestedRepliesCount === 1 ? 'reply' : 'replies'}
                            </button>
                        ` : ''}
                    </div>

                    <!-- Reply form container -->
                    <div class="reply-form-container hidden" id="reply-form-${reply.commentId}"></div>

                    <!-- Nested replies container - ALWAYS CREATE IF THERE ARE REPLIES -->
                    ${depth < maxDepth && reply.replies && reply.replies.length > 0 ? `
                        <div class="nested-replies-container mt-2 hidden" 
                             id="nested-replies-container-${reply.commentId}"
                             data-replies-loaded="true">
                            ${renderAllNestedReplies(reply.replies, depth + 1)}
                        </div>
                    ` : ''}
                </div>

                ${createCommentDropdown(reply, isOwner)}
            </div>
        </div>
    `;

    return replyHTML;
}

function countAllReplies(comment) {
    if (!comment.replies || comment.replies.length === 0) return 0;

    let count = comment.replies.length;
    comment.replies.forEach(reply => {
        count += countAllReplies(reply);
    });

    return count;
}

function createCommentDropdown(comment, isOwner) {
    let dropdownHTML = `
        <div class="relative ml-auto">
            <button class="text-gray-600 hover:text-black focus:outline-none mr-5"
                    onclick="toggleDropdown(this)">
                <i class="bx bx-dots-vertical-rounded"></i>
            </button>
            <div class="chat-dropdown absolute hidden mt-2 right-0 z-50 w-44 translate-x-2 rounded-xl bg-white shadow-xl ring-1 ring-gray-200 transition-all">
    `;

    if (isOwner) {
        dropdownHTML += `
            <button data-comment-id="${comment.commentId}"
                    class="edit-comment-btn flex items-center gap-2 w-full px-4 py-2 text-sm text-gray-700 hover:bg-gray-100 transition-colors">
                <i class="bx bx-edit text-base"></i>
                <span>Edit Comment</span>
            </button>
            <button data-comment-id="${comment.commentId}"
                    class="delete-comment-btn flex items-center gap-2 w-full px-4 py-2 text-sm text-red-600 hover:bg-red-50 transition-colors">
                <i class="bx bx-trash text-base"></i>
                <span>Delete Comment</span>
            </button>
        `;
    } else {
        dropdownHTML += `
            <button data-target="reportCommentModal" data-comment-id="${comment.commentId}"
                    class="report-comment-btn flex items-center gap-2 w-full px-4 py-2 text-sm text-gray-700 hover:bg-gray-100 transition-colors">
                <i class="bx bx-flag text-base"></i>
                <span>Report Comment</span>
            </button>
        `;
    }

    dropdownHTML += `</div></div>`;
    return dropdownHTML;
}

function renderImages(postId, images, type = 'main') {
    if (!images || images.length === 0) return '';

    if (!window.postImagesMap) window.postImagesMap = {};
    window.postImagesMap[postId] = [...images];

    let prefix = '';
    let containerClass = '';

    switch (type) {
        case 'modal':
            prefix = 'modal';
            containerClass = 'modal-thumbnail';
            break;
        case 'shared':
            prefix = 'shared';
            containerClass = 'shared-thumbnail';
            break;
        default:
            prefix = 'main';
            containerClass = 'thumbnail';
    }

    let imagesHTML = `
        <div class="main-img-container rounded-lg shadow-lg w-full overflow-hidden mb-2" style="aspect-ratio: 14/9;">
            <img id="${prefix}MainImage-${postId}" src="${images[0]}" alt="Post Image"
                 class="w-full h-full object-cover cursor-pointer"
                 onclick="openImageGallery(${postId}, 0, event)">
        </div>
    `;

    if (images.length > 1) {
        imagesHTML += `<div class="flex justify-center space-x-2 overflow-x-auto py-2">`;

        for (let i = 0; i < images.length; i++) {
            imagesHTML += `
                <div class="overflow-hidden rounded-lg border cursor-pointer hover:shadow-md transition
                          ${i === 0 ? "ring-2 ring-blue-500" : ""}" 
                     onclick="change${type.charAt(0).toUpperCase() + type.slice(1)}MainImage(${postId}, ${i}, event)"
                     style="aspect-ratio: 14/9; height: 4rem;">
                    <img src="${images[i]}"
                         data-src="${images[i]}"
                         data-index="${i}"
                         alt="Thumbnail ${i}"
                         class="object-cover w-full h-full ${containerClass}-${postId}">
                </div>
            `;
        }

        imagesHTML += `</div>`;
    }

    return imagesHTML;
}

// =====================================================
// EVENT POST DETAIL RENDERING
// =====================================================

function renderEventPostDetail(container, post) {
    try {
        const createdAt = new Date(post.createdAt);
        const timeAgo = getTimeAgo(createdAt);
        const isLiked = !!post.isLikedByCurrentUser;
        const isOwner = post.isOwner || false;
        const event = post.event;

        let eventHTML = createEventPostDetailHTML(post, event, timeAgo, isLiked, isOwner);
        container.innerHTML = eventHTML;

        reinitializeButtonsInContainer(container);
    } catch (error) {
        console.error('Error rendering event post detail:', error);
        container.innerHTML = `
            <div class="flex flex-col items-center justify-center py-8 text-red-500">
                <i class="bx bx-error-circle text-4xl mb-2"></i>
                <p>Error displaying event post content. Please try again later.</p>
            </div>`;
    }
}

function createEventPostDetailHTML(post, event, timeAgo, isLiked, isOwner) {
    let eventHTML = `
        <!-- Post Header -->
        <header class="flex items-center justify-between mb-4">
            <div class="flex items-center space-x-4">
                <img src="${post.userProfilePicture || '/img/avatar.jpg'}" alt="Avatar"
                     class="w-11 h-11 rounded-full object-cover border-2 border-gray-300 shadow-md ring-2 ring-white">
                <div>
                  <h3 class="text-base font-semibold text-gray-800 leading-tight">${post.userFullName}</h3>
                    <div class="flex items-center text-sm text-gray-500 space-x-3 mt-0.5">
                        <!-- UPDATED: Access Modifier with Icons -->
                        <span class="flex items-center gap-1 px-2 py-1 rounded-full text-xs font-medium access-indicator
                            ${getAccessModifierClasses(post.accessModifier)}">
                            ${getAccessModifierIcon(post.accessModifier)}
                        </span>
                        <span>${timeAgo}</span>
                    </div>
                </div>
            </div>
            ${createPostDetailDropdown(isOwner, post.postId)}
        </header>

        <!-- Event Content -->
        <div class="mb-4">
            ${post.customContent || post.content ? `<p class="text-gray-800 mb-4">${post.customContent || post.content}</p>` : ''}
            
            <!-- Event Card -->
            <div class="bg-white rounded-lg shadow-xl hover:shadow-2xl transition-all duration-300 overflow-hidden border border-gray-100">
                <!-- Event Header -->
                <div class="relative h-48 bg-gradient-to-br from-blue-500 to-purple-600 flex items-center justify-center">
                    ${event.mediaUrl ? `
                        <div class="absolute inset-0">
                            <img src="${event.mediaUrl}" alt="Event cover"
                                 class="w-full h-full object-cover object-center">
                            <div class="absolute inset-0 bg-gradient-to-br from-blue-500/70 to-purple-600/70"></div>
                        </div>
                    ` : ''}
                    
                    <div class="relative text-center text-white z-10">
                        <div class="text-6xl mb-2">
                            <i class="bx bx-calendar-event"></i>
                        </div>
                        <div class="text-sm font-medium uppercase tracking-wider">
                            📅 Event
                        </div>
                    </div>

                    <div class="absolute top-4 left-4">
                        <span class="bg-white/20 backdrop-blur-sm text-white text-xs font-bold px-3 py-1 rounded-full">
                            ${event.status ? event.status.toUpperCase() : 'ACTIVE'}
                        </span>
                    </div>

                    ${event.startDate ? `
                        <div class="absolute top-4 right-4">
                            <span class="bg-white/20 backdrop-blur-sm text-white text-xs font-medium px-3 py-1 rounded-full flex items-center gap-1">
                                📅 ${new Date(event.startDate).toLocaleDateString('vi-VN')}
                            </span>
                        </div>
                    ` : ''}
                </div>
                
                <!-- Event Content -->
                <div class="p-6">
                    <div class="flex justify-between items-start mb-3">
                        <h2 class="text-xl font-bold text-gray-900 leading-tight line-clamp-2">
                            ${event.name || 'Event'}
                        </h2>
                        ${event.type ? `
                            <span class="text-xs bg-blue-500 text-white px-3 py-1 rounded-full whitespace-nowrap ml-2">
                                ${event.type}
                            </span>
                        ` : ''}
                    </div>

                    ${event.description ? `
                        <p class="text-gray-600 mb-4 leading-relaxed">
                            ${event.description}
                        </p>
                    ` : ''}

                    <div class="grid grid-cols-1 md:grid-cols-2 gap-4 mb-4">
                        ${createEventDetailsGrid(event)}
                    </div>

                    <div class="flex items-center mb-4 pb-4 border-b border-gray-100">
                        <img src="${event.creatorProfilePicture || '/img/avatar.jpg'}"
                             alt="${event.creatorFullName || 'Creator'}"
                             class="w-10 h-10 rounded-full mr-3 object-cover border-2 border-gray-200">
                        <div>
                            <p class="text-sm font-medium text-gray-900">${event.creatorFullName || 'Event Creator'}</p>
                            <p class="text-xs text-gray-500">Event Organizer</p>
                        </div>
                    </div>

                    <div class="flex items-center gap-3">
                        <a href="/Event/DetailsUser/${event.eventId}"
                           class="flex-1 bg-blue-500 hover:bg-blue-600 text-white text-sm font-medium py-3 px-4 rounded-lg transition-colors duration-200 flex items-center justify-center">
                            <i class="bx bx-calendar-event mr-2"></i>
                            View Event Details
                        </a>
                        <button class="bg-green-500 hover:bg-green-600 text-white px-4 py-3 rounded-lg transition-colors duration-200"
                                title="Join Event">
                            <i class="bx bx-user-plus text-lg"></i>
                        </button>
                        <button class="bg-gray-100 hover:bg-gray-200 text-gray-700 px-4 py-3 rounded-lg transition-colors duration-200"
                                title="Share Event">
                            <i class="bx bx-share text-lg"></i>
                        </button>
                    </div>
                </div>

                <div class="h-1 bg-gradient-to-r from-blue-500 to-purple-600"></div>
            </div>
        </div>
    `;

    eventHTML += createPostDetailReactions(post);
    eventHTML += createEventPostActions(post, isLiked);
    eventHTML += createPostDetailComments();

    return eventHTML;
}

function createEventDetailsGrid(event) {
    let detailsHTML = '';

    if (event.startDate) {
        detailsHTML += `
            <div class="flex items-center space-x-3 text-sm">
                <div class="w-8 h-8 bg-blue-100 rounded-lg flex items-center justify-center">
                    <i class="bx bx-calendar text-blue-600"></i>
                </div>
                <div>
                    <p class="font-medium text-gray-900">Start Date</p>
                    <p class="text-gray-600">${new Date(event.startDate).toLocaleDateString('vi-VN', {
            weekday: 'long',
            year: 'numeric',
            month: 'long',
            day: 'numeric'
        })}</p>
                </div>
            </div>
        `;
    }

    if (event.endDate) {
        detailsHTML += `
            <div class="flex items-center space-x-3 text-sm">
                <div class="w-8 h-8 bg-red-100 rounded-lg flex items-center justify-center">
                    <i class="bx bx-calendar-x text-red-600"></i>
                </div>
                <div>
                    <p class="font-medium text-gray-900">End Date</p>
                    <p class="text-gray-600">${new Date(event.endDate).toLocaleDateString('vi-VN', {
            weekday: 'long',
            year: 'numeric',
            month: 'long',
            day: 'numeric'
        })}</p>
                </div>
            </div>
        `;
    }

    if (event.location) {
        detailsHTML += `
            <div class="flex items-center space-x-3 text-sm">
                <div class="w-8 h-8 bg-green-100 rounded-lg flex items-center justify-center">
                    <i class="bx bx-map text-green-600"></i>
                </div>
                <div>
                    <p class="font-medium text-gray-900">Location</p>
                    <p class="text-gray-600">${event.location}</p>
                </div>
            </div>
        `;
    }

    if (event.createAt) {
        detailsHTML += `
            <div class="flex items-center space-x-3 text-sm">
                <div class="w-8 h-8 bg-purple-100 rounded-lg flex items-center justify-center">
                    <i class="bx bx-time text-purple-600"></i>
                </div>
                <div>
                    <p class="font-medium text-gray-900">Created</p>
                    <p class="text-gray-600">${getTimeAgo(new Date(event.createAt))}</p>
                </div>
            </div>
        `;
    }

    return detailsHTML;
}

function createEventPostActions(post, isLiked) {
    return `
        <div class="flex justify-around border-t border-gray-200 pt-3 text-gray-500 text-sm font-medium">
            <button class="like-button-modal flex items-center gap-1 hover:text-pink-600 transition ${isLiked ? 'text-blue-500' : ''}" 
                    data-post-id="${post.postId}" data-is-liked="${isLiked}">
                <i class="bx ${isLiked ? 'bxs-like text-blue-500' : 'bx-like'} text-2xl"></i>
                Like
            </button>
            <button class="comment-button flex items-center gap-1 hover:text-sky-600 transition text-sky-600"
                    data-post-id="${post.postId}">
                <i class="bx bx-comment text-2xl"></i>
                <span>Comment</span>
            </button>
        </div>
    `;
}

// =====================================================
// DOCUMENT POST DETAIL RENDERING
// =====================================================

function renderDocumentPostDetail(container, post) {
    try {
        const createdAt = new Date(post.createdAt);
        const timeAgo = getTimeAgo(createdAt);
        const isLiked = !!post.isLikedByCurrentUser;
        const isOwner = post.isOwner || false;
        const document = post.document;

        let documentHTML = createDocumentPostDetailHTML(post, document, timeAgo, isLiked, isOwner);
        container.innerHTML = documentHTML;

        reinitializeButtonsInContainer(container);
    } catch (error) {
        console.error('Error rendering document post detail:', error);
        container.innerHTML = `
            <div class="flex flex-col items-center justify-center py-8 text-red-500">
                <i class="bx bx-error-circle text-4xl mb-2"></i>
                <p>Error displaying document post content. Please try again later.</p>
            </div>`;
    }
}

function createDocumentPostDetailHTML(post, document, timeAgo, isLiked, isOwner) {
    const {bgGradient, iconColor, fileIcon} = getDocumentTypeStyle(document.fileType);

    let documentHTML = `
        <!-- Post Header -->
        <header class="flex items-center justify-between mb-4">
            <div class="flex items-center space-x-4">
                <img src="${post.userProfilePicture || '/img/avatar.jpg'}" alt="Avatar"
                     class="w-11 h-11 rounded-full object-cover border-2 border-gray-300 shadow-md ring-2 ring-white">
                <div>
                    <h3 class="text-base font-semibold text-gray-800 leading-tight">${post.userFullName}</h3>
                     <div class="flex items-center text-sm text-gray-500 space-x-3 mt-0.5">
                        <!-- UPDATED: Access Modifier with Icons -->
                        <span class="flex items-center gap-1 px-2 py-1 rounded-full text-xs font-medium access-indicator
                            ${getAccessModifierClasses(post.accessModifier)}">
                            ${getAccessModifierIcon(post.accessModifier)}
                        </span>
                        <span>${timeAgo}</span>
                    </div>
                </div>
            </div>
            ${createPostDetailDropdown(isOwner, post.postId)}
        </header>

        <!-- Document Content -->
        <div class="mb-4">
            ${post.customContent || post.content ? `<p class="text-gray-800 mb-4">${post.customContent || post.content}</p>` : ''}
            
            <!-- Document Card -->
            <div class="bg-white rounded-lg shadow-xl hover:shadow-2xl transition-all duration-300 overflow-hidden border border-gray-100">
                <div class="relative h-40 bg-gradient-to-br ${bgGradient} flex items-center justify-center">
                    <div class="text-center text-white z-10">
                        <div class="text-6xl ${iconColor} mb-2">
                            <i class="bx ${fileIcon}"></i>
                        </div>
                        <div class="text-sm font-medium uppercase tracking-wider">
                            ${document.fileType || 'FILE'}
                        </div>
                    </div>

                    <div class="absolute top-4 left-4">
                        <span class="bg-white/20 backdrop-blur-sm text-white text-xs font-bold px-3 py-1 rounded-full">
                            📚 FUDoc
                        </span>
                    </div>

                    <div class="absolute top-4 right-4">
                        ${document.averageRating ? `
                            <span class="bg-white/20 backdrop-blur-sm text-white text-xs font-medium px-3 py-1 rounded-full flex items-center gap-1">
                                ⭐ ${document.averageRating.toFixed(1)}
                            </span>
                        ` : `
                            <span class="bg-white/20 backdrop-blur-sm text-white text-xs font-medium px-3 py-1 rounded-full">
                                NEW
                            </span>
                        `}
                    </div>
                </div>

                <div class="p-6">
                    <h2 class="text-xl font-bold text-gray-900 mb-3 leading-tight">
                        ${document.title || 'Document'}
                    </h2>

                    ${document.description ? `
                        <p class="text-gray-600 mb-4 leading-relaxed">
                            ${document.description}
                        </p>
                    ` : ''}

                    <div class="grid grid-cols-2 gap-4 mb-4">
                        ${createDocumentMetaGrid(document)}
                    </div>

                    <div class="flex items-center mb-4 pb-4 border-b border-gray-100">
                        <img src="${document.userProfilePicture || '/img/avatar.jpg'}"
                             alt="${document.userFullName || 'Author'}"
                             class="w-10 h-10 rounded-full mr-3 object-cover border-2 border-gray-200">
                        <div>
                            <p class="text-sm font-medium text-gray-900">${document.userFullName || 'Document Author'}</p>
                            <p class="text-xs text-gray-500">Document Author</p>
                        </div>
                    </div>

                    <div class="flex items-center gap-3">
                        <a href="/Document/ViewDetails/${document.documentId}"
                           class="flex-1 bg-blue-500 hover:bg-blue-600 text-white text-sm font-medium py-3 px-4 rounded-lg transition-colors duration-200 flex items-center justify-center">
                            <i class="bx bx-show mr-2"></i>
                            View Details
                        </a>
                        <a href="${document.filePath}"
                           download
                           class="bg-green-500 hover:bg-green-600 text-white px-4 py-3 rounded-lg transition-colors duration-200"
                           title="Download Document">
                            <i class="bx bx-download text-lg"></i>
                        </a>
                        <button class="bg-gray-100 hover:bg-gray-200 text-gray-700 px-4 py-3 rounded-lg transition-colors duration-200"
                                title="Share Document">
                            <i class="bx bx-share text-lg"></i>
                        </button>
                    </div>
                </div>

                <div class="h-1 bg-gradient-to-r ${bgGradient}"></div>
            </div>
        </div>
    `;

    documentHTML += createPostDetailReactions(post);
    documentHTML += createDocumentPostActions(post, isLiked);
    documentHTML += createPostDetailComments();

    return documentHTML;
}

function getDocumentTypeStyle(fileType) {
    const type = (fileType || '').toLowerCase();

    const styles = {
        'pdf': {bgGradient: 'from-red-500 to-red-600', iconColor: 'text-red-100', fileIcon: 'bx-file-pdf'},
        'doc': {bgGradient: 'from-blue-500 to-blue-600', iconColor: 'text-blue-100', fileIcon: 'bx-file-doc'},
        'docx': {bgGradient: 'from-blue-500 to-blue-600', iconColor: 'text-blue-100', fileIcon: 'bx-file-doc'},
        'xls': {bgGradient: 'from-green-500 to-green-600', iconColor: 'text-green-100', fileIcon: 'bx-spreadsheet'},
        'xlsx': {bgGradient: 'from-green-500 to-green-600', iconColor: 'text-green-100', fileIcon: 'bx-spreadsheet'},
        'ppt': {bgGradient: 'from-orange-500 to-orange-600', iconColor: 'text-orange-100', fileIcon: 'bx-slideshow'},
        'pptx': {bgGradient: 'from-orange-500 to-orange-600', iconColor: 'text-orange-100', fileIcon: 'bx-slideshow'},
        'jpg': {bgGradient: 'from-purple-500 to-purple-600', iconColor: 'text-purple-100', fileIcon: 'bx-image'},
        'jpeg': {bgGradient: 'from-purple-500 to-purple-600', iconColor: 'text-purple-100', fileIcon: 'bx-image'},
        'png': {bgGradient: 'from-purple-500 to-purple-600', iconColor: 'text-purple-100', fileIcon: 'bx-image'},
        'gif': {bgGradient: 'from-purple-500 to-purple-600', iconColor: 'text-purple-100', fileIcon: 'bx-image'},
        'mp4': {bgGradient: 'from-pink-500 to-pink-600', iconColor: 'text-pink-100', fileIcon: 'bx-video'},
        'avi': {bgGradient: 'from-pink-500 to-pink-600', iconColor: 'text-pink-100', fileIcon: 'bx-video'},
        'mov': {bgGradient: 'from-pink-500 to-pink-600', iconColor: 'text-pink-100', fileIcon: 'bx-video'},
        'zip': {bgGradient: 'from-yellow-500 to-yellow-600', iconColor: 'text-yellow-100', fileIcon: 'bx-archive'},
        'rar': {bgGradient: 'from-yellow-500 to-yellow-600', iconColor: 'text-yellow-100', fileIcon: 'bx-archive'}
    };

    return styles[type] || {bgGradient: 'from-gray-500 to-gray-600', iconColor: 'text-gray-100', fileIcon: 'bx-file'};
}

function createDocumentMetaGrid(document) {
    let metaHTML = '';

    if (document.fileType) {
        metaHTML += `
            <div class="flex items-center space-x-3 text-sm">
                <div class="w-8 h-8 bg-blue-100 rounded-lg flex items-center justify-center">
                    <i class="bx bx-file text-blue-600"></i>
                </div>
                <div>
                    <p class="font-medium text-gray-900">File Type</p>
                    <p class="text-gray-600 uppercase">${document.fileType}</p>
                </div>
            </div>
        `;
    }

    if (document.downloadCount !== undefined) {
        metaHTML += `
            <div class="flex items-center space-x-3 text-sm">
                <div class="w-8 h-8 bg-green-100 rounded-lg flex items-center justify-center">
                    <i class="bx bx-download text-green-600"></i>
                </div>
                <div>
                    <p class="font-medium text-gray-900">Downloads</p>
                    <p class="text-gray-600">${document.downloadCount}</p>
                </div>
            </div>
        `;
    }

    if (document.visibility) {
        metaHTML += `
            <div class="flex items-center space-x-3 text-sm">
                <div class="w-8 h-8 bg-purple-100 rounded-lg flex items-center justify-center">
                    <i class="bx bx-show text-purple-600"></i>
                </div>
                <div>
                    <p class="font-medium text-gray-900">Visibility</p>
                    <p class="text-gray-600">${document.visibility}</p>
                </div>
            </div>
        `;
    }

    if (document.createdAt) {
        metaHTML += `
            <div class="flex items-center space-x-3 text-sm">
                <div class="w-8 h-8 bg-yellow-100 rounded-lg flex items-center justify-center">
                    <i class="bx bx-time text-yellow-600"></i>
                </div>
                <div>
                    <p class="font-medium text-gray-900">Created</p>
                    <p class="text-gray-600">${getTimeAgo(new Date(document.createdAt))}</p>
                </div>
            </div>
        `;
    }

    return metaHTML;
}

function createDocumentPostActions(post, isLiked) {
    return `
        <div class="flex justify-around border-t border-gray-200 pt-3 text-gray-500 text-sm font-medium">
            <button class="like-button-modal flex items-center gap-1 hover:text-pink-600 transition ${isLiked ? 'text-blue-500' : ''}" 
                    data-post-id="${post.postId}" data-is-liked="${isLiked}">
                <i class="bx ${isLiked ? 'bxs-like text-blue-500' : 'bx-like'} text-2xl"></i>
                Like
            </button>
            <button class="comment-button flex items-center gap-1 hover:text-sky-600 transition text-sky-600"
                    data-post-id="${post.postId}">
                <i class="bx bx-comment text-2xl"></i>
                <span>Comment</span>
            </button>
        </div>
    `;
}


// =====================================================
// UTILITY FUNCTIONS
// =====================================================

function getCurrentUserId() {
    const userIdMeta = document.querySelector('meta[name="user-id"]');
    if (userIdMeta) {
        return parseInt(userIdMeta.getAttribute('content'), 10);
    }

    if (typeof window.currentUserId !== 'undefined') {
        return parseInt(window.currentUserId, 10);
    }

    console.warn('Could not determine current user ID - defaulting to 0');
    return 0;
}

function setButtonState(button, text, disabled) {
    button.textContent = text;
    button.disabled = disabled;
}

function toggleDropdown(button) {
    const dropdown = button.nextElementSibling;

    if (dropdown.classList.contains('hidden')) {
        // Close all other dropdowns first
        document.querySelectorAll('.chat-dropdown').forEach(el => {
            if (el !== dropdown) {
                el.classList.add('hidden');
            }
        });

        dropdown.classList.remove('hidden');

        function closeDropdownOnClickOutside(event) {
            if (!dropdown.contains(event.target) && !button.contains(event.target)) {
                dropdown.classList.add('hidden');
                document.removeEventListener('click', closeDropdownOnClickOutside);
            }
        }

        setTimeout(() => {
            document.addEventListener('click', closeDropdownOnClickOutside);
        }, 10);
    } else {
        dropdown.classList.add('hidden');
    }
}

function showNotification(message, type = 'info') {
    console.log(`Showing notification: ${type} - ${message}`);

    const notification = document.createElement('div');

    const baseClasses = 'fixed bottom-4 right-4 p-4 rounded-lg shadow-lg z-50 transition-all duration-300';
    const typeClasses = {
        'success': 'bg-green-500 text-white',
        'error': 'bg-red-500 text-white',
        'warning': 'bg-yellow-500 text-white',
        'info': 'bg-blue-500 text-white'
    };

    notification.className = `${baseClasses} ${typeClasses[type] || typeClasses.info}`;
    notification.textContent = message;

    document.body.appendChild(notification);

    setTimeout(() => {
        notification.classList.add('opacity-0', 'translate-y-8');

        setTimeout(() => {
            notification.remove();
        }, 300);
    }, 3000);
}


/**
 * Enhanced time ago function
 */
function getTimeAgo(date) {
    // Ensure date is a valid Date object
    if (!(date instanceof Date)) {
        date = new Date(date);
    }

    // Get the current time
    const now = new Date();
    const diffMs = now - date;
    const diffSec = Math.floor(diffMs / 1000);
    const diffMin = Math.floor(diffSec / 60);
    const diffHour = Math.floor(diffMin / 60);
    const diffDay = Math.floor(diffHour / 24);

    if (diffSec < 60) {
        return 'Just now';
    } else if (diffMin < 60) {
        return `${diffMin} minute${diffMin > 1 ? 's' : ''} ago`;
    } else if (diffHour < 24) {
        return `${diffHour} hour${diffHour > 1 ? 's' : ''} ago`;
    } else if (diffDay < 30) {
        return `${diffDay} day${diffDay > 1 ? 's' : ''} ago`;
    } else {
        const options = {
            year: 'numeric',
            month: '2-digit',
            day: '2-digit'
        };
        return date.toLocaleDateString('en-US', options);
    }
}


// =====================================================
// EMOJI FUNCTIONS FOR COMMENT INPUT
// =====================================================

function toggleEmojiDropdown(button) {
    const dropdown = button.parentElement.querySelector('.emojiDropdown');
    if (dropdown.classList.contains('hidden')) {
        dropdown.classList.remove('hidden');

        // Close when clicking outside
        function closeOnClickOutside(e) {
            if (!dropdown.contains(e.target) && !button.contains(e.target)) {
                dropdown.classList.add('hidden');
                document.removeEventListener('click', closeOnClickOutside);
            }
        }

        setTimeout(() => {
            document.addEventListener('click', closeOnClickOutside);
        }, 10);
    } else {
        dropdown.classList.add('hidden');
    }
}

function addEmoji(emoji, button) {
    const emojiDropdown = button.closest('.emojiDropdown');
    const inputContainer = emojiDropdown.parentElement;
    const input = inputContainer.querySelector('input');

    if (input) {
        const cursorPosition = input.selectionStart;
        const textBefore = input.value.substring(0, cursorPosition);
        const textAfter = input.value.substring(cursorPosition);

        input.value = textBefore + emoji + textAfter;

        // Set cursor position after emoji
        const newPosition = cursorPosition + emoji.length;
        input.setSelectionRange(newPosition, newPosition);
        input.focus();
    }

    // Hide dropdown
    emojiDropdown.classList.add('hidden');
}

// =====================================================
// MENTION CLICK NAVIGATION SYSTEM
// =====================================================

/**
 * Initialize mention click handlers for navigating to user profiles
 */
function initializeMentionClickHandlers() {
    console.log('Initializing mention click handlers...');

    // Set up click handlers for existing mentions
    setupMentionClickHandlers();

    // Set up observer for dynamically added content
    setupMentionObserver();
}

/**
 * Setup click handlers for all existing mentions in the DOM
 */
function setupMentionClickHandlers() {
    // Find all mentions in posts and comments
    const mentionElements = document.querySelectorAll('.mention-link, [data-mention-user-id]');

    mentionElements.forEach(element => {
        if (!element.hasAttribute('data-mention-initialized')) {
            addMentionClickHandler(element);
        }
    });

    // Also handle bold mentions that might not have specific classes
    const boldMentions = document.querySelectorAll('strong, b');
    boldMentions.forEach(element => {
        if (isMentionElement(element) && !element.hasAttribute('data-mention-initialized')) {
            addMentionClickHandler(element);
        }
    });
}

/**
 * Check if an element is a mention based on content pattern
 */
function isMentionElement(element) {
    const text = element.textContent.trim();

    // Check if it matches mention pattern and exists in friends list
    if (text.startsWith('**') && text.endsWith('**')) {
        const name = text.slice(2, -2);
        return friendsList.some(friend => friend.fullName === name);
    }

    // Check if it's already marked as a mention
    return element.hasAttribute('data-mention-user-id') ||
        element.classList.contains('mention-link');
}

/**
 * Add click handler to a mention element
 */
function addMentionClickHandler(element) {
    const userId = getMentionUserId(element);

    if (userId) {
        element.style.cursor = 'pointer';
        element.style.color = '#3b82f6'; // Blue color for mentions
        element.style.textDecoration = 'none';
        element.setAttribute('data-mention-initialized', 'true');
        element.setAttribute('data-mention-user-id', userId);
        element.classList.add('mention-link');

        // Add hover effects
        element.addEventListener('mouseenter', function () {
            this.style.textDecoration = 'underline';
            this.style.color = '#1d4ed8'; // Darker blue on hover
        });

        element.addEventListener('mouseleave', function () {
            this.style.textDecoration = 'none';
            this.style.color = '#3b82f6'; // Original blue
        });

        // Add click handler
        element.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopPropagation();
            navigateToUserProfile(userId);
        });

        console.log(`Added click handler for mention: ${element.textContent} -> User ID: ${userId}`);
    }
}

/**
 * Get user ID from mention element
 */
function getMentionUserId(element) {
    // Check if already has user ID attribute
    const existingUserId = element.getAttribute('data-mention-user-id');
    if (existingUserId) {
        return parseInt(existingUserId);
    }

    // Extract from text content
    let mentionText = element.textContent.trim();

    // Handle **Name** format
    if (mentionText.startsWith('**') && mentionText.endsWith('**')) {
        mentionText = mentionText.slice(2, -2);
    }

    // Find user in friends list
    const friend = friendsList.find(f => f.fullName === mentionText);
    return friend ? friend.userId : null;
}

/**
 * Navigate to user profile page
 */
function navigateToUserProfile(userId) {
    if (!userId) {
        console.error('No user ID provided for navigation');
        return;
    }

    console.log(`Navigating to profile for user ID: ${userId}`);

    // Show loading indicator
    showLoadingIndicator();

    // Navigate to profile page
    window.location.href = `/User/Profile/${userId}`;
}

/**
 * Show loading indicator while navigating
 */
function showLoadingIndicator() {
    // Create overlay
    const overlay = document.createElement('div');
    overlay.id = 'navigation-loading';
    overlay.className = 'fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50';
    overlay.innerHTML = `
        <div class="bg-white rounded-lg p-6 flex items-center space-x-3">
            <div class="animate-spin inline-block w-6 h-6 border-4 rounded-full text-blue-500 border-current border-r-transparent"></div>
            <span class="text-gray-700">Loading profile...</span>
        </div>
    `;

    document.body.appendChild(overlay);

    // Remove after timeout as fallback
    setTimeout(() => {
        const existingOverlay = document.getElementById('navigation-loading');
        if (existingOverlay) {
            existingOverlay.remove();
        }
    }, 5000);
}

/**
 * Setup mutation observer to handle dynamically added mentions
 */
function setupMentionObserver() {
    const observer = new MutationObserver(function (mutations) {
        mutations.forEach(function (mutation) {
            if (mutation.type === 'childList') {
                mutation.addedNodes.forEach(function (node) {
                    if (node.nodeType === Node.ELEMENT_NODE) {
                        // Check if the added node contains mentions
                        const mentions = node.querySelectorAll('strong, b, .mention-link, [data-mention-user-id]');
                        mentions.forEach(element => {
                            if (!element.hasAttribute('data-mention-initialized') && isMentionElement(element)) {
                                addMentionClickHandler(element);
                            }
                        });

                        // Check if the node itself is a mention
                        if (!node.hasAttribute('data-mention-initialized') && isMentionElement(node)) {
                            addMentionClickHandler(node);
                        }
                    }
                });
            }
        });
    });

    // Observe the entire document for changes
    observer.observe(document.body, {
        childList: true,
        subtree: true
    });

    console.log('Mention observer setup complete');
}

/**
 * Enhanced render comment function to properly handle mentions
 */
function renderCommentContentWithMentions(content) {
    if (!content) return '';

    // Replace **Name** format with clickable mentions
    return content.replace(/\*\*(.*?)\*\*/g, function (match, name) {
        const friend = friendsList.find(f => f.fullName === name);
        if (friend) {
            return `<strong class="mention-link" data-mention-user-id="${friend.userId}" style="color: #3b82f6; cursor: pointer;">${name}</strong>`;
        }
        return `<strong>${name}</strong>`;
    });
}

/**
 * Enhanced comment rendering to include mention processing
 */
function createCommentHTMLWithMentions(comment) {
    const timeAgo = getTimeAgo(new Date(comment.createdAt));
    const isOwner = comment.isOwner || false;
    const processedContent = renderCommentContentWithMentions(comment.content);

    // Use the processed content in comment HTML
    return `
        <div class="flex items-start relative group" data-comment-id="${comment.commentId}">
            <img src="${comment.userProfilePicture || '/img/avatar.jpg'}" alt="Avatar"
                 class="w-10 h-10 rounded-full object-cover border-2 border-gray-500 shadow-md">

            <div class="ml-3 flex-1">
                <h4 class="font-semibold text-sm">${comment.userFullName}</h4>
                <p class="text-gray-700 text-sm mt-1">${processedContent}</p>

                <div class="flex items-center mt-2 space-x-4 text-xs text-gray-500">
                    <span>${timeAgo}</span>
                   <button class="like-comment-button hover:text-blue-500 transition ${comment.isLikedByCurrentUser ? 'text-blue-500 font-semibold' : ''}" 
        data-comment-id="${comment.commentId}"
        onclick="likeComment(${comment.commentId}, this)">
    <i class="bx ${comment.isLikedByCurrentUser ? 'bxs-like' : 'bx-like'} mr-1"></i>
    Like${comment.likeCount > 0 ? ` (${comment.likeCount})` : ''}
</button>
                    <button class="reply-comment-btn hover:text-green-500" 
                            data-comment-id="${comment.commentId}"
                            data-user-name="${comment.userFullName}"
                            data-depth="0">
                        Reply
                    </button>
                </div>

                <div class="reply-form-container hidden" id="reply-form-${comment.commentId}"></div>
            </div>

            ${createCommentDropdown(comment, isOwner)}
        </div>
    `;
}

/**
 * ✅ ENHANCED: Store raw content when processing mentions
 */
function processExistingComments() {
    console.log('Processing existing comments for mentions...');

    const commentElements = document.querySelectorAll('.comment-container p.text-gray-700');

    commentElements.forEach(element => {
        if (!element.hasAttribute('data-mentions-processed')) {
            const originalContent = element.textContent;

            // ✅ Store raw content for editing
            element.setAttribute('data-raw-content', originalContent);

            const processedContent = renderCommentContentWithMentions(originalContent);

            if (processedContent !== originalContent) {
                element.innerHTML = processedContent;
                element.setAttribute('data-mentions-processed', 'true');

                // Setup click handlers for new mentions
                setTimeout(() => {
                    const mentions = element.querySelectorAll('.mention-link');
                    mentions.forEach(mention => {
                        if (!mention.hasAttribute('data-mention-initialized')) {
                            addMentionClickHandler(mention);
                        }
                    });
                }, 100);
            }
        }
    });
}

// =====================================================
// INTEGRATION WITH EXISTING SYSTEM
// =====================================================

/**
 * Enhanced mention selection to store user mapping
 */
function selectMentionEnhanced(mentionItem) {
    if (!currentMentionInput) return;

    const userId = mentionItem.getAttribute('data-user-id');
    const fullName = mentionItem.getAttribute('data-full-name');

    const value = currentMentionInput.value;
    const beforeMention = value.substring(0, mentionStartPosition);
    const afterMention = value.substring(currentMentionInput.selectionStart);

    // Create mention text with markdown-style formatting
    const mentionText = `**${fullName}**`;
    const newValue = beforeMention + mentionText + ' ' + afterMention;

    // Update input value
    currentMentionInput.value = newValue;

    // Set cursor position after mention
    const newCursorPosition = beforeMention.length + mentionText.length + 1;
    currentMentionInput.setSelectionRange(newCursorPosition, newCursorPosition);

    // Store mention data for submission
    if (!currentMentionInput.mentionedUsers) {
        currentMentionInput.mentionedUsers = [];
    }

    // Add mentioned user (avoid duplicates)
    if (!currentMentionInput.mentionedUsers.find(u => u.userId === parseInt(userId))) {
        currentMentionInput.mentionedUsers.push({
            userId: parseInt(userId),
            fullName: fullName,
            mentionText: mentionText
        });
    }

    // Hide dropdown
    hideMentionDropdown();

    // Focus back to input
    currentMentionInput.focus();
}

// =====================================================
// GLOBAL WINDOW FUNCTIONS
// =====================================================

// Core modal and post management functions
window.changePostMainImage = changePostMainImage;
window.changeSharedPostMainImage = changeSharedPostMainImage;
window.toggleDropdown = toggleDropdown;

// Comment system functions
window.showReplyForm = showReplyForm;
window.hideReplyForm = hideReplyForm;
window.submitReply = submitReply;
window.toggleCommentReplies = toggleCommentReplies;
window.toggleNestedReplies = toggleNestedReplies;
window.loadPostComments = loadPostComments;
window.addComment = addComment;

// Comment UI state management
window.storeCommentUIState = storeCommentUIState;
window.restoreCommentUIState = restoreCommentUIState;
window.updateCommentCountRealTime = updateCommentCountRealTime;
window.refreshCommentsWithState = refreshCommentsWithState;
window.addToggleButtonToParentComment = addToggleButtonToParentComment;

// Enhanced reply system with auto-show functionality
window.handleReplyAddedRealTime = handleReplyAddedRealTimeWithAutoShow;
window.handleDirectReplyAddedRealTime = handleDirectReplyAddedRealTimeWithAutoShow;
window.handleNestedReplyAddedRealTime = handleNestedReplyAddedRealTimeWithAutoShow;


// Emoji system functions
window.toggleEmojiDropdown = toggleEmojiDropdown;
window.addEmoji = addEmoji;

// Mention system functions
window.setupMentionInput = setupMentionInput;
window.showMentionDropdown = showMentionDropdown;
window.hideMentionDropdown = hideMentionDropdown;
window.selectMention = selectMentionEnhanced;
window.extractMentionedUsers = extractMentionedUsers;
window.initializeMentionClickHandlers = initializeMentionClickHandlers;
window.setupMentionClickHandlers = setupMentionClickHandlers;
window.navigateToUserProfile = navigateToUserProfile;
window.renderCommentContentWithMentions = renderCommentContentWithMentions;
window.processExistingComments = processExistingComments;
window.forceReinitializeMentions = forceReinitializeMentions;

// Replace the original function
window.handlePostDeletion = handlePostDeletion;
window.handleSuccessfulDeletion = handleSuccessfulSoftDeletion;
window.removeAllSharedPostsOfDeletedPost = removeAllSharedPostsOfDeletedPost;
window.animatePostRemoval = animatePostRemoval;
window.checkIfNoPostsRemaining = checkIfNoPostsRemaining;
window.showCreatePostArea = showCreatePostArea;

// Utility functions
window.getCurrentUserId = getCurrentUserId;
window.getTimeAgo = getTimeAgo;
window.showNotification = showNotification;
window.setButtonState = setButtonState;
// Override global functions
window.initializeLikeButtons = initializeLikeButtons;
window.handleLikeClick = handleLikeClick;
window.updateAllLikeButtons = updateAllLikeButtons;
window.updateLikeCountDisplay = updateLikeCountDisplay;
window.reinitializeLikeButtons = reinitializeLikeButtons;
window.setInitialLikeStates = setInitialLikeStates;
// Initialize when DOM is ready
document.addEventListener('DOMContentLoaded', function () {
    console.log('Setting up FIXED like system...');

    // Initialize like buttons with proper server state detection
    initializeLikeButtons();

    console.log('FIXED like system ready!');
});

// Reinitialize when new content is loaded (e.g., in modals)
document.addEventListener('DOMNodeInserted', function (e) {
    if (e.target.nodeType === Node.ELEMENT_NODE) {
        const likeButtons = e.target.querySelectorAll && e.target.querySelectorAll('.like-button, .like-button-modal');
        if (likeButtons && likeButtons.length > 0) {
            setTimeout(() => {
                reinitializeLikeButtons(e.target);
            }, 100);
        }
    }
});

console.log('Fixed Like Post System loaded successfully!');
console.log('Enhanced Post Management System with Mention Feature and Auto-Show Reply Branches fully loaded!');