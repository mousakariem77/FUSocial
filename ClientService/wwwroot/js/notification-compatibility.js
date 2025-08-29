// /**
//  * FIXED NOTIFICATION COMPATIBILITY - UNIFIED REPORT SYSTEM
//  * Fixed: Tích hợp hoàn toàn với report system để tránh xung đột
//  * Version: 2.3 - Unified Report System Integration
//  */
//
// (function() {
//     'use strict';
//
//     console.log('🚀 Loading Fixed Notification System - Unified Report Integration...');
//
//     // =====================================================
//     // CORE DETECTION AND INITIALIZATION
//     // =====================================================
//
//     function waitForNotificationScripts() {
//         return new Promise((resolve) => {
//             function checkScripts() {
//                 const hasOriginalFunctions = typeof showSuccessModal === 'function' &&
//                     typeof showFailureModal === 'function' &&
//                     typeof closeModal === 'function';
//
//                 const hasModalElements = document.getElementById('notification-modal-success') &&
//                     document.getElementById('notification-modal-failure') &&
//                     document.getElementById('notification-message-success') &&
//                     document.getElementById('notification-message-failure');
//
//                 if (hasOriginalFunctions && hasModalElements) {
//                     console.log('✅ notificationScripts và modal elements đã sẵn sàng');
//                     resolve();
//                 } else {
//                     console.log('⏳ Đang chờ notificationScripts và modal elements...');
//                     setTimeout(checkScripts, 100);
//                 }
//             }
//             checkScripts();
//         });
//     }
//
//     // =====================================================
//     // ENHANCED MODAL FUNCTIONS - TƯƠNG THÍCH 100%
//     // =====================================================
//
//     function enhancedShowSuccessModal(options = {}) {
//         console.log('📢 Enhanced Success Modal:', options);
//
//         const modal = document.getElementById('notification-modal-success');
//         const messageElement = document.getElementById('notification-message-success');
//         const okButton = document.getElementById('ok-success-btn');
//
//         if (!modal || !messageElement) {
//             console.error('❌ Success modal elements not found');
//             alert(typeof options === 'string' ? options : options.message || 'Success!');
//             return false;
//         }
//
//         const message = typeof options === 'string' ? options : (options.message || 'Operation completed successfully!');
//         const redirectUrl = typeof options === 'object' ? options.redirectUrl : null;
//
//         messageElement.textContent = message;
//
//         if (okButton) {
//             const newButton = okButton.cloneNode(true);
//             okButton.parentNode.replaceChild(newButton, okButton);
//
//             newButton.addEventListener('click', function() {
//                 modal.classList.add('hidden');
//                 if (redirectUrl) {
//                     console.log('🔄 Redirecting to:', redirectUrl);
//                     setTimeout(() => {
//                         window.location.href = redirectUrl;
//                     }, 200);
//                 }
//             });
//
//             if (redirectUrl) {
//                 newButton.setAttribute('data-redirect', redirectUrl);
//             }
//         }
//
//         modal.classList.remove('hidden');
//         if (okButton) {
//             setTimeout(() => okButton.focus(), 100);
//         }
//
//         return true;
//     }
//
//     function enhancedShowFailureModal(options = {}) {
//         console.log('📢 Enhanced Failure Modal:', options);
//
//         const modal = document.getElementById('notification-modal-failure');
//         const messageElement = document.getElementById('notification-message-failure');
//         const okButton = document.getElementById('ok-failure-btn');
//
//         if (!modal || !messageElement) {
//             console.error('❌ Failure modal elements not found');
//             alert(typeof options === 'string' ? options : options.message || 'An error occurred');
//             return false;
//         }
//
//         const message = typeof options === 'string' ? options : (options.message || 'An error occurred');
//         messageElement.textContent = message;
//
//         if (okButton) {
//             const newButton = okButton.cloneNode(true);
//             okButton.parentNode.replaceChild(newButton, okButton);
//
//             newButton.addEventListener('click', function() {
//                 modal.classList.add('hidden');
//             });
//         }
//
//         modal.classList.remove('hidden');
//         if (okButton) {
//             setTimeout(() => okButton.focus(), 100);
//         }
//
//         return true;
//     }
//
//     // =====================================================
//     // UNIVERSAL NOTIFICATION FUNCTIONS
//     // =====================================================
//
//     function enhancedShowNotification(message, type = 'info', options = {}) {
//         console.log(`📢 Enhanced Notification [${type.toUpperCase()}]: ${message}`, options);
//
//         type = type.toLowerCase();
//
//         if (message && (message.includes('Report sent successfully') || message.includes('successfully'))) {
//             type = 'success';
//         } else if (message && (message.includes('Failed to send report') || message.includes('Error') || message.includes('error'))) {
//             type = 'error';
//         }
//
//         const modalOptions = typeof message === 'string'
//             ? { message: message, redirectUrl: options.redirectUrl }
//             : message;
//
//         setTimeout(() => {
//             switch (type) {
//                 case 'success':
//                 case 'info':
//                     return enhancedShowSuccessModal(modalOptions);
//                 case 'error':
//                 case 'warning':
//                 case 'danger':
//                     return enhancedShowFailureModal(modalOptions);
//                 default:
//                     return enhancedShowSuccessModal(modalOptions);
//             }
//         }, 100);
//
//         return true;
//     }
//
//     // =====================================================
//     // ✅ UNIFIED REPORT NOTIFICATION SYSTEM
//     // =====================================================
//
//     /**
//      * ✅ FIXED: Unified report notification function - NO MORE CONFLICTS
//      * This is the SINGLE source of truth for all report notifications
//      */
//     function unifiedShowReportNotification(success, message, options = {}) {
//         console.log(`📢 UNIFIED Report Notification [${success ? 'SUCCESS' : 'ERROR'}]: ${message}`);
//
//         // Enhanced message formatting for reports
//         let formattedMessage = message;
//
//         if (success) {
//             // Success messages
//             if (!formattedMessage) {
//                 formattedMessage = 'Report submitted successfully! Thank you for helping keep our community safe.';
//             }
//
//             // Add success emoji if not already present
//             if (!formattedMessage.includes('🛡️') && !formattedMessage.includes('✅') && !formattedMessage.includes('🎉')) {
//                 formattedMessage += ' ✅';
//             }
//
//             // Use success modal
//             return enhancedShowSuccessModal({
//                 message: formattedMessage,
//                 redirectUrl: options.redirectUrl
//             });
//
//         } else {
//             // Error messages
//             if (!formattedMessage) {
//                 formattedMessage = 'Failed to submit report. Please try again later.';
//             }
//
//             // Add error emoji if not already present
//             if (!formattedMessage.includes('⚠️') && !formattedMessage.includes('❌') && !formattedMessage.includes('🚫')) {
//                 formattedMessage = '⚠️ ' + formattedMessage;
//             }
//
//             // Use failure modal
//             return enhancedShowFailureModal({
//                 message: formattedMessage
//             });
//         }
//     }
//
//     // =====================================================
//     // SPECIALIZED NOTIFICATION FUNCTIONS
//     // =====================================================
//
//     function showGroupCreationNotification(success, message, options = {}) {
//         console.log(`📢 Group Creation [${success ? 'SUCCESS' : 'ERROR'}]: ${message}`);
//
//         if (success) {
//             return enhancedShowSuccessModal({
//                 message: message || 'Group created successfully! 🎉',
//                 redirectUrl: options.redirectUrl
//             });
//         } else {
//             return enhancedShowFailureModal({
//                 message: message || 'Failed to create group. Please check your information and try again.'
//             });
//         }
//     }
//
//     // function showGroupJoinNotification(success, message, options = {}) {
//     //     console.log(`📢 Group Join [${success ? 'SUCCESS' : 'ERROR'}]: ${message}`);
//     //
//     //     const type = success ? 'success' : 'error';
//     //     const defaultMessage = success
//     //         ? 'Successfully joined the group! 🎉'
//     //         : 'Failed to join group. Please try again.';
//     //
//     //     return enhancedShowNotification(message || defaultMessage, type, options);
//     // }
//     //
//     // function showGroupLeaveNotification(success, message, options = {}) {
//     //     console.log(`📢 Group Leave [${success ? 'SUCCESS' : 'ERROR'}]: ${message}`);
//     //
//     //     const type = success ? 'success' : 'error';
//     //     const defaultMessage = success
//     //         ? 'Successfully left the group. 👋'
//     //         : 'Failed to leave group. Please try again.';
//     //
//     //     return enhancedShowNotification(message || defaultMessage, type, options);
//     // }
//
//     function showGroupRequestNotification(success, message, options = {}) {
//         console.log(`📢 Group Request [${success ? 'SUCCESS' : 'ERROR'}]: ${message}`);
//
//         const type = success ? 'success' : 'error';
//         const defaultMessage = success
//             ? 'Join request sent successfully! Please wait for admin approval. ⏳'
//             : 'Failed to send join request. Please try again.';
//
//         return enhancedShowNotification(message || defaultMessage, type, options);
//     }
//
//     function showFeedbackNotification(success, message, options = {}) {
//         console.log(`📢 Feedback [${success ? 'SUCCESS' : 'ERROR'}]: ${message}`);
//
//         const type = success ? 'success' : 'error';
//         const defaultMessage = success
//             ? 'Feedback submitted successfully! Thank you. ✅'
//             : 'Failed to submit feedback. Please try again.';
//
//         return enhancedShowNotification(message || defaultMessage, type, options);
//     }
//
//     function showEventNotification(success, message, options = {}) {
//         console.log(`📢 Event [${success ? 'SUCCESS' : 'ERROR'}]: ${message}`);
//
//         const type = success ? 'success' : 'error';
//         return enhancedShowNotification(message, type, options);
//     }
//
//     // =====================================================
//     // ENHANCED ALERT (NO CONFIRM TO AVOID CONFLICTS)
//     // =====================================================
//
//     function enhancedAlert(message) {
//         console.log('📢 Enhanced Alert:', message);
//         return enhancedShowFailureModal({ message: message });
//     }
//
//     // ✅ REMOVED enhancedConfirm to prevent stack overflow
//     // Use native confirm directly to avoid conflicts
//
//     // =====================================================
//     // TEMPDATA AND URL PARAMETER HANDLERS
//     // =====================================================
//
//     function handleServerNotifications() {
//         handleUrlParameters();
//         handleTempDataNotifications();
//     }
//
//     function handleUrlParameters() {
//         const urlParams = new URLSearchParams(window.location.search);
//
//         const success = urlParams.get('success');
//         const error = urlParams.get('error');
//         const info = urlParams.get('info');
//         const warning = urlParams.get('warning');
//
//         if (success) {
//             enhancedShowNotification(decodeURIComponent(success), 'success');
//             removeUrlParameter('success');
//         }
//
//         if (error) {
//             enhancedShowNotification(decodeURIComponent(error), 'error');
//             removeUrlParameter('error');
//         }
//
//         if (info) {
//             enhancedShowNotification(decodeURIComponent(info), 'info');
//             removeUrlParameter('info');
//         }
//
//         if (warning) {
//             enhancedShowNotification(decodeURIComponent(warning), 'warning');
//             removeUrlParameter('warning');
//         }
//     }
//
//     function handleTempDataNotifications() {
//         if (typeof window.tempDataSuccess !== 'undefined' && window.tempDataSuccess) {
//             enhancedShowNotification(window.tempDataSuccessMessage || 'Success!', 'success');
//             window.tempDataSuccess = undefined;
//             window.tempDataSuccessMessage = undefined;
//         }
//
//         if (typeof window.tempDataError !== 'undefined' && window.tempDataError) {
//             enhancedShowNotification(window.tempDataErrorMessage || 'Error occurred!', 'error');
//             window.tempDataError = undefined;
//             window.tempDataErrorMessage = undefined;
//         }
//
//         if (typeof window.tempDataInfo !== 'undefined' && window.tempDataInfo) {
//             enhancedShowNotification(window.tempDataInfoMessage || 'Information!', 'info');
//             window.tempDataInfo = undefined;
//             window.tempDataInfoMessage = undefined;
//         }
//     }
//
//     function removeUrlParameter(param) {
//         const url = new URL(window.location);
//         url.searchParams.delete(param);
//         window.history.replaceState({}, document.title, url.pathname + url.search);
//     }
//
//     // =====================================================
//     // FORM INTEGRATION WITH ENHANCED REPORT SUPPORT
//     // =====================================================
//
//     function setupFormIntegration() {
//         setupCreateGroupForm();
//         setupActionForms();
//         setupLoadingStates();
//         setupEnhancedReportForms();
//     }
//
//     function setupCreateGroupForm() {
//         const createForm = document.getElementById('createGroupForm');
//         if (createForm) {
//             console.log('🔧 Setting up create group form with enhanced notifications');
//
//             createForm.addEventListener('submit', function(e) {
//                 const nameInput = document.getElementById('Name');
//
//                 if (!nameInput || !nameInput.value.trim()) {
//                     e.preventDefault();
//                     enhancedShowNotification('Please enter a group name!', 'error');
//                     if (nameInput) nameInput.focus();
//                     return false;
//                 }
//
//                 const submitBtn = this.querySelector('button[type="submit"]');
//                 if (submitBtn) {
//                     submitBtn.disabled = true;
//                     const originalText = submitBtn.innerHTML;
//                     submitBtn.innerHTML = '<i class="bx bx-loader-alt animate-spin mr-2"></i>Creating Group...';
//
//                     setTimeout(() => {
//                         submitBtn.disabled = false;
//                         submitBtn.innerHTML = originalText;
//                     }, 15000);
//                 }
//             });
//         }
//     }
//
//     function setupActionForms() {
//         document.querySelectorAll('a[href*="JoinGroup"], a[href*="LeaveGroup"], a[href*="CancelRequest"]').forEach(link => {
//             link.addEventListener('click', function(e) {
//                 const action = this.href.includes('LeaveGroup') ? 'leave' :
//                     this.href.includes('CancelRequest') ? 'cancel' : 'join';
//
//                 if (action === 'leave' || action === 'cancel') {
//                     const groupName = this.closest('.group-card')?.querySelector('h5')?.textContent || 'this group';
//                     const confirmMessage = action === 'leave'
//                         ? `Are you sure you want to leave "${groupName}"?`
//                         : `Are you sure you want to cancel your request for "${groupName}"?`;
//
//                     // ✅ Use native confirm directly
//                     if (!confirm(confirmMessage)) {
//                         e.preventDefault();
//                         return;
//                     }
//                 }
//
//                 const originalContent = this.innerHTML;
//                 const loadingText = action === 'join' ? 'Joining...' :
//                     action === 'leave' ? 'Leaving...' : 'Cancelling...';
//
//                 this.innerHTML = `<i class="bx bx-loader-alt animate-spin mr-1"></i>${loadingText}`;
//                 this.classList.add('pointer-events-none');
//             });
//         });
//     }
//
//     function setupLoadingStates() {
//         document.querySelectorAll('form').forEach(form => {
//             if (form.id === 'createGroupForm') return;
//
//             form.addEventListener('submit', function() {
//                 const submitBtn = this.querySelector('button[type="submit"]');
//                 if (submitBtn && !submitBtn.disabled) {
//                     submitBtn.disabled = true;
//                     const originalText = submitBtn.textContent;
//                     const loadingText = submitBtn.dataset.loading || 'Processing...';
//
//                     submitBtn.innerHTML = `<i class="bx bx-loader-alt animate-spin mr-2"></i>${loadingText}`;
//
//                     setTimeout(() => {
//                         submitBtn.disabled = false;
//                         submitBtn.innerHTML = originalText;
//                     }, 15000);
//                 }
//             });
//         });
//     }
//
//     /**
//      * ✅ ENHANCED: Setup report forms with unified notification system
//      */
//     function setupEnhancedReportForms() {
//         console.log('🔧 Setting up enhanced report forms with unified notifications...');
//
//         // Handle all report submit buttons
//         const reportButtons = document.querySelectorAll('#submitReport, #submitCommentReport, #reportUserBtn, #reportGroupBtn');
//
//         reportButtons.forEach(button => {
//             if (button.dataset.enhancedNotificationSetup) return;
//
//             // Add loading state only (notification is handled by report system)
//             button.addEventListener('click', function(e) {
//                 const originalText = this.innerHTML;
//                 const originalDisabled = this.disabled;
//
//                 // Set loading state
//                 this.innerHTML = '<i class="bx bx-loader-alt animate-spin mr-2"></i>Submitting...';
//                 this.disabled = true;
//
//                 // Reset after timeout (failsafe)
//                 setTimeout(() => {
//                     this.innerHTML = originalText;
//                     this.disabled = originalDisabled;
//                 }, 10000);
//             });
//
//             button.dataset.enhancedNotificationSetup = 'true';
//         });
//
//         // ✅ CRITICAL: Setup report form validation with unified notifications
//         setupReportFormValidation();
//
//         console.log('✅ Enhanced report forms setup completed');
//     }
//
//     /**
//      * ✅ NEW: Setup report form validation with unified notifications
//      */
//     function setupReportFormValidation() {
//         // Post report form validation
//         const postReportForm = document.getElementById('reportForm');
//         if (postReportForm) {
//             postReportForm.addEventListener('submit', function(e) {
//                 const reasonField = document.getElementById('reportDescription');
//                 const reason = reasonField?.value?.trim();
//
//                 if (!reason || reason.length < 10) {
//                     e.preventDefault();
//                     unifiedShowReportNotification(false, 'Please enter a reason with at least 10 characters.');
//                     if (reasonField) reasonField.focus();
//                     return false;
//                 }
//             });
//         }
//
//         // Comment report form validation
//         const commentReportForm = document.getElementById('reportCommentForm');
//         if (commentReportForm) {
//             commentReportForm.addEventListener('submit', function(e) {
//                 const reasonField = document.getElementById('reportCommentDescription');
//                 const reason = reasonField?.value?.trim();
//
//                 if (!reason || reason.length < 10) {
//                     e.preventDefault();
//                     unifiedShowReportNotification(false, 'Please enter a reason with at least 10 characters.');
//                     if (reasonField) reasonField.focus();
//                     return false;
//                 }
//             });
//         }
//     }
//
//     // =====================================================
//     // UTILITY AND DEBUG FUNCTIONS
//     // =====================================================
//
//     function autoCloseNotifications(delay = 3000) {
//         setTimeout(() => {
//             ['successNotification', 'errorNotification', 'infoNotification'].forEach(id => {
//                 const el = document.getElementById(id);
//                 if (el) {
//                     el.style.display = 'none';
//                     el.classList.add('hidden');
//                 }
//             });
//
//             document.querySelectorAll('[id^="temp-notification-"]').forEach(el => {
//                 if (el.parentNode) el.remove();
//             });
//         }, delay);
//     }
//
//     function debugNotificationSystem() {
//         console.log('🔍 ENHANCED NOTIFICATION SYSTEM DEBUG:');
//         console.log('🔍 Modal elements status:', {
//             successModal: !!document.getElementById('notification-modal-success'),
//             failureModal: !!document.getElementById('notification-modal-failure'),
//             successMessage: !!document.getElementById('notification-message-success'),
//             failureMessage: !!document.getElementById('notification-message-failure'),
//             successButton: !!document.getElementById('ok-success-btn'),
//             failureButton: !!document.getElementById('ok-failure-btn')
//         });
//
//         console.log('🔍 Available functions:', {
//             showNotification: typeof window.showNotification,
//             showReportNotification: typeof window.showReportNotification,
//             unifiedShowReportNotification: typeof window.unifiedShowReportNotification,
//             showGroupCreationNotification: typeof window.showGroupCreationNotification,
//             showGroupJoinNotification: typeof window.showGroupJoinNotification,
//             showFeedbackNotification: typeof window.showFeedbackNotification,
//             showEventNotification: typeof window.showEventNotification
//         });
//
//         console.log('🔍 Current page:', window.location.pathname);
//         console.log('🔍 URL parameters:', Object.fromEntries(new URLSearchParams(window.location.search)));
//     }
//
//     function testNotificationSystem() {
//         console.log('🧪 Testing notification system...');
//
//         const tests = [
//             { delay: 0, fn: () => enhancedShowNotification('Test success notification', 'success'), desc: 'Success' },
//             { delay: 2000, fn: () => enhancedShowNotification('Test error notification', 'error'), desc: 'Error' },
//             { delay: 4000, fn: () => enhancedShowNotification('Test info notification', 'info'), desc: 'Info' },
//             { delay: 6000, fn: () => enhancedShowNotification('Test warning notification', 'warning'), desc: 'Warning' },
//             { delay: 8000, fn: () => showGroupCreationNotification(true, 'Test group created!'), desc: 'Group Success' },
//             { delay: 10000, fn: () => showGroupCreationNotification(false, 'Test group creation failed!'), desc: 'Group Error' },
//             { delay: 12000, fn: () => unifiedShowReportNotification(true, 'Test report submitted successfully!'), desc: 'Report Success' },
//             { delay: 14000, fn: () => unifiedShowReportNotification(false, 'Test report submission failed!'), desc: 'Report Error' }
//         ];
//
//         tests.forEach(test => {
//             setTimeout(() => {
//                 console.log(`Testing ${test.desc}...`);
//                 test.fn();
//             }, test.delay);
//         });
//     }
//
//     // =====================================================
//     // MAIN INITIALIZATION
//     // =====================================================
//
//     async function initialize() {
//         try {
//             console.log('⏳ Initializing Enhanced Notification System with Unified Report Support...');
//
//             await waitForNotificationScripts();
//
//             // Store original functions for reference (except confirm)
//             window._originalNotificationFunctions = {
//                 showSuccessModal: window.showSuccessModal,
//                 showFailureModal: window.showFailureModal,
//                 closeModal: window.closeModal,
//                 alert: window.alert
//                 // ✅ Removed confirm from here to prevent conflicts
//             };
//
//             // Export enhanced functions to global scope
//             window.showNotification = enhancedShowNotification;
//             window.showSuccessModal = enhancedShowSuccessModal;
//             window.showFailureModal = enhancedShowFailureModal;
//             window.alert = enhancedAlert;
//             // ✅ Do NOT override confirm to prevent stack overflow
//
//             // ✅ CRITICAL: Export unified report notification as THE standard
//             window.showReportNotification = unifiedShowReportNotification;
//             window.unifiedShowReportNotification = unifiedShowReportNotification;
//
//             // Export specialized functions
//             window.showGroupCreationNotification = showGroupCreationNotification;
//             window.showGroupJoinNotification = showGroupJoinNotification;
//             window.showGroupLeaveNotification = showGroupLeaveNotification;
//             window.showGroupRequestNotification = showGroupRequestNotification;
//             window.showFeedbackNotification = showFeedbackNotification;
//             window.showEventNotification = showEventNotification;
//
//             // Export utility functions
//             window.autoCloseNotifications = autoCloseNotifications;
//             window.debugNotificationSystem = debugNotificationSystem;
//             window.testNotificationSystem = testNotificationSystem;
//
//             // Setup integrations
//             setupFormIntegration();
//             handleServerNotifications();
//
//             // Mark as enhanced
//             window.notificationEnhanced = true;
//
//             console.log('✅ Enhanced Notification System with Unified Report Support initialized successfully!');
//             console.log('🎯 Available notification functions:');
//             console.log('  • showNotification(message, type, options) - Universal');
//             console.log('  • showReportNotification(success, message, options) - UNIFIED Reports System ✅');
//             console.log('  • unifiedShowReportNotification(success, message, options) - Alternative name');
//             console.log('  • showGroupCreationNotification(success, message, options) - Groups');
//             console.log('  • showGroupJoinNotification(success, message, options) - Join');
//             console.log('  • showGroupLeaveNotification(success, message, options) - Leave');
//             console.log('  • showFeedbackNotification(success, message, options) - Feedback');
//             console.log('  • showEventNotification(success, message, options) - Events');
//             console.log('  • debugNotificationSystem() - Debug info');
//             console.log('  • testNotificationSystem() - Test all types');
//             console.log('✅ FIXED: Unified report notification system prevents conflicts');
//             console.log('⚠️ Using native confirm() to prevent stack overflow');
//
//         } catch (error) {
//             console.error('❌ Failed to initialize Enhanced Notification System:', error);
//         }
//     }
//
//     // Start initialization
//     if (document.readyState === 'loading') {
//         document.addEventListener('DOMContentLoaded', initialize);
//     } else {
//         initialize();
//     }
//
// })();
//
// // =====================================================
// // IMMEDIATE EXPORTS FOR BACKWARD COMPATIBILITY
// // =====================================================
//
// console.log('📦 Enhanced Notification System - Unified Report Integration');
// console.log('⏳ Waiting for notificationScripts and DOM to be ready...');
// console.log('🔧 This system maintains 100% compatibility with existing notificationScripts');
// console.log('🔧 Use debugNotificationSystem() to check status');
// console.log('🧪 Use testNotificationSystem() to test all notification types');
// console.log('✅ Fixed: Unified report notification system prevents conflicts');
// console.log('✅ Fixed: All report notifications now use single source of truth');
// console.log('⚠️ confirm() uses native browser function to avoid conflicts');