/**
 * ENHANCED REPORT SYSTEM WITH SUCCESS NOTIFICATIONS AND STATUS TRACKING
 * - Success notifications after report submission
 * - Auto-close modal on success
 * - Update button status to "Reported"
 * - Cache report status
 * Version: 4.1 - Enhanced with success handling
 */

// =====================================================
// 1. GLOBAL STATE MANAGEMENT
// =====================================================

/**
 * Report status cache và state management
 */
window.reportStatusCache = {
    posts: new Map(),      // postId -> {hasReported: boolean, reportId: number, timestamp: number}
    comments: new Map(),   // commentId -> {hasReported: boolean, reportId: number, timestamp: number}
    loading: new Set(),    // Track items being reported
    cacheExpiry: 5 * 60 * 1000, // 5 minutes cache

    // Check if cache is valid
    isValid(timestamp) {
        return (Date.now() - timestamp) < this.cacheExpiry;
    },

    // Get cached status
    get(type, id) {
        const cache = type === 'post' ? this.posts : this.comments;
        const data = cache.get(parseInt(id));

        if (data && this.isValid(data.timestamp)) {
            return data;
        }

        // Remove expired cache
        if (data) {
            cache.delete(parseInt(id));
        }

        return null;
    },

    // Set cached status
    set(type, id, hasReported, reportId = null) {
        const cache = type === 'post' ? this.posts : this.comments;
        cache.set(parseInt(id), {
            hasReported: hasReported,
            reportId: reportId,
            timestamp: Date.now()
        });

        console.log(`📝 Cached ${type} ${id} report status:`, hasReported);
    },

    // Mark as being processed
    setLoading(type, id, isLoading = true) {
        const key = `${type}-${id}`;
        if (isLoading) {
            this.loading.add(key);
        } else {
            this.loading.delete(key);
        }
    },

    // Check if currently being processed
    isLoading(type, id) {
        return this.loading.has(`${type}-${id}`);
    },

    // Clear all cache
    clear() {
        this.posts.clear();
        this.comments.clear();
        this.loading.clear();
        console.log('🧹 Report cache cleared');
    }
};

// =====================================================
// 2. ENHANCED NOTIFICATION SYSTEM
// =====================================================

/**
 * ✅ NEW: Enhanced notification system with better styling and animations
 */
function showUnifiedReportNotification(isSuccess, message, duration = 4000) {
    console.log(`📢 Showing ${isSuccess ? 'success' : 'error'} notification: ${message}`);

    // Remove any existing notifications
    const existingNotifications = document.querySelectorAll('.report-notification');
    existingNotifications.forEach(notification => notification.remove());

    const notification = document.createElement('div');
    // CHANGED: Moved from top-4 right-4 to bottom-4 right-4
    // CHANGED: Animation direction from translate-x-full to translate-y-full (slide up from bottom)
    notification.className = 'report-notification fixed bottom-4 right-20 z-[9999] transform translate-y-full transition-all duration-500 ease-out';
    
    const bgColor = isSuccess ? 'bg-green-500' : 'bg-red-500';
    const icon = isSuccess ? '✅' : '❌';

    notification.innerHTML = `
        <div class="${bgColor} text-white px-6 py-4 rounded-lg shadow-2xl max-w-md">
            <div class="flex items-center space-x-3">
                <div class="text-xl flex-shrink-0">${icon}</div>
                <div class="flex-1">
                    <p class="font-medium text-sm leading-tight">${message}</p>
                </div>
                <button onclick="this.closest('.report-notification').remove()" 
                        class="text-white/80 hover:text-white text-lg ml-2 flex-shrink-0">
                    ×
                </button>
            </div>
        </div>
    `;

    document.body.appendChild(notification);

    // CHANGED: Animate in from bottom instead of right
    requestAnimationFrame(() => {
        notification.classList.remove('translate-y-full');
        notification.classList.add('translate-y-0');
    });

    // Auto remove after duration
    setTimeout(() => {
        if (notification.parentNode) {
            // CHANGED: Slide back down instead of right
            notification.classList.add('translate-y-full');
            setTimeout(() => {
                if (notification.parentNode) {
                    notification.remove();
                }
            }, 500);
        }
    }, duration);
}


// =====================================================
// 3. ENHANCED MODAL MANAGEMENT
// =====================================================

/**
 * ✅ ENHANCED: Close report modal with animation and cleanup
 */
