// documentReportScript.js - Version using indexUser notifications
document.addEventListener('DOMContentLoaded', function () {
    initializeDocumentReportSystem();
});

function initializeDocumentReportSystem() {
    console.log('Initializing document report system...');

    if (!checkRequiredElements()) {
        console.error('Cannot initialize document report system - missing required elements');
        return;
    }

    initializeReportModal();
    initializeFormValidation();
    initializeSubmitButton();
    initializeCloseModal();

    console.log('Document report system initialized successfully');
}

function initializeReportModal() {
    document.querySelectorAll('.report-btn').forEach(button => {
        button.addEventListener('click', function () {
            const documentId = this.getAttribute('data-document-id');
            const documentTitle = this.getAttribute('data-document-title');
            const documentAuthor = this.getAttribute('data-document-author');

            if (documentId) {
                openReportDocumentModal(documentId, documentTitle, documentAuthor);
            }
        });
    });

    console.log('Report modal initialized');
}

function initializeFormValidation() {
    const descriptionField = document.getElementById('reportDocumentDescription');
    const charCountElement = document.getElementById('charCount');
    const errorElement = document.getElementById('reportDocumentDescriptionError');

    if (descriptionField) {
        descriptionField.addEventListener('input', function () {
            const count = this.value.length;
            if (charCountElement) {
                charCountElement.textContent = count + '/500';
            }

            if (count >= 10 && errorElement) {
                errorElement.classList.add('hidden');
            }

            if (count > 500) {
                this.value = this.value.substring(0, 500);
                if (charCountElement) {
                    charCountElement.textContent = '500/500';
                }
            }
        });

        descriptionField.addEventListener('blur', function () {
            validateDescription();
        });
    }

    console.log('Form validation initialized');
}

function validateDescription() {
    const descriptionField = document.getElementById('reportDocumentDescription');
    const errorElement = document.getElementById('reportDocumentDescriptionError');

    if (!descriptionField || !errorElement) return false;

    const description = descriptionField.value.trim();

    if (description.length < 10) {
        errorElement.classList.remove('hidden');
        errorElement.textContent = 'Please enter a reason with at least 10 characters.';
        descriptionField.focus();
        return false;
    }

    errorElement.classList.add('hidden');
    return true;
}

function initializeSubmitButton() {
    const submitButton = document.getElementById('submitDocumentReport');

    if (submitButton) {
        submitButton.addEventListener('click', function () {
            handleDocumentReportSubmission();
        });
        console.log('Submit button initialized');
    } else {
        console.warn('Submit document report button not found');
    }
}

function handleDocumentReportSubmission() {
    console.log('Processing document report submission...');

    const modal = document.getElementById('reportDocumentModal');
    if (!modal) {
        showReportFailureModal({ title: 'Error', message: 'Report form not found' });
        return;
    }

    const documentIdInput = modal.querySelector('#reportDocumentId');
    const descriptionInput = modal.querySelector('#reportDocumentDescription');
    const selectedReason = modal.querySelector('input[name="ReportReason"]:checked');

    if (!documentIdInput) {
        showReportFailureModal({ title: 'Error', message: 'Document ID field is missing' });
        return;
    }

    if (!descriptionInput) {
        showReportFailureModal({ title: 'Error', message: 'Description field is missing' });
        return;
    }

    if (!selectedReason) {
        showReportFailureModal({ title: 'Error', message: 'Please select a report reason' });
        return;
    }

    if (!validateDescription()) {
        return;
    }

    const documentId = documentIdInput.value;
    const description = descriptionInput.value.trim();

    const guidRegex = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
    if (!guidRegex.test(documentId)) {
        showReportFailureModal({ title: 'Error', message: 'Invalid document ID' });
        return;
    }

    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

    const reportData = {
        targetType: 'Document',
        targetId: 0,
        documentId: documentId,
        reason: `${selectedReason.value}: ${description}`,
        groupId: null
    };

    const submitButton = document.getElementById('submitDocumentReport');
    if (!submitButton) return;

    const originalText = submitButton.innerHTML;
    submitButton.innerHTML = '<i class="bx bx-loader-alt animate-spin"></i> Send...';
    submitButton.disabled = true;

    const headers = { 'Content-Type': 'application/json' };
    if (token) headers['RequestVerificationToken'] = token;

    const authToken = getCookie('AuthToken') || localStorage.getItem('authToken');
    if (authToken) headers['Authorization'] = `Bearer ${authToken}`;

    fetch('/Report/SubmitReport', {
        method: 'POST',
        headers: headers,
        body: JSON.stringify(reportData)
    })
        .then(response => {
            if (response.status === 401) throw new Error('You must be logged in to perform this action');
            if (response.status === 400) return response.json().then(data => { throw new Error(data.message || 'Invalid data submitted'); });
            if (response.status === 404) throw new Error('Document not found');
            if (!response.ok) throw new Error(`Server error: ${response.status}`);
            return response.json();
        })
        .then(result => {
            if (result.isSuccess) {
                showReportSuccessModal({
                    title: 'Success',
                    message: result.message || 'The document report has been submitted successfully.'
                });
                closeReportDocumentModal();
                resetReportForm();
            } else {
                showReportFailureModal({
                    title: 'Error',
                    message: result.message || 'Failed to submit the document report.'
                });
            }
        })
        .catch(error => {
            showReportFailureModal({
                title: 'Error',
                message: error.message || 'An error occurred while submitting the report.'
            });
        })
        .finally(() => {   // KHÔNG có dấu ; trước .finally
            if (submitButton) {
                submitButton.innerHTML = originalText;
                submitButton.disabled = false;
            }
        });
}

