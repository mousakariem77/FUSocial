/**
 * ENHANCED NOTIFICATION SYSTEM - Frontend Integration with Friend Requests
 * Author: Enhanced Notification System
 * Description: Handles loading and displaying notifications including friend requests in the UI
 */

// Global notification state
let notificationState = {
    isLoaded: false,
    notifications: [],
    unreadCount: 0,
    lastFetchTime: null
};

// Initialize notification system
document.addEventListener('DOMContentLoaded', function () {
    console.log('Initializing notification system...');

    initializeNotificationPanel();
    loadNotifications();

    // Load notifications every 30 seconds
    setInterval(loadNotifications, 30000);

    console.log('Notification system initialized');
});

/**
 * Initialize notification panel event handlers
 */
function initializeNotificationPanel() {
    // Handle notification bell click
    const notificationBell = document.querySelector('button[onclick*="toggleDropdown"]');
    if (notificationBell) {
        // Find the one that controls notification panel
        const notificationPanels = document.querySelectorAll('#notificationPanel');
        if (notificationPanels.length > 0) {
            notificationBell.addEventListener('click', function (e) {
                if (e.target.closest('.bx-bell') || e.target.classList.contains('bx-bell')) {
                    e.preventDefault();
                    toggleNotificationPanel();
                }
            });
        }
    }

    // Handle click outside to close
    document.addEventListener('click', function (e) {
        const notificationPanel = document.getElementById('notificationPanel');
        const notificationButton = document.querySelector('.bx-bell')?.closest('button');

        if (notificationPanel &&
            !notificationPanel.contains(e.target) &&
            !notificationButton?.contains(e.target)) {
            closeNotificationPanel();
        }
    });
}

/**
 * Toggle notification panel visibility
 */
function toggleNotificationPanel() {
    const notificationPanel = document.getElementById('notificationPanel');
    if (!notificationPanel) return;

    if (notificationPanel.classList.contains('hidden')) {
        showNotificationPanel();
    } else {
        closeNotificationPanel();
    }
}

/**
 * Show notification panel
 */
function showNotificationPanel() {
    const notificationPanel = document.getElementById('notificationPanel');
    if (!notificationPanel) return;

    notificationPanel.classList.remove('hidden');
    notificationPanel.style.pointerEvents = 'auto';
    notificationPanel.style.transform = 'scale(1)';
    notificationPanel.style.opacity = '1';

    // Load fresh notifications when opening
    loadNotifications();

    // Mark all non-friend notifications as read after a short delay
    setTimeout(() => {
        markAllNonFriendNotificationsAsRead();
    }, 1000);
}

/**
 * Close notification panel
 */
function closeNotificationPanel() {
    const notificationPanel = document.getElementById('notificationPanel');
    if (!notificationPanel) return;

    notificationPanel.style.transform = 'scale(0.95)';
    notificationPanel.style.opacity = '0';
    notificationPanel.style.pointerEvents = 'none';

    setTimeout(() => {
        notificationPanel.classList.add('hidden');
    }, 200);
}

/**
 * Load notifications from server - Enhanced version with friend request support
 */
async function loadNotifications() {
    const notificationList = document.getElementById('notification-list');
    if (!notificationList) return;

    try {
        const userId = getCurrentUserId();
        if (!userId) {
            console.log('No user ID found, skipping notification load');
            displayEmptyNotifications();
            return;
        }

        // Show loading state
        notificationList.innerHTML = `
            <div class="flex justify-center items-center py-8">
                <div class="animate-spin inline-block w-6 h-6 border-4 rounded-full text-blue-500 border-current border-r-transparent"></div>
                <span class="ml-2 text-sm text-gray-600">Loading notifications...</span>
            </div>
        `;

        const response = await fetch(`https://localhost:9999/api/Notification/user/${userId}`, {
            method: 'GET',
            credentials: 'include',
            headers: {
                'Content-Type': 'application/json'
            }
        });

        if (!response.ok) {
            if (response.status === 404) {
                displayEmptyNotifications();
                notificationState.notifications = [];
                notificationState.unreadCount = 0;
                updateNotificationBadge();
                return;
            } else {
                throw new Error(`HTTP ${response.status}: ${response.statusText}`);
            }
        }

        const result = await response.json();

        // Handle different response formats
        let notifications = [];
        if (result.isSuccess && result.result) {
            notifications = result.result;
        } else if (Array.isArray(result)) {
            notifications = result;
        } else if (result.isSuccess === false) {
            console.log('API returned error:', result.message);
            displayEmptyNotifications();
            return;
        }

        if (notifications && notifications.length > 0) {
            notificationState.notifications = notifications;
            notificationState.unreadCount = notifications.filter(n => !n.isRead).length;
            notificationState.lastFetchTime = new Date();
            notificationState.isLoaded = true;

            updateNotificationUI();
            updateNotificationBadge();

            console.log(`Loaded ${notifications.length} notifications (${notificationState.unreadCount} unread)`);
        } else {
            console.log('No notifications found');
            displayEmptyNotifications();
            notificationState.notifications = [];
            notificationState.unreadCount = 0;
            updateNotificationBadge();
        }
    } catch (error) {
        console.error('Error loading notifications:', error);
        displayNotificationError();
    }
}