function closeReportModal(modalId) {
    const modal = document.getElementById(modalId);
    if (!modal) return;

    // Close immediately - no animation delay
    modal.classList.add('hidden');
    clearReportForm(modalId);
}

/**
 * ✅ NEW: Clear report form data
 */
function clearReportForm(modalId) {
    if (modalId === 'reportPostModal') {
        const descriptionField = document.getElementById('reportDescription');
        const errorField = document.getElementById('reportDescriptionError');
        if (descriptionField) descriptionField.value = '';
        if (errorField) errorField.classList.add('hidden');
    } else if (modalId === 'reportCommentModal') {
        const descriptionField = document.getElementById('reportCommentDescription');
        const errorField = document.getElementById('reportCommentDescriptionError');
        if (descriptionField) descriptionField.value = '';
        if (errorField) errorField.classList.add('hidden');
    }
}

// =====================================================
// 4. FAST REPORT STATUS CHECKING
// =====================================================

/**
 * ✅ FAST: Check report status with caching và debouncing
 */
async function checkReportStatus(type, id) {
    const targetType = type === 'post' ? 'Post' : 'Comment';
    const numericId = parseInt(id);

    // Check cache first
    const cached = window.reportStatusCache.get(type, numericId);
    if (cached !== null) {
        console.log(`⚡ Using cached status for ${type} ${id}:`, cached.hasReported);
        return cached;
    }

    // Prevent duplicate requests
    if (window.reportStatusCache.isLoading(type, numericId)) {
        console.log(`⏳ Already checking ${type} ${id}, waiting...`);
        return null;
    }

    try {
        window.reportStatusCache.setLoading(type, numericId, true);

        const response = await fetch(`/Report/CheckStatus?targetType=${targetType}&targetId=${numericId}`, {
            method: 'GET',
            credentials: 'include',
            headers: {
                'Content-Type': 'application/json'
            }
        });

        if (!response.ok) {
            throw new Error(`HTTP ${response.status}`);
        }

        const result = await response.json();
        const hasReported = result.hasReported || false;
        const reportId = result.reportId || null;

        // Cache the result
        window.reportStatusCache.set(type, numericId, hasReported, reportId);

        return {hasReported, reportId, timestamp: Date.now()};

    } catch (error) {
        console.error(`❌ Error checking report status for ${type} ${id}:`, error);
        // Cache false status to prevent repeated failed requests
        window.reportStatusCache.set(type, numericId, false);
        return {hasReported: false, reportId: null, timestamp: Date.now()};
    } finally {
        window.reportStatusCache.setLoading(type, numericId, false);
    }
}

/**
 * ✅ FAST: Batch check multiple report statuses
 */
async function batchCheckReportStatus(items) {
    const requests = items.map(item => checkReportStatus(item.type, item.id));

    try {
        const results = await Promise.allSettled(requests);

        results.forEach((result, index) => {
            if (result.status === 'fulfilled' && result.value) {
                const item = items[index];
                updateReportButtonStatus(item.type, item.id, result.value.hasReported);
            }
        });

        console.log(`⚡ Batch checked ${items.length} report statuses`);
    } catch (error) {
        console.error('❌ Error in batch report status check:', error);
    }
}

// =====================================================
// 5. UI UPDATE FUNCTIONS
// =====================================================

/**
 * ✅ ENHANCED: Update report button status with better visual feedback
 */
function updateReportButtonStatus(type, id, hasReported) {
    const targetAttribute = type === 'post' ? 'data-post-id' : 'data-comment-id';
    const modalTarget = type === 'post' ? 'reportPostModal' : 'reportCommentModal';

    // Find all report buttons for this item
    const buttons = document.querySelectorAll(`[data-target="${modalTarget}"][${targetAttribute}="${id}"]`);

    buttons.forEach(button => {
        updateSingleReportButton(button, hasReported, type);
    });

    console.log(`🔄 Updated ${buttons.length} report buttons for ${type} ${id}, reported: ${hasReported}`);
}

/**
 * ✅ ENHANCED: Update individual report button with animations
 */
