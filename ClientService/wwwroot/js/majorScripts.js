// postScripts.js - Xử lý chức năng cho chuyên ngành

document.addEventListener('DOMContentLoaded', function () {
    initializeDeleteMajor();
});

//VIEW DETAILS MAJOR
function showMajorDetail(major) {
    console.log("major nhận được:", major);

    document.getElementById("majorIDDetails").value = major.majorId ?? "No data available";
    document.getElementById("majorNameDetails").value = major.majorName ?? "No data available";
    document.getElementById("majorDescriptionDetails").value = major.description ?? "No data available";
    document.getElementById("createdAtDetails").value = formatDateToDDMMYYYY(major.createdAt);
    document.getElementById("updatedAtDetails").value = formatDateToDDMMYYYY(major.updatedAt);
    document.getElementById("createdByDetails").value = major.createdByName ?? "No data available";
    document.getElementById("updatedByDetails").value = major.updatedByName ?? "No data available";
    document.getElementById("deletedByDetails").value = major.deletedByName ?? "No data available";
    document.getElementById("isDeletedDetails").checked = major.isDeleted ?? false;

    document.getElementById("viewMajorModal").classList.remove("hidden");
}

//Edit Major
//Show Major for EDIT
function showMajorEdit(major) {
    console.log("major nhận được khi edit:", major);

    document.getElementById("majorIdEdit").value = major.majorId ?? "No data available";
    document.getElementById("majorNameEdit").value = major.majorName ?? "No data available";
    document.getElementById("majorDescriptionEdit").value = major.description ?? "No data available";
    document.getElementById("isDeletedEdit").checked = Boolean(major.isDeleted === true || major.isDeleted === "true" || major.isDeleted === 1 || semester.isDeleted === "1");

    document.getElementById("editMajorModal").classList.remove("hidden");
}


// show Notification
window.addEventListener('DOMContentLoaded', () => {
    const notificationElement = document.getElementById('notificationData');
    if (!notificationElement) return;

    const rawData = notificationElement.dataset.notification;
    if (rawData) {
        try {
            const data = JSON.parse(rawData);
            if (data?.message && data?.type) {
                showNotification(data.message, data.type);
            }
        } catch (e) {
            console.error('Invalid notification data:', e);
        }
    }
});


// Hiển thị thông báo
function showNotification(message, type = 'info') {
    // Tạo phần tử thông báo
    const notification = document.createElement('div');

    // Thiết lập style dựa trên loại thông báo
    const baseClasses = 'fixed bottom-4 right-4 p-3 rounded shadow-lg z-50 transition-all duration-300';

    // SVG icons đẹp
    const icons = {
        success: `<svg class="w-6 h-6 text-white" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M5 13l4 4L19 7" />
                  </svg>`,
        error: `<svg class="w-6 h-6 text-white" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M6 18L18 6M6 6l12 12" />
                </svg>`,
        warning: `<svg class="w-6 h-6 text-black" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M12 9v2m0 4h.01M5.07 19h13.86c.943 0 1.48-1.034.97-1.847l-6.93-11.51c-.47-.779-1.47-.779-1.94 0l-6.93 11.51c-.51.813.027 1.847.97 1.847z" />
                </svg>`,
        info: `<svg class="w-6 h-6 text-white" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M13 16h-1v-4h-1m1-4h.01M12 2a10 10 0 100 20 10 10 0 000-20z" />
               </svg>`
    };

    const typeClasses = {
        'success': 'bg-green-500 text-white',
        'error': 'bg-red-500 text-white',
        'warning': 'bg-yellow-500 text-white',
        'info': 'bg-blue-500 text-white'
    };

    // Nội dung + thanh tiến độ
    notification.innerHTML = `
        <div class="flex items-start gap-3 w-full">
            <div class="shrink-0">${icons[type] || icons.info}</div>
            <div class="flex-1">${message}</div>
        </div>
        <div class="progress-bar absolute bottom-0 left-0 h-1 bg-white/80 rounded-full"></div>
    `;

    notification.className = `${baseClasses} ${typeClasses[type] || typeClasses.info}`;

    // Tránh đè nhau
    const offset = document.querySelectorAll('.custom-notification').length * 80;
    notification.style.bottom = `${20 + offset}px`;

    // Thêm vào body
    document.body.appendChild(notification);

    // Tự động ẩn sau 3 giây
    setTimeout(() => {
        notification.classList.add('opacity-0', 'translate-y-8');

        // Xóa khỏi DOM sau khi animation kết thúc
        setTimeout(() => {
            notification.remove();
        }, 300);
    }, 3000);
}