/**
 * Update notification UI with loaded data - Enhanced with friend requests
 */
function updateNotificationUI() {
    const notificationList = document.getElementById('notification-list');
    if (!notificationList) return;

    if (!notificationState.notifications || notificationState.notifications.length === 0) {
        displayEmptyNotifications();
        return;
    }

    let notificationsHTML = '';

    notificationState.notifications.forEach(notification => {
        if (notification.type === 'Friend') {
            notificationsHTML += createFriendRequestHTML(notification);
        } else {
            notificationsHTML += createNotificationHTML(notification);
        }
    });

    notificationList.innerHTML = notificationsHTML;

    // Add click handlers for notification items
    addNotificationClickHandlers();
}

/**
 * FIXED: Create HTML for friend request notification
 * Logic rõ ràng:
 * - notification.referenceId = senderId (người gửi lời mời)
 * - notification.userId = receiverId (người nhận lời mời - current user)
 */
function createFriendRequestHTML(notification) {
    const timeAgo = getTimeAgo(new Date(notification.createdAt));
    const senderId = notification.referenceId;      // Người gửi lời mời  
    const receiverId = notification.userId;         // Người nhận lời mời (current user)

    return `
        <div class="flex flex-col gap-2 px-4 py-3 hover:bg-gray-50 border-l-4 border-yellow-400 bg-yellow-50">
            <div class="flex items-center gap-2">
                <div class="flex-shrink-0">
                    <div class="w-10 h-10 bg-yellow-100 rounded-full flex items-center justify-center">
                        <i class="bx bx-user-plus text-yellow-600 text-lg"></i>
                    </div>
                </div>
                <div class="flex-1">
                    <p class="text-sm text-gray-800 leading-relaxed break-words">
                        ${notification.message}
                    </p>
                    <p class="text-xs text-gray-500 mt-1">
                        ${timeAgo}
                    </p>
                </div>
            </div>
            <div class="flex gap-3 mt-2 ml-12">
                <button class="px-4 py-1.5 rounded bg-green-500 text-white hover:bg-green-600 font-medium text-sm transition-colors"
                        onclick="acceptNotificationFriend(${senderId}, ${receiverId}, this, ${notification.notificationId})">
                   Accept
                </button>
                <button class="px-4 py-1.5 rounded bg-gray-200 text-gray-700 hover:bg-gray-300 font-medium text-sm transition-colors"
                        onclick="declineNotificationFriend(${senderId}, ${receiverId}, this, ${notification.notificationId})">
                    Decline
                </button>
            </div>
        </div>
    `;
}

/**
 * Create HTML for a regular notification
 */
function createNotificationHTML(notification) {
    const timeAgo = getTimeAgo(new Date(notification.createdAt));
    const isUnread = !notification.isRead;
    const {icon, color, bgColor} = getNotificationStyle(notification.type);

    return `
        <div class="notification-item flex items-start p-3 hover:bg-gray-50 transition-colors cursor-pointer ${isUnread ? 'bg-blue-50 border-l-4 border-blue-400' : ''}" 
             data-notification-id="${notification.notificationId}"
             data-reference-id="${notification.referenceId}"
             data-type="${notification.type}">
            
            <!-- Notification Icon -->
            <div class="flex-shrink-0 mr-3">
                <div class="w-10 h-10 ${bgColor} rounded-full flex items-center justify-center">
                    <i class="bx ${icon} ${color} text-lg"></i>
                </div>
            </div>

            <!-- Notification Content -->
            <div class="flex-1 min-w-0">
                <!-- Unread indicator -->
                ${isUnread ? '<div class="w-2 h-2 bg-blue-500 rounded-full float-right mt-1"></div>' : ''}
                
                <!-- Message -->
                <p class="text-sm text-gray-800 leading-relaxed break-words">
                    ${notification.message}
                </p>
                
                <!-- Time -->
                <p class="text-xs text-gray-500 mt-1">
                    ${timeAgo}
                </p>
            </div>
        </div>
    `;
}

/**
 * Get notification styling based on type
 */