function getCookie(name) {
    const value = `; ${document.cookie}`;
    const parts = value.split(`; ${name}=`);
    if (parts.length === 2) return parts.pop().split(';').shift();
    return null;
}

function initializeCloseModal() {
    const modal = document.getElementById('reportDocumentModal');
    if (!modal) return;

    // Event delegation cho tất cả nút tắt modal + click ngoài content
    modal.addEventListener('click', function (e) {
        // Nếu click vào nút có class close-modal hoặc click icon trong nút
        if (e.target.closest('.close-modal') || e.target === modal) {
            closeReportDocumentModal();
        }
    });

    // ESC key
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && !modal.classList.contains('hidden')) {
            closeReportDocumentModal();
        }
    });
}



function closeReportDocumentModal() {
    const modal = document.getElementById('reportDocumentModal');
    if (modal) {
        modal.classList.add('hidden');
        document.body.style.overflow = 'auto';
    }
}

function openReportDocumentModal(documentId, documentTitle, documentAuthor) {
    console.log('Opening report modal for document:', documentId, documentTitle, documentAuthor);

    if (!documentId) {
        showReportFailureModal({ title: 'Error', message: 'Could not identify the document to report' });
        return;
    }

    const modal = document.getElementById('reportDocumentModal');
    if (!modal) {
        showReportFailureModal({ title: 'Error', message: 'Report form not found' });
        return;
    }

    const documentIdField = document.getElementById('reportDocumentId');
    const documentTitleField = document.getElementById('documentTitle');
    const documentAuthorField = document.getElementById('documentAuthor');

    if (!documentIdField) {
        showReportFailureModal({ title: 'Error', message: 'Report form is incomplete (missing document ID field)' });
        return;
    }

    documentIdField.value = documentId;
    if (documentTitleField) documentTitleField.textContent = documentTitle || 'Untitled document';
    if (documentAuthorField) documentAuthorField.textContent = 'Date: ' + (documentAuthor || 'Unknown');

    resetReportForm();

    modal.classList.remove('hidden');
    document.body.style.overflow = 'hidden';

    const firstRadio = modal.querySelector('input[name="ReportReason"]');
    if (firstRadio) setTimeout(() => firstRadio.focus(), 100);
}


function resetReportForm() {
    const form = document.getElementById('reportDocumentForm');
    if (form) form.reset();

    const errorElement = document.getElementById('reportDocumentDescriptionError');
    if (errorElement) errorElement.classList.add('hidden');

    const charCountElement = document.getElementById('charCount');
    if (charCountElement) charCountElement.textContent = '0/500';

    const submitButton = document.getElementById('submitDocumentReport');
    if (submitButton) {
        submitButton.innerHTML = '<i class="bx bx-flag"></i> Submit Report';
        submitButton.disabled = false;
    }
}

function checkRequiredElements() {
    const requiredElements = [
        'reportDocumentModal',
        'reportDocumentId',
        'reportDocumentDescription',
        'submitDocumentReport',
        'reportDocumentDescriptionError',
        'charCount'
    ];

    const missingElements = [];

    requiredElements.forEach(id => {
        if (!document.getElementById(id)) {
            missingElements.push(id);
        }
    });

    if (missingElements.length > 0) {
        console.warn('Missing required elements:', missingElements);
        return false;
    }

    return true;
}

