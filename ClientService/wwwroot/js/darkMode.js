document.addEventListener('DOMContentLoaded', function () {
    const htmlElement = document.documentElement;
    const toggleButton = document.getElementById('toggle-dark-mode');

    // Kiểm tra và áp dụng chế độ từ localStorage
    function applyTheme() {
        const darkMode = localStorage.getItem('darkMode');

        if (darkMode === 'dark') {
            htmlElement.classList.add('dark');
        } else {
            htmlElement.classList.remove('dark');
        }
    }

    // Gọi khi trang tải lần đầu
    applyTheme();

    // Xử lý sự kiện khi bấm nút toggle
    toggleButton.addEventListener('click', function () {
        if (htmlElement.classList.contains('dark')) {
            htmlElement.classList.remove('dark');
            localStorage.setItem('darkMode', 'light');
        } else {
            htmlElement.classList.add('dark');
            localStorage.setItem('darkMode', 'dark');
        }
    });
});