function getNotificationStyle(type) {
    const styles = {
        'like': {
            icon: 'bx-heart',
            color: 'text-pink-600',
            bgColor: 'bg-pink-100'
        },
        'comment': {
            icon: 'bx-comment',
            color: 'text-blue-600',
            bgColor: 'bg-blue-100'
        },
        'reply': {
            icon: 'bx-reply',
            color: 'text-green-600',
            bgColor: 'bg-green-100'
        },
        'share': {
            icon: 'bx-share',
            color: 'text-purple-600',
            bgColor: 'bg-purple-100'
        },
        'mention': {
            icon: 'bx-at',
            color: 'text-yellow-600',
            bgColor: 'bg-yellow-100'
        },
        'Friend': {
            icon: 'bx-user-plus',
            color: 'text-yellow-600',
            bgColor: 'bg-yellow-100'
        }
    };

    return styles[type] || {
        icon: 'bx-bell',
        color: 'text-gray-600',
        bgColor: 'bg-gray-100'
    };
}

/**
 * Add click handlers to notification items
 */
function addNotificationClickHandlers() {
    const notificationItems = document.querySelectorAll('.notification-item');

    notificationItems.forEach(item => {
        item.addEventListener('click', function () {
            const notificationId = this.getAttribute('data-notification-id');
            const referenceId = this.getAttribute('data-reference-id');
            const type = this.getAttribute('data-type');

            handleNotificationClick(notificationId, referenceId, type);
        });
    });
}

/**
 * Handle notification item click
 */
function handleNotificationClick(notificationId, referenceId, type) {
    console.log(`Notification clicked: ${notificationId}, type: ${type}, ref: ${referenceId}`);

    // Mark notification as read
    markNotificationAsRead(notificationId);

    // Navigate based on notification type
    navigateToNotificationTarget(referenceId, type);

    // Close notification panel
    closeNotificationPanel();
}

/**
 * Navigate to notification target
 */
function navigateToNotificationTarget(referenceId, type) {
    if (!referenceId) return;

    switch (type) {
        case 'like':
        case 'comment':
        case 'reply':
        case 'share':
        case 'mention':
            // Open post detail modal or navigate to post
            if (typeof openPostDetailModal === 'function') {
                openPostDetailModal(referenceId);
            } else {
                // Fallback to page navigation
                window.location.href = `/Post/Details/${referenceId}`;
            }
            break;
        default:
            console.log('Unknown notification type:', type);
    }
}

/**
 * Mark single notification as read
 */
async function markNotificationAsRead(notificationId) {
    try {
        const response = await fetch(`https://localhost:9999/api/Notification/mark-read/${notificationId}`, {
            method: 'PUT',
            credentials: 'include',
            headers: {
                'Content-Type': 'application/json'
            }
        });

        if (response.ok) {
            // Update local state
            const notification = notificationState.notifications.find(n => n.notificationId == notificationId);
            if (notification && !notification.isRead) {
                notification.isRead = true;
                notificationState.unreadCount = Math.max(0, notificationState.unreadCount - 1);
                updateNotificationBadge();
            }
        }
    } catch (error) {
        console.error('Error marking notification as read:', error);
    }
}

/**
 * Mark all non-friend notifications as read
 */
async function markAllNonFriendNotificationsAsRead() {
    try {
        const userId = getCurrentUserId();
        if (!userId) return;

        const nonFriendUnreadCount = notificationState.notifications.filter(n =>
            !n.isRead && n.type !== 'Friend'
        ).length;

        if (nonFriendUnreadCount === 0) return;

        const response = await fetch(`https://localhost:9999/api/Notification/mark-all-read/${userId}`, {
            method: 'PUT',
            credentials: 'include',
            headers: {
                'Content-Type': 'application/json'
            }
        });

        if (response.ok) {
            // Update local state for non-friend notifications only
            notificationState.notifications.forEach(n => {
                if (n.type !== 'Friend') {
                    n.isRead = true;
                }
            });

            // Recalculate unread count (only friend requests should remain unread)
            notificationState.unreadCount = notificationState.notifications.filter(n => !n.isRead).length;
            updateNotificationBadge();
            updateNotificationUI(); // Remove unread styling
        }
    } catch (error) {
        console.error('Error marking all notifications as read:', error);
    }
}

/**
 * Mark all notifications as read (including friend requests)
 */
