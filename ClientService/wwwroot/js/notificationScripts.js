function showSuccessModal(options = {}) {
    const modal = document.getElementById('notification-modal-success');
    const message = document.getElementById('notification-message-success');
    const okButton = document.getElementById('ok-success-btn');

    if (modal) {
        if (message && options.message) message.textContent = options.message;
        if (okButton && options.redirectUrl) {
            okButton.setAttribute('data-redirect', options.redirectUrl);
        }

        modal.classList.remove('hidden');
    }
}

function showFailureModal(options = {}) {
    const modal = document.getElementById('notification-modal-failure');
    const message = document.getElementById('notification-message-failure');

    if (modal) {
        if (message && options.message) message.textContent = options.message;

        modal.classList.remove('hidden');
    }
}

function closeModal(modalId) {
    const modal = document.getElementById(modalId);
    if (modal) {
        modal.classList.add('hidden');
    }
}


const okSuccess = document.getElementById('ok-success-btn');
if (okSuccess) {
    okSuccess.addEventListener('click', function () {
        const modal = document.getElementById('notification-modal-success');
        if (modal) modal.classList.add('hidden');

        const redirectUrl = okSuccess.getAttribute('data-redirect');
        if (redirectUrl) {
            window.location.href = redirectUrl;
        }
    });
}

// Nút Try Again cho failure ➜ chỉ đóng
document.getElementById('ok-failure-btn')?.addEventListener('click', function () {
    closeModal('notification-modal-failure');
});

// Đóng khi click nền mờ
document.getElementById('notification-modal-success')?.addEventListener('click', function (e) {
    if (e.target === this) closeModal('notification-modal-success');
});
document.getElementById('notification-modal-failure')?.addEventListener('click', function (e) {
    if (e.target === this) closeModal('notification-modal-failure');
});

// Đóng bằng ESC key
document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') {
        closeModal('notification-modal-success');
        closeModal('notification-modal-failure');
    }
});