function showReportSuccessModal(options = {}) {
    const modal = document.getElementById('notification-modal-success');
    const messageElement = document.getElementById('notification-message-success');
    const titleElement = modal.querySelector('h2');

    if (!modal) {
        console.error('Success notification modal not found');
        return;
    }

    // Cập nhật nội dung
    if (titleElement && options.title) {
        titleElement.textContent = options.title;
    }

    if (messageElement && options.message) {
        messageElement.textContent = options.message;
    }

    // Hiển thị modal
    modal.classList.remove('hidden');

    // Auto close sau 3 giây (optional)
    setTimeout(() => {
        closeSuccessModal();
    }, 3000);
}

// Function để hiển thị modal lỗi
function showReportFailureModal(options = {}) {
    const modal = document.getElementById('notification-modal-failure');
    const messageElement = document.getElementById('notification-message-failure');
    const titleElement = modal.querySelector('h2');

    if (!modal) {
        console.error('Failure notification modal not found');
        return;
    }

    // Cập nhật nội dung
    if (titleElement && options.title) {
        titleElement.textContent = options.title;
    }

    if (messageElement && options.message) {
        messageElement.textContent = options.message;
    }

    // Hiển thị modal
    modal.classList.remove('hidden');
}

// Function đóng modal thành công
function closeSuccessModal() {
    const modal = document.getElementById('notification-modal-success');
    if (modal) {
        modal.classList.add('hidden');
    }
}

// Function đóng modal lỗi
function closeFailureModal() {
    const modal = document.getElementById('notification-modal-failure');
    if (modal) {
        modal.classList.add('hidden');
    }
}

// Initialize modal event listeners
document.addEventListener('DOMContentLoaded', function () {
    // Success modal events
    const successModal = document.getElementById('notification-modal-success');
    const successOkBtn = document.getElementById('ok-success-btn');
    const successCloseBtn = successModal?.querySelector('.close-modal');

    if (successOkBtn) {
        successOkBtn.addEventListener('click', closeSuccessModal);
    }

    if (successCloseBtn) {
        successCloseBtn.addEventListener('click', closeSuccessModal);
    }

    // Click outside to close success modal
    if (successModal) {
        successModal.addEventListener('click', function (e) {
            if (e.target === this) {
                closeSuccessModal();
            }
        });
    }

    // Failure modal events
    const failureModal = document.getElementById('notification-modal-failure');
    const failureOkBtn = document.getElementById('ok-failure-btn');
    const failureCloseBtn = failureModal?.querySelector('.close-modal');

    if (failureOkBtn) {
        failureOkBtn.addEventListener('click', closeFailureModal);
    }

    if (failureCloseBtn) {
        failureCloseBtn.addEventListener('click', closeFailureModal);
    }

    // Click outside to close failure modal
    if (failureModal) {
        failureModal.addEventListener('click', function (e) {
            if (e.target === this) {
                closeFailureModal();
            }
        });
    }

    // ESC key to close modals
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') {
            closeSuccessModal();
            closeFailureModal();
        }
    });
});

// Alternative: Sử dụng Toast notification thay vì modal
function showToastNotification(message, type = 'success') {
    const toastContainer = document.getElementById('reportToast');
    const toastIcon = document.getElementById('toastIcon');
    const toastTitle = document.getElementById('toastTitle');
    const toastMessage = document.getElementById('toastMessage');

    if (!toastContainer) {
        console.error('Toast container not found');
        return;
    }

    // Cập nhật icon và màu sắc
    if (type === 'success') {
        toastIcon.innerHTML = '<i class="bx bx-check text-white"></i>';
        toastIcon.className = 'w-8 h-8 rounded-full flex items-center justify-center bg-green-500';
        toastTitle.textContent = 'Thành công';
    } else {
        toastIcon.innerHTML = '<i class="bx bx-x text-white"></i>';
        toastIcon.className = 'w-8 h-8 rounded-full flex items-center justify-center bg-red-500';
        toastTitle.textContent = 'Lỗi';
    }

    toastMessage.textContent = message;

    // Hiển thị toast
    toastContainer.classList.remove('hidden');

    // Auto hide sau 5 giây
    setTimeout(() => {
        toastContainer.classList.add('hidden');
    }, 5000);
}

window.openReportDocumentModal = openReportDocumentModal;
window.closeReportDocumentModal = closeReportDocumentModal;
window.checkRequiredElements = checkRequiredElements;