async function markAllNotificationsAsRead() {
    try {
        const userId = getCurrentUserId();
        if (!userId || notificationState.unreadCount === 0) return;

        const response = await fetch(`https://localhost:9999/api/Notification/mark-all-read/${userId}`, {
            method: 'PUT',
            credentials: 'include',
            headers: {
                'Content-Type': 'application/json'
            }
        });

        if (response.ok) {
            // Update local state
            notificationState.notifications.forEach(n => n.isRead = true);
            notificationState.unreadCount = 0;
            updateNotificationBadge();
            updateNotificationUI(); // Remove unread styling
        }
    } catch (error) {
        console.error('Error marking all notifications as read:', error);
    }
}

/**
 * FIXED: Accept friend request function
 * Logic:
 * - senderId (notification.referenceId) = người gửi lời mời
 * - receiverId (notification.userId) = người nhận lời mời (current user)
 */
async function acceptNotificationFriend(senderId, receiverId, btn, notificationId) {
    try {
        btn.disabled = true;
        btn.innerHTML = `<i class="bx bx-loader-alt animate-spin"></i>`;

        // FIXED: Đúng logic API - user1 là người gửi, user2 là người nhận
        const res = await fetch(
            `https://localhost:9999/api/Friend/accept-request?user1=${senderId}&user2=${receiverId}`,
            {
                method: "PUT",
                credentials: "include",
                headers: {"Content-Type": "application/json"},
            }
        );

        if (res.ok) {
            if (typeof showNotification === 'function') {
                showNotification("Accepted friend request successfully!", "success");
            }

            // Xóa notification sau khi accept thành công
            if (notificationId) {
                await deleteNotificationAfterAction(notificationId, btn, "Accepted");
            } else {
                btn.parentElement.innerHTML = `<span class="text-green-600 font-semibold">Accepted</span>`;
            }
        } else {
            // Nếu API thất bại, vẫn xóa notification (có thể đã hết hạn)
            await handleFailedFriendRequest(notificationId, btn, "Friend request is not valid or has expired.");
        }
    } catch (error) {
        console.error("Error accepting friend request:", error);
        btn.disabled = false;
        btn.innerHTML = "Accept";
        alert("Error accepting friend request!");
    }
}

/**
 * FIXED: Decline friend request function
 * Logic:
 * - senderId (notification.referenceId) = người gửi lời mời
 * - receiverId (notification.userId) = người nhận lời mời (current user)
 */
async function declineNotificationFriend(senderId, receiverId, btn, notificationId) {
    try {
        btn.disabled = true;
        btn.innerHTML = `<i class="bx bx-loader-alt animate-spin"></i>`;

        // FIXED: Đúng logic API - xóa friend request giữa sender và receiver
        const res = await fetch(
            `https://localhost:9999/api/Friend/delete-friend?user1=${senderId}&user2=${receiverId}`,
            {
                method: "DELETE",
                credentials: "include",
                headers: {"Content-Type": "application/json"},
            }
        );

        if (res.ok) {
            // Xóa notification sau khi decline thành công
            if (notificationId) {
                await deleteNotificationAfterAction(notificationId, btn, "Declined");
            } else {
                btn.parentElement.innerHTML = `<span class="text-gray-600 font-semibold">Declined</span>`;
            }
        } else {
            // Nếu API thất bại, vẫn xóa notification (có thể đã hết hạn)
            await handleFailedFriendRequest(notificationId, btn, "Friend request is not valid or has expired.");
        }
    } catch (error) {
        console.error("Error declining friend request:", error);
        btn.disabled = false;
        btn.innerHTML = `Từ chối`;
    }
}

/**
 * Helper function: Xóa notification sau khi thực hiện action thành công
 */
async function deleteNotificationAfterAction(notificationId, btn, actionText) {
    try {
        const deleteRes = await fetch(
            `https://localhost:9999/api/Notification/${notificationId}`,
            {
                method: "DELETE",
                credentials: "include",
            }
        );

        if (deleteRes.ok) {
            console.log("Notification deleted successfully");
            updateLocalNotificationState(notificationId);
            removeNotificationFromUI(btn);
        } else {
            console.warn("Failed to delete notification:", deleteRes.status);
            btn.parentElement.innerHTML = `<span class="text-green-600 font-semibold">${actionText}</span>`;
        }
    } catch (deleteError) {
        console.error("Error deleting notification:", deleteError);
        btn.parentElement.innerHTML = `<span class="text-green-600 font-semibold">${actionText}</span>`;
    }
}

/**
 * Helper function: Xử lý khi friend request API thất bại
 */
