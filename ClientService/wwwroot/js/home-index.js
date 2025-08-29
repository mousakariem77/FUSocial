//Mở đóng Dropdown của tùy chọn trên từng bài Post
let currentOpenDropdown = null;

function toggleDropdown(button) {
    const dropdown = button.nextElementSibling;

    // Đóng dropdown hiện tại nếu nó khác với dropdown mới
    if (currentOpenDropdown && currentOpenDropdown !== dropdown) {
        currentOpenDropdown.classList.add('hidden');
    }

    // Mở/Đóng dropdown mới
    dropdown.classList.toggle('hidden');

    // Cập nhật trạng thái dropdown hiện tại
    currentOpenDropdown = dropdown.classList.contains('hidden') ? null : dropdown;
}

// Đóng dropdown khi bấm bên ngoài
document.addEventListener('click', (event) => {
    if (
        currentOpenDropdown &&
        !event.target.closest('.relative') // Kiểm tra nếu bấm ra ngoài container dropdown
    ) {
        currentOpenDropdown.classList.add('hidden');
        currentOpenDropdown = null;
    }
});

//Mở đóng dùng chung tất cả Modal
document.addEventListener("DOMContentLoaded", function () {
    // Mở modal khi bấm nút
    document.querySelectorAll(".open-modal").forEach(button => {
        button.addEventListener("click", function () {
            const targetId = this.getAttribute("data-target");
            document.getElementById(targetId).classList.remove("hidden");
        });
    });

    // Đóng modal khi bấm nút X hoặc Cancel
    document.querySelectorAll(".close-modal").forEach(button => {
        button.addEventListener("click", function () {
            this.closest(".modal").classList.add("hidden");
        });
    });

    // Đóng modal khi click bên ngoài nội dung
    document.querySelectorAll(".modal").forEach(modal => {
        modal.addEventListener("click", function (e) {
            if (e.target === this) {
                this.classList.add("hidden");
            }
        });
    });
});