function updateSingleReportButton(button, hasReported, type) {
    if (!button) return;

    const icon = button.querySelector('i');
    const textSpan = button.querySelector('span');

    // Add transition for smooth updates
    button.style.transition = 'all 0.3s ease';

    if (hasReported) {
        // Already reported state
        button.classList.add('reported-already');
        button.classList.remove('hover:bg-gray-100');
        button.classList.add('bg-green-100', 'text-green-700', 'cursor-not-allowed');

        if (icon) {
            icon.className = 'bx bx-check text-base text-green-600';
        }

        if (textSpan) {
            textSpan.textContent = 'Reported';
        } else {
            // If no span, update button text directly
            const iconHtml = icon ? icon.outerHTML : '';
            button.innerHTML = iconHtml + ' Reported';
        }

        // Disable clicking
        button.style.pointerEvents = 'none';
        button.title = `You have already reported this ${type}`;

        // Add success animation
        button.style.transform = 'scale(1.05)';
        setTimeout(() => {
            button.style.transform = 'scale(1)';
        }, 200);

    } else {
        // Can report state
        button.classList.remove('reported-already', 'bg-green-100', 'text-green-700', 'cursor-not-allowed');
        button.classList.add('hover:bg-gray-100', 'text-gray-700');

        if (icon) {
            icon.className = 'bx bx-flag text-base';
        }

        if (textSpan) {
            textSpan.textContent = `Report ${type.charAt(0).toUpperCase() + type.slice(1)}`;
        } else {
            // If no span, update button text directly
            const iconHtml = icon ? icon.outerHTML : '';
            button.innerHTML = iconHtml + ` Report ${type.charAt(0).toUpperCase() + type.slice(1)}`;
        }

        // Enable clicking
        button.style.pointerEvents = 'auto';
        button.title = `Report this ${type}`;
    }
}

/**
 * ✅ NEW: Initialize report status for visible items
 */
// Trong initializeReportStatuses - đơn giản hóa
function initializeReportStatuses() {
    // Skip initial batch check - chỉ check khi cần
    console.log('Report system ready - checking on demand only');
}

// =====================================================
// 6. ENHANCED REPORT SUBMISSION
// =====================================================

/**
 * ✅ ENHANCED: Fast report submission with success handling and modal closure
 */
// Trong reportScript.js - cập nhật submitReportOptimized
async function submitReportOptimized(targetType, targetId, reason) {
    const type = targetType.toLowerCase();
    const numericId = parseInt(targetId);

    // SKIP validation check - submit trực tiếp
    try {
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
        if (!token) throw new Error('Security token not found');

        // Immediate UI update
        updateReportButtonStatus(type, numericId, true);

        // Single API call - no pre-validation
        const response = await fetch('/Report/SubmitReport', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': token
            },
            body: JSON.stringify({
                TargetType: targetType,
                TargetId: numericId,
                Reason: reason
            })
        });

        if (!response.ok) throw new Error(`HTTP ${response.status}`);
        const result = await response.json();

        if (result.isSuccess || result.success) {
            // Success - cache và close modal ngay lập tức
            window.reportStatusCache.set(type, numericId, true);
            showUnifiedReportNotification(true, 'Report submitted successfully');
            closeReportModal(type === 'post' ? 'reportPostModal' : 'reportCommentModal');
            return true;
        } else {
            // Handle duplicate/error
            updateReportButtonStatus(type, numericId, false);
            const isDuplicate = result.message?.toLowerCase().includes('already');

            if (isDuplicate) {
                window.reportStatusCache.set(type, numericId, true);
                updateReportButtonStatus(type, numericId, true);
                closeReportModal(type === 'post' ? 'reportPostModal' : 'reportCommentModal');
            }

            showUnifiedReportNotification(false, result.message || 'Failed to submit report');
            return false;
        }
    } catch (error) {
        updateReportButtonStatus(type, numericId, false);
        showUnifiedReportNotification(false, error.message);
        return false;
    }
}

// =====================================================
// 7. ENHANCED MODAL FUNCTIONS
// =====================================================

/**
 * ✅ ENHANCED: Open report modal with pre-check and better UX
 */