async function handleFailedFriendRequest(notificationId, btn, errorMessage) {
    try {
        btn.disabled = false;

        // Xóa notification vì có thể đã hết hạn
        const deleteRes = await fetch(
            `https://localhost:9999/api/Notification/${notificationId}`,
            {
                method: "DELETE",
                credentials: "include",
            }
        );

        if (typeof showNotification === 'function') {
            showNotification(errorMessage, "error");
        }

        if (deleteRes.ok) {
            console.log("Expired notification deleted");
            updateLocalNotificationState(notificationId);
            removeNotificationFromUI(btn);
        } else {
            console.warn("Failed to delete notification:", deleteRes.status);
        }
    } catch (deleteError) {
        console.error("Error deleting notification:", deleteError);
    }
}


/**
 * Helper function: Cập nhật state local của notifications
 */
function updateLocalNotificationState(notificationId) {
    if (window.notificationState && window.notificationState.notifications) {
        notificationState.notifications = notificationState.notifications.filter(
            n => n.notificationId !== notificationId
        );
        notificationState.unreadCount = Math.max(0, notificationState.unreadCount - 1);
        updateNotificationBadge();
    }
}

/**
 * Helper function: Xóa notification element khỏi UI
 */
function removeNotificationFromUI(btn) {
    const notificationElement = btn.closest(".flex.flex-col.gap-2");
    if (notificationElement) {
        notificationElement.remove();
    }

    // Kiểm tra nếu không còn notification nào
    if (notificationState.notifications && notificationState.notifications.length === 0) {
        displayEmptyNotifications();
    }
}

/**
 * Update notification badge on bell icon
 */
function updateNotificationBadge() {
    const bellIcon = document.querySelector('.bx-bell');
    if (!bellIcon) return;

    // Find or create badge element
    let badge = bellIcon.parentElement.querySelector('.notification-badge');

    if (notificationState.unreadCount > 0) {
        if (!badge) {
            badge = document.createElement('span');
            badge.className = 'notification-badge absolute -top-1 -right-1 bg-red-500 text-white text-xs rounded-full px-1 min-w-[16px] h-4 flex items-center justify-center';
            bellIcon.parentElement.style.position = 'relative';
            bellIcon.parentElement.appendChild(badge);
        }

        badge.textContent = notificationState.unreadCount > 99 ? '99+' : notificationState.unreadCount.toString();
        badge.style.display = 'flex';
    } else if (badge) {
        badge.style.display = 'none';
    }
}

/**
 * Display empty notifications message
 */
function displayEmptyNotifications() {
    const notificationList = document.getElementById('notification-list');
    if (!notificationList) return;

    notificationList.innerHTML = `
        <div class="flex flex-col items-center justify-center py-8 text-gray-500">
            <div class="text-4xl mb-3">
                <i class="bx bx-bell-off"></i>
            </div>
            <p class="text-sm font-medium">No notifications yet</p>
            <p class="text-xs text-gray-400 mt-1">We'll notify you when something happens</p>
        </div>
    `;
}

/**
 * Display notification error message
 */
function displayNotificationError() {
    const notificationList = document.getElementById('notification-list');
    if (!notificationList) return;

    notificationList.innerHTML = `
        <div class="flex flex-col items-center justify-center py-8 text-red-500">
            <div class="text-4xl mb-3">
                <i class="bx bx-error-circle"></i>
            </div>
            <p class="text-sm font-medium">Failed to load notifications</p>
            <button onclick="loadNotifications()" 
                    class="text-xs text-blue-600 hover:text-blue-800 mt-2 underline">
                Try again
            </button>
        </div>
    `;
}

/**
 * Get current user ID from various sources
 */
function getCurrentUserId() {
    // Try multiple sources for user ID
    const sources = [
        () => window.currentUserId,
        () => document.querySelector('#currentUserID')?.value,
        () => document.querySelector('meta[name="user-id"]')?.getAttribute('content'),
        () => {
            try {
                const token = document.cookie.split(';')
                    .find(row => row.trim().startsWith('AuthToken='));
                if (token) {
                    const jwt = token.split('=')[1];
                    const payload = JSON.parse(atob(jwt.split('.')[1]));
                    return payload.nameid || payload.sub;
                }
            } catch (e) {
                return null;
            }
        }
    ];

    for (const source of sources) {
        try {
            const userId = source();
            if (userId && !isNaN(parseInt(userId))) {
                return parseInt(userId);
            }
        } catch (e) {

        }
    }

    console.warn('Could not determine current user ID');
    return null;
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


// Export functions for global use
window.toggleNotificationPanel = toggleNotificationPanel;
window.loadNotifications = loadNotifications;
window.markAllNotificationsAsRead = markAllNotificationsAsRead;
window.acceptNotificationFriend = acceptNotificationFriend;
window.declineNotificationFriend = declineNotificationFriend;
window.notificationState = notificationState;

console.log('Enhanced Notification system with Friend Requests loaded successfully!');