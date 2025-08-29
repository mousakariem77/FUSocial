document.addEventListener('DOMContentLoaded', function () {
    initializeDeleteSemester();
});

//Date display format
function formatDateToDDMMYYYY(dateString) {
    if (!dateString) return "No data available";
    const date = new Date(dateString);
    const day = String(date.getDate()).padStart(2, '0');
    const month = String(date.getMonth() + 1).padStart(2, '0'); // tháng tính từ 0
    const year = date.getFullYear();
    return `${day}/${month}/${year}`;
}


//Show Semester details
function showSemesterDetail(semester) {
    console.log("semester nhận được:", semester);

    document.getElementById("semesterIDDetails").value = semester.semesterId ?? "No data available";
    document.getElementById("semesterNameDetails").value = semester.semesterName ?? "No data available";
    document.getElementById("semesterDescriptionDetails").value = semester.description ?? "No data available";
    document.getElementById("createdAtDetails").value = formatDateToDDMMYYYY(semester.createdAt);
    document.getElementById("updatedAtDetails").value = formatDateToDDMMYYYY(semester.updatedAt);
    document.getElementById("createdByDetails").value = semester.createdByName ?? "No data available";
    document.getElementById("updatedByDetails").value = semester.updatedByName ?? "No data available";
    document.getElementById("deletedByDetails").value = semester.deletedByName ?? "No data available";

    document.getElementById("isDeletedDetails").checked = semester.isDeleted ?? false;

    document.getElementById("viewSemesterModal").classList.remove("hidden");
}

//Edit Semester
//Show Semester for EDIT
function showSemesterEdit(semester) {
    console.log("semester nhận được khi edit:", semester);

    document.getElementById("semesterIdEdit").value = semester.semesterId ?? "No data available";
    document.getElementById("semesterNameEdit").value = semester.semesterName ?? "No data available";
    document.getElementById("semesterDescriptionEdit").value = semester.description ?? "No data available";
    document.getElementById("isDeletedEdit").checked = Boolean(semester.isDeleted === true || semester.isDeleted === "true" || semester.isDeleted === 1 || semester.isDeleted === "1");

    document.getElementById("editSemesterModal").classList.remove("hidden");
}

//Delete Semester
//Show Semester for Delete
function showSemesterDelete(semesterId) {
    document.getElementById("semesterIdDelete").value = semesterId;
    document.getElementById("deleteConfirmModal").classList.remove("hidden");
}

function initializeDeleteSemester() {
    const deleteForm = document.getElementById('semesterFormDelete');

    if (!deleteForm) {
        return;
    }

    deleteForm.addEventListener('submit', function (e) {
        e.preventDefault();
        e.stopPropagation();

        console.log('Form submit event triggered for delete');

        const submitButton = this.querySelector('button[type="submit"]');
        const originalText = submitButton.textContent;
        const formData = new FormData(this);

        const semesterId = formData.get('SemesterId');

        // Loading UI
        submitButton.textContent = 'Deleting...';
        submitButton.disabled = true;

        // Send request
        fetch(this.action, {
            method: this.method,
            body: formData,
        })
            .then(async response => {
                const result = await response.json();
                console.log('Delete response:', result);

                if (response.status !== 200 || !result.success) {
                    showNotification(result.message || 'An error occurred while deleting the major.', 'error');
                    return;
                }

                showNotification(result.message, 'success');
                document.getElementById('deleteConfirmModal').classList.add('hidden');

                setTimeout(() => location.reload(), 2000);
            })
            .catch(error => {
                console.error('Error deleting major:', error);
                showNotification('An error occurred while deleting the major. (Exception)', 'error');
            })
            .finally(() => {
                submitButton.textContent = originalText;
                submitButton.disabled = false;
            });
    });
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