function openReportModalEnhanced(type, id) {
    console.log(`📝 Opening ${type} report modal for: ${id}`);

    // Quick cache check first
    const cached = window.reportStatusCache.get(type, id);
    if (cached && cached.hasReported) {
        console.log('⚠️ Already reported (cached), showing notification instead of modal');
        showUnifiedReportNotification(false, `You have already reported this ${type} before.`);
        return;
    }

    const modalId = type === 'post' ? 'reportPostModal' : 'reportCommentModal';
    const modal = document.getElementById(modalId);

    if (!modal) {
        console.error(`❌ ${type} report modal not found`);
        showUnifiedReportNotification(false, 'Report modal not available');
        return;
    }

    // Setup modal data
    if (type === 'post') {
        const postIdField = document.getElementById('reportTargetId');
        const descriptionField = document.getElementById('reportDescription');
        const errorField = document.getElementById('reportDescriptionError');

        if (postIdField) postIdField.value = id;
        if (descriptionField) descriptionField.value = '';
        if (errorField) errorField.classList.add('hidden');

        // Focus on description
        setTimeout(() => {
            if (descriptionField) descriptionField.focus();
        }, 100);

    } else {
        const commentIdField = document.getElementById('reportCommentId');
        const descriptionField = document.getElementById('reportCommentDescription');
        const errorField = document.getElementById('reportCommentDescriptionError');

        if (commentIdField) commentIdField.value = id;
        if (descriptionField) descriptionField.value = '';
        if (errorField) errorField.classList.add('hidden');

        // Focus on description
        setTimeout(() => {
            if (descriptionField) descriptionField.focus();
        }, 100);
    }

    // Show modal with animation
    modal.classList.remove('hidden');
    modal.style.zIndex = '9999';
    modal.style.opacity = '0';
    modal.style.transition = 'opacity 0.3s ease';

    requestAnimationFrame(() => {
        modal.style.opacity = '1';
    });

    // ✅ BACKGROUND CHECK: Verify report status while modal is open
    checkReportStatus(type, id).then(status => {
        if (status && status.hasReported) {
            console.log('⚠️ Background check confirmed already reported, closing modal');
            closeReportModal(modalId);
            showUnifiedReportNotification(false, `You have already reported this ${type} before.`);
        }
    });

    console.log(`✅ ${type} report modal opened`);
}

// =====================================================
// 8. UPDATED SUBMISSION HANDLERS
// =====================================================

/**
 * ✅ UPDATED: Handle post report submission with enhanced success handling
 */
function handlePostReportSubmissionOptimized() {
    console.log('⚡ Handling optimized post report submission...');

    const postId = document.getElementById('reportTargetId')?.value;
    const reason = document.getElementById('reportDescription')?.value?.trim();
    const errorField = document.getElementById('reportDescriptionError');
    const submitBtn = document.getElementById('submitReport');

    // Prevent double submission
    if (submitBtn?.disabled) {
        console.log('⚠️ Post report already processing, ignoring');
        return;
    }

    // Validation
    if (!postId) {
        console.error('❌ No post ID found');
        showUnifiedReportNotification(false, 'Cannot identify the post to report');
        return;
    }

    if (!reason || reason.length < 10) {
        console.error('❌ Invalid reason provided');
        if (errorField) {
            errorField.textContent = 'Please enter a reason with at least 10 characters.';
            errorField.classList.remove('hidden');
        }
        return;
    }

    // Hide error
    if (errorField) errorField.classList.add('hidden');

    // Set loading state with better UI feedback
    const originalText = submitBtn?.textContent || 'Submit Report';
    if (submitBtn) {
        submitBtn.innerHTML = `
            <div class="flex items-center justify-center">
                <div class="animate-spin inline-block w-4 h-4 border-2 rounded-full border-white border-r-transparent mr-2"></div>
                Submitting...
            </div>
        `;
        submitBtn.disabled = true;
        submitBtn.style.pointerEvents = 'none';
    }

    // Submit with optimization
    submitReportOptimized('Post', postId, reason)
        .then(success => {
            if (success) {
                clearReportForm('reportPostModal');
            }
        })
        .catch(error => {
            console.error('❌ Unexpected error in post report:', error);
            showUnifiedReportNotification(false, 'Unexpected error occurred. Please try again.');
        })
        .finally(() => {
            setTimeout(() => {
                if (submitBtn) {
                    submitBtn.textContent = originalText;
                    submitBtn.disabled = false;
                    submitBtn.style.pointerEvents = 'auto';
                }
            }, 1000);
        });
}

/**
 * ✅ UPDATED: Handle comment report submission with enhanced success handling
 */
