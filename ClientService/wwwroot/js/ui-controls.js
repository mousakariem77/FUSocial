//Mở đóng dropdown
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
            const modal = document.getElementById(targetId);
            modal.classList.remove("hidden");

            // Duyệt toàn bộ data-* attribute có đuôi -id
            for (const attr of this.attributes) {
                if (attr.name.startsWith('data-') && attr.name.endsWith('-id')) {
                    const entity = attr.name.replace('data-', '').replace('-id', ''); // ví dụ: major
                    const inputId = `${entity}IdDelete`; // ví dụ: majorIdDelete
                    const input = modal.querySelector(`#${inputId}`);
                    if (input) {
                        input.value = attr.value;
                        console.log(`Gán ${inputId}:`, attr.value);
                    }
                }
            }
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


    const btn = document.getElementById("backToTopBtn");

    if (!btn) {
        return;
    }

    console.log("✅ Back to Top script is running");

    // Khi scroll xuống một chút là hiện
    window.addEventListener('scroll', function () {
        console.log("📦 Scrolled:", window.scrollY);
        if (window.scrollY > 30) {
            btn.classList.remove("hidden");
            console.log("🔼 Show button");
        } else {
            btn.classList.add("hidden");
            console.log("🔽 Hide button");
        }
    });

    // Khi bấm: scroll to top
    btn.addEventListener("click", function () {
        console.log("🚀 Back to Top clicked");
        window.scrollTo({top: 0, behavior: 'smooth'});
    });
});

//Cập nhật hình chọn từ file
document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('input[type="file"][data-upload-target]').forEach(input => {
        input.addEventListener('change', event => {
            const targetId = input.getAttribute('data-upload-target');
            const preview = document.getElementById(targetId);
            const file = event.target.files[0];

            if (file && preview) {
                LoadingSpinner.show();

                const reader = new FileReader();
                reader.onload = e => {
                    preview.src = e.target.result;
                    preview.classList.remove('hidden');

                    // Nếu có placeholder thì ẩn nó, còn không thì thôi
                    const placeholderId = targetId.replace('preview', 'placeholder');
                    const placeholder = document.getElementById(placeholderId);
                    if (placeholder) {
                        placeholder.classList.add('hidden');
                    }

                    // Fade-in nếu bạn có dùng
                    preview.classList.add('opacity-100');

                    LoadingSpinner.hide();
                };

                reader.readAsDataURL(file);
            }
        });
    });
});


// Loading spinner
const LoadingSpinner = (function () {
    let spinnerElem = null;
    let showTimeout = null;
    let isVisible = false;
    let minVisibleDuration = 200; // thời gian tối thiểu spinner hiện ra (ms)
    let visibleStartTime = 0;

    function init() {
        spinnerElem = document.getElementById('global-loading-spinner');
        if (!spinnerElem) {
            spinnerElem = document.createElement('div');
            spinnerElem.id = 'global-loading-spinner';

            // Full-screen overlay
            Object.assign(spinnerElem.style, {
                position: 'fixed',
                top: '0',
                left: '0',
                width: '100vw',
                height: '100vh',
                backgroundColor: 'rgba(255, 255, 255, 0.6)',
                display: 'none',
                zIndex: '9999',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
            });

            spinnerElem.innerHTML = `<div class="spinner"></div>`;
            document.body.appendChild(spinnerElem);
        }
    }

    function show(delay = 300) {
        if (!spinnerElem) init();

        clearTimeout(showTimeout); // tránh gọi show nhiều lần

        showTimeout = setTimeout(() => {
            spinnerElem.style.display = 'flex';
            isVisible = true;
            visibleStartTime = Date.now();
        }, delay);
    }

    function hide() {
        if (!spinnerElem) init();

        clearTimeout(showTimeout);

        const timeVisible = Date.now() - visibleStartTime;
        const remainingTime = minVisibleDuration - timeVisible;
        console.log('⌛ Spinner visible for', timeVisible, 'ms');

        if (isVisible) {
            if (remainingTime > 0) {
                setTimeout(() => {
                    console.log('⛔ Spinner auto-hide after wait');
                    spinnerElem.style.display = 'none';
                    isVisible = false;
                }, remainingTime);
            } else {
                console.log('✅ Spinner hide immediately');
                spinnerElem.style.display = 'none';
                isVisible = false;
            }
        } else {
            // 🔥 Trường hợp hiếm: chưa kịp show thì đã gọi hide → vẫn ẩn
            console.log('⚠️ Spinner hide before visible');
            spinnerElem.style.display = 'none';
            isVisible = false;
        }
    }


    return {
        show,
        hide,
    };
})();

