// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Hiển thị slider Events trong Home
const eventSlides = document.getElementById('eventSlides');
const prevButton = document.getElementById('prevButton');
const nextButton = document.getElementById('nextButton');
const indicators = document.querySelectorAll('.indicator');

let currentIndex = 0;
const totalSlides = eventSlides.children.length;

// Cập nhật vị trí slide và chỉ báo
const updateCarousel = () => {
    eventSlides.style.transform = `translateX(-${currentIndex * 100}%)`;
    indicators.forEach((indicator, index) => {
        if (index === currentIndex) {
            indicator.classList.add('bg-blue-500');
            indicator.classList.remove('bg-gray-400');
        } else {
            indicator.classList.remove('bg-blue-500');
            indicator.classList.add('bg-gray-400');
        }
    });
};

// Xử lý khi nhấn nút "Next"
nextButton.addEventListener('click', () => {
    currentIndex = (currentIndex + 1) % totalSlides;
    updateCarousel();
});

// Xử lý khi nhấn nút "Prev"
prevButton.addEventListener('click', () => {
    currentIndex = (currentIndex - 1 + totalSlides) % totalSlides;
    updateCarousel();
});

// Tự động chuyển slide sau 5 giây
setInterval(() => {
    currentIndex = (currentIndex + 1) % totalSlides;
    updateCarousel();
}, 5000); // 5000 ms = 5 giây

// Khởi tạo trạng thái ban đầu
updateCarousel();

//Đếm thời gian còn lại của bài Home
const countdownElement = document.getElementById('countdown');

function updateCountdown() {
    const targetDate = new Date('2024-12-17T23:59:59'); // Set target date
    const currentDate = new Date();
    const timeRemaining = targetDate - currentDate;

    if (timeRemaining <= 0) {
        countdownElement.textContent = "Đã hết hạn";
        return;
    }

    const hours = Math.floor((timeRemaining % (1000 * 60 * 60 * 24)) / (1000 * 60 * 60));
    const minutes = Math.floor((timeRemaining % (1000 * 60 * 60)) / (1000 * 60));
    const seconds = Math.floor((timeRemaining % (1000 * 60)) / 1000);

    countdownElement.textContent = `${padZero(hours)}:${padZero(minutes)}:${padZero(seconds)}`;
}

function padZero(num) {
    return num < 10 ? '0' + num : num;
}

setInterval(updateCountdown, 1000); // Update every second
updateCountdown(); // Initial call


// Đóng tất cả menu ngoại trừ 1 cái được chọn
function closeOtherMenus(exceptId) {
    const menus = document.querySelectorAll('.nav-child');
    menus.forEach(menu => {
        if (menu.id !== exceptId) {
            menu.classList.add('hidden');
            const btn = menu.previousElementSibling;
            if (btn) btn.classList.remove('active');
        }
    });
}

function toggleMenu(menuId) {
    const menu = document.getElementById(menuId);
    const button = menu.previousElementSibling;

    const isActive = button.classList.contains('active');

    if (isActive) {
        // Đang mở → bấm lại để đóng
        menu.classList.add('hidden');
        button.classList.remove('active');
    } else {
        // Đóng tất cả menu khác trước
        closeOtherMenus(menuId);

        // Mở menu hiện tại
        menu.classList.remove('hidden');
        button.classList.add('active');
    }
}


window.addEventListener("DOMContentLoaded", () => {
    const currentPath = window.location.pathname.toLowerCase();

    const navLinks = document.querySelectorAll("aside nav a");
    navLinks.forEach(link => {
        if (link.href.toLowerCase().includes(currentPath)) {
            link.classList.add("bg-blue-900");
        }
    });
});