function handleCommentReportSubmissionOptimized() {
    console.log('⚡ Handling optimized comment report submission...');

    const commentId = document.getElementById('reportCommentId')?.value;
    const reason = document.getElementById('reportCommentDescription')?.value?.trim();
    const errorField = document.getElementById('reportCommentDescriptionError');
    const submitBtn = document.getElementById('submitCommentReport');

    // Prevent double submission
    if (submitBtn?.disabled) {
        console.log('⚠️ Comment report already processing, ignoring');
        return;
    }

    // Validation
    if (!commentId) {
        console.error('❌ No comment ID found');
        showUnifiedReportNotification(false, 'Cannot identify the comment to report');
        return;
    }

    if (!reason || reason.length < 10) {
        console.error('❌ Invalid reason provided');
        if (errorField) {
            errorField.textContent = 'Please enter a reason with at least 10 characters.';
            errorField.classList.remove('hidden');
        }
        return;
    }

    // Hide error
    if (errorField) errorField.classList.add('hidden');

    // Set loading state with better UI feedback
    const originalText = submitBtn?.textContent || 'Submit Report';
    if (submitBtn) {
        submitBtn.innerHTML = `
            <div class="flex items-center justify-center">
                <div class="animate-spin inline-block w-4 h-4 border-2 rounded-full border-white border-r-transparent mr-2"></div>
                Submitting...
            </div>
        `;
        submitBtn.disabled = true;
        submitBtn.style.pointerEvents = 'none';
    }

    // Submit with optimization
    submitReportOptimized('Comment', commentId, reason)
        .then(success => {
            if (success) {
                clearReportForm('reportCommentModal');
            }
        })
        .catch(error => {
            console.error('❌ Unexpected error in comment report:', error);
            showUnifiedReportNotification(false, 'Unexpected error occurred. Please try again.');
        })
        .finally(() => {
            setTimeout(() => {
                if (submitBtn) {
                    submitBtn.textContent = originalText;
                    submitBtn.disabled = false;
                    submitBtn.style.pointerEvents = 'auto';
                }
            }, 1000);
        });
}

// =====================================================
// 9. ENHANCED INITIALIZATION
// =====================================================

/**
 * ✅ ENHANCED: Initialize optimized report system
 */
function initializeOptimizedReportSystem() {
    console.log('🚀 Initializing Enhanced Report System...');

    // Clean up old system
    if (typeof cleanupOldReportListeners === 'function') {
        cleanupOldReportListeners();
    }

    // Setup optimized event handlers
    setupOptimizedReportHandlers();

    // Initialize report statuses for visible items
    setTimeout(() => {
        initializeReportStatuses();
    }, 500);

    console.log('✅ Enhanced Report System initialized');
}

/**
 * ✅ NEW: Setup optimized report handlers
 */
function setupOptimizedReportHandlers() {
    console.log('🎯 Setting up optimized report handlers...');

    // Enhanced event delegation with status checking
    const optimizedReportHandler = function (e) {
        const reportButton = e.target.closest('[data-target="reportPostModal"], [data-target="reportCommentModal"]');

        if (reportButton) {
            e.preventDefault();
            e.stopPropagation();

            // Check if already reported
            if (reportButton.classList.contains('reported-already')) {
                const type = reportButton.getAttribute('data-target') === 'reportPostModal' ? 'post' : 'comment';
                showUnifiedReportNotification(false, `You have already reported this ${type} before.`);
                return false;
            }

            const modalTarget = reportButton.getAttribute('data-target');
            const postId = reportButton.getAttribute('data-post-id');
            const commentId = reportButton.getAttribute('data-comment-id');

            if (modalTarget === 'reportPostModal' && postId) {
                openReportModalEnhanced('post', postId);
            } else if (modalTarget === 'reportCommentModal' && commentId) {
                openReportModalEnhanced('comment', commentId);
            }

            return false;
        }
    };

    // Store for cleanup
    window.optimizedReportHandler = optimizedReportHandler;

    // Add event listener
    document.addEventListener('click', optimizedReportHandler, true);

    // Setup submission handlers
    setupOptimizedSubmissionHandlers();

    console.log('📌 Optimized event delegation setup completed');
}

/**
 * ✅ NEW: Setup optimized submission handlers
 */
function setupOptimizedSubmissionHandlers() {
    // Post report submission
    const submitPostBtn = document.getElementById('submitReport');
    if (submitPostBtn) {
        const newSubmitPostBtn = submitPostBtn.cloneNode(true);
        submitPostBtn.parentNode.replaceChild(newSubmitPostBtn, submitPostBtn);

        newSubmitPostBtn.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopImmediatePropagation();

            if (this.dataset.processing === 'true') return;

            this.dataset.processing = 'true';
            handlePostReportSubmissionOptimized();

            setTimeout(() => {
                this.dataset.processing = 'false';
            }, 2000);
        });
    }

    // Comment report submission
    const submitCommentBtn = document.getElementById('submitCommentReport');
    if (submitCommentBtn) {
        const newSubmitCommentBtn = submitCommentBtn.cloneNode(true);
        submitCommentBtn.parentNode.replaceChild(newSubmitCommentBtn, submitCommentBtn);

        newSubmitCommentBtn.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopImmediatePropagation();

            if (this.dataset.processing === 'true') return;

            this.dataset.processing = 'true';
            handleCommentReportSubmissionOptimized();

            setTimeout(() => {
                this.dataset.processing = 'false';
            }, 2000);
        });
    }
}

// =====================================================
// 10. REINITIALIZE FOR DYNAMIC CONTENT
// =====================================================

/**
 * ✅ ENHANCED: Reinitialize for dynamic content
 */
function reinitializeOptimizedReportSystem() {
    console.log('🔄 Reinitializing optimized report system...');

    // Cleanup old handlers
    if (window.optimizedReportHandler) {
        document.removeEventListener('click', window.optimizedReportHandler, true);
        delete window.optimizedReportHandler;
    }

    // Wait for DOM updates
    setTimeout(() => {
        setupOptimizedReportHandlers();

        // Check status for new items
        setTimeout(() => {
            initializeReportStatuses();
        }, 200);

        console.log('✅ Optimized report system reinitialized');
    }, 100);
}

// =====================================================
// 11. INTEGRATION & EXPORTS
// =====================================================

/**
 * Integration with existing systems
 */
function integrateWithExistingSystem() {
    // Override existing report functions
    if (typeof window.openReportPostModal === 'function') {
        window.openReportPostModal = (postId) => openReportModalEnhanced('post', postId);
    }

    if (typeof window.openReportCommentModal === 'function') {
        window.openReportCommentModal = (commentId) => openReportModalEnhanced('comment', commentId);
    }

    // Override submission functions
    if (typeof window.handlePostReportSubmission === 'function') {
        window.handlePostReportSubmission = handlePostReportSubmissionOptimized;
    }

    if (typeof window.handleCommentReportSubmission === 'function') {
        window.handleCommentReportSubmission = handleCommentReportSubmissionOptimized;
    }

    // Hook into post management system
    if (typeof window.reinitializeButtonsInContainer === 'function') {
        const originalReinitialize = window.reinitializeButtonsInContainer;
        window.reinitializeButtonsInContainer = function (container) {
            originalReinitialize(container);
            setTimeout(() => {
                reinitializeOptimizedReportSystem();
            }, 200);
        };
    }
}

// =====================================================
// 12. INITIALIZATION
// =====================================================

/**
 * Initialize on DOM ready
 */
document.addEventListener('DOMContentLoaded', function () {
    setTimeout(() => {
        initializeOptimizedReportSystem();
        integrateWithExistingSystem();

        // Export functions globally
        window.checkReportStatus = checkReportStatus;
        window.batchCheckReportStatus = batchCheckReportStatus;
        window.updateReportButtonStatus = updateReportButtonStatus;
        window.initializeReportStatuses = initializeReportStatuses;
        window.submitReportOptimized = submitReportOptimized;
        window.openReportModalEnhanced = openReportModalEnhanced;
        window.reinitializeOptimizedReportSystem = reinitializeOptimizedReportSystem;
        window.showUnifiedReportNotification = showUnifiedReportNotification;
        window.closeReportModal = closeReportModal;

        // Export for backward compatibility
        window.openReportPostModal = (postId) => openReportModalEnhanced('post', postId);
        window.openReportCommentModal = (commentId) => openReportModalEnhanced('comment', commentId);
        window.reinitializeReportButtons = reinitializeOptimizedReportSystem;

        console.log('🎯 Enhanced Report System with Success Notifications ready!');
        console.log('📊 Features enabled:');
        console.log('  • ✅ Success notifications with auto-close modal');
        console.log('  • 🔄 Real-time "Reported" status updates');
        console.log('  • ⚡ Fast loading with caching');
        console.log('  • 📝 Smart duplicate detection');
        console.log('  • 🎨 Enhanced UI animations');

    }, 600);
});

// Clear cache on page unload to prevent stale data
window.addEventListener('beforeunload', function () {
    if (window.reportStatusCache) {
        window.reportStatusCache.clear();
    }
});

console.log('🚀 Enhanced Report System with Success Notifications & Status Updates loaded!');