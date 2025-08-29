document.addEventListener('DOMContentLoaded', function () {
    updateScanOptions();
    toggleScanMethod()
});

function updateScanOptions() {
    const selectElement = document.getElementById("account-type");
    const isStudent = selectElement.selectedIndex === 0;

    const scanMethodWrapper = document.getElementById("scan-method-wrapper");
    const qrSection = document.getElementById("qr-section");
    const cardSection = document.getElementById("card-section");

    if (isStudent) {
        scanMethodWrapper.classList.remove("hidden");
        document.getElementById("scan-method").value = "qr";
        toggleScanMethod(); // trigger UI
    } else {
        scanMethodWrapper.classList.add("hidden");
        qrSection.classList.add("hidden");
        cardSection.classList.remove("hidden");
    }
}

function toggleScanMethod() {
    const method = document.getElementById("scan-method").value;
    const qrSection = document.getElementById("qr-section");
    const cardSection = document.getElementById("card-section");

    if (method === "qr") {
        qrSection.classList.remove("hidden");
        cardSection.classList.add("hidden");
    } else {
        qrSection.classList.add("hidden");
        cardSection.classList.remove("hidden");
    }
}

// --- Biến toàn cục ---
const scanMethodSelect = document.getElementById('scan-method');
const qrSection = document.getElementById('qr-section');
const cardSection = document.getElementById('card-section');

const inputQR = document.getElementById('student-id-upload');
const previewQR = document.getElementById('student-id-preview');
const placeholderQR = document.getElementById('student-id-placeholder');

const inputCard = document.getElementById('card-upload');
const previewCard = document.getElementById('card-preview');
const placeholderCard = document.getElementById('card-placeholder');

const modal = document.getElementById('cropper-modal');
const cropperImage = document.getElementById('cropper-image');
const cancelBtn = document.getElementById('cropper-cancel');
const confirmBtn = document.getElementById('cropper-confirm');

const studentIdInput = document.getElementById('studentId');

let cropper = null;
let currentInput = null; // Lưu input hiện tại đang crop

// Hàm mở crop modal và tạo cropper
function openCropperModal(file, previewImg, placeholderSpan) {
    const reader = new FileReader();
    reader.onload = function (e) {
        cropperImage.src = e.target.result;
        modal.classList.remove('hidden');

        if (cropper) cropper.destroy();

        cropper = new Cropper(cropperImage, {
            aspectRatio: NaN,
            viewMode: 1,
            autoCropArea: 1,
            movable: true,
            zoomable: true,
            rotatable: false,
            scalable: false,
        });
    };
    reader.readAsDataURL(file);
}

function openCropperModalFromSrc(imageSrc, previewImg, placeholderSpan) {
    cropperImage.src = imageSrc;
    modal.classList.remove('hidden');

    if (cropper) cropper.destroy();

    cropper = new Cropper(cropperImage, {
        aspectRatio: NaN,
        viewMode: 1,
        autoCropArea: 1,
        movable: true,
        zoomable: true,
        rotatable: false,
        scalable: false,
    });
}


// Xử lý khi chọn ảnh QR
inputQR.addEventListener('change', () => {
    const file = inputQR.files[0];
    if (!file) return;
    currentInput = 'qr';
    openCropperModal(file, previewQR, placeholderQR);
});

// Xử lý khi chọn ảnh Card
inputCard.addEventListener('change', () => {
    const file = inputCard.files[0];
    if (!file) return;
    currentInput = 'card';
    openCropperModal(file, previewCard, placeholderCard);
});

// Hủy crop
cancelBtn.addEventListener('click', () => {
    console.log('Cancel clicked, currentInput =', currentInput);
    if (currentInput === 'qr') {
        console.log('Preview QR src:', previewQR.src, 'hidden:', previewQR.classList.contains('hidden'));
    } else if (currentInput === 'card') {
        console.log('Preview Card src:', previewCard.src, 'hidden:', previewCard.classList.contains('hidden'));
    }

    modal.classList.add('hidden');
    if (cropper) {
        cropper.destroy();
        cropper = null;
    }

    if (currentInput === 'qr') {
        if (previewQR.classList.contains('hidden') || !previewQR.src) {
            inputQR.value = '';
            previewQR.src = '';
            previewQR.classList.add('hidden');
            placeholderQR.classList.remove('hidden');
        }
    } else if (currentInput === 'card') {
        if (previewCard.classList.contains('hidden') || !previewCard.src) {
            inputCard.value = '';
            previewCard.src = '';
            previewCard.classList.add('hidden');
            placeholderCard.classList.remove('hidden');
        }
    }
});


// Xác nhận crop
confirmBtn.addEventListener('click', () => {
    if (!cropper) return;
    cropper.getCroppedCanvas().toBlob(async (blob) => {
        modal.classList.add('hidden');

        if (currentInput === 'qr') {
            // Hiển thị preview QR
            const url = URL.createObjectURL(blob);
            previewQR.src = url;
            previewQR.classList.remove('hidden');
            placeholderQR.classList.add('hidden');

            // Cập nhật lại file đã crop cho inputQR
            const fileName = inputQR.files[0]?.name || 'qr-cropped.png';
            const croppedFile = new File([blob], fileName, {type: blob.type});
            const dataTransfer = new DataTransfer();
            dataTransfer.items.add(croppedFile);
            inputQR.files = dataTransfer.files;

            cropper.destroy();
            cropper = null;

            // Quét QR code từ ảnh crop
            await scanQRCode(url);

        } else if (currentInput === 'card') {
            // Hiển thị preview Card
            const url = URL.createObjectURL(blob);
            previewCard.src = url;
            previewCard.classList.remove('hidden');
            placeholderCard.classList.add('hidden');

            // Cập nhật lại file đã crop cho inputCard
            const fileName = inputCard.files[0]?.name || 'card-cropped.png';
            const croppedFile = new File([blob], fileName, {type: blob.type});
            const dataTransfer = new DataTransfer();
            dataTransfer.items.add(croppedFile);
            inputCard.files = dataTransfer.files;

            cropper.destroy();
            cropper = null;

            // Quét OCR (thẻ) từ ảnh crop
            await scanOCR(url);

        }
    }, 'image/png');
});

// Click vào ảnh preview để crop lại
previewQR.addEventListener('click', () => {
    if (!previewQR.src) return;
    currentInput = 'qr';
    openCropperModalFromSrc(previewQR.src, previewQR, placeholderQR);
});

previewCard.addEventListener('click', () => {
    if (!previewCard.src) return;
    currentInput = 'card';
    openCropperModalFromSrc(previewCard.src, previewCard, placeholderCard);
});


// Hàm quét QR code dùng jsQR
async function scanQRCode(imageUrl) {
    LoadingSpinner.show();
    console.log("🔄 LoadingSpinner.show() called");
    return new Promise((resolve) => {
        const img = new Image();

        img.onload = function () {
            try {
                const MAX_SIZE = 800;
                let scale = 1;

                if (img.width > MAX_SIZE || img.height > MAX_SIZE) {
                    scale = Math.min(MAX_SIZE / img.width, MAX_SIZE / img.height);
                }

                const canvas = document.createElement('canvas');
                canvas.width = img.width * scale;
                canvas.height = img.height * scale;

                const ctx = canvas.getContext('2d');
                ctx.drawImage(img, 0, 0, canvas.width, canvas.height);

                const imageData = ctx.getImageData(0, 0, canvas.width, canvas.height);
                const data = imageData.data;

                for (let i = 0; i < data.length; i += 4) {
                    const avg = (data[i] + data[i + 1] + data[i + 2]) / 3;
                    data[i] = data[i + 1] = data[i + 2] = avg;
                }
                ctx.putImageData(imageData, 0, 0);

                const code = jsQR(imageData.data, canvas.width, canvas.height);

                if (code) {
                    console.log("📦 QR Code Data:", code.data);
                    const trimmedData = code.data.trim();
                    const mssvPattern = /^C[A-Z]\d{6}$/i;

                    studentIdInput.value = mssvPattern.test(trimmedData)
                        ? trimmedData
                        : "Student ID not found";
                } else {
                    studentIdInput.value = "No QR code detected!";
                }

            } catch (err) {
                console.error("❌ QR scan error:", err);
                studentIdInput.value = "QR scan failed";
            } finally {
                console.log("📴 Calling LoadingSpinner.hide() 1");
                LoadingSpinner.hide();
                resolve();
            }
        };

        img.onerror = () => {
            console.log("📴 Calling LoadingSpinner.hide() 2");
            LoadingSpinner.hide();
            resolve();
        };

        // Không thêm ?t nếu là blob
        img.src = imageUrl;
    });
}


// Hàm quét OCR dùng Tesseract
async function scanOCR(imageUrl) {
    LoadingSpinner.show();
    try {
        const {data: {text}} = await Tesseract.recognize(imageUrl, 'vie+eng');
        console.log("OCR Result:\n", text);

        // Xử lý text tìm tên sinh viên
        const lines = text.split('\n').map(line => line.trim()).filter(line => line.length > 0);
        let name = "Không rõ";
        for (const line of lines) {
            const upper = line.toUpperCase();

            if (
                /^[A-ZÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚĂĐĨŨƠƯÇÑÝ\s]+$/.test(upper) &&
                !upper.includes("DOB") &&
                !upper.includes("ID") &&
                !upper.includes("COURSE") &&
                !upper.includes("VALID") &&
                !upper.includes("MSSV") &&
                !upper.includes("STUDENT") &&
                upper.split(/\s+/).length >= 2 &&
                upper.length <= 40
            ) {
                const nameCandidate = line.trim();
                const nameMatch = nameCandidate.match(/^([A-ZÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚĂĐĨŨƠƯÇÑÝ]{2,}(?:\s+[A-ZÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚĂĐĨŨƠƯÇÑÝ]{2,}){1,4})/i);
                if (nameMatch) {
                    name = nameMatch[1];
                    break;
                }
            }
        }

        function capitalizeVietnameseName(name) {
            return name
                .toLowerCase()
                .split(' ')
                .map(word => word.charAt(0).toUpperCase() + word.slice(1))
                .join(' ');
        }

        const dobMatch = text.match(/(?:DOB|Ngày sinh)[^\d]*(\d{2}\/\d{2}\/\d{4})/i);
        const idMatch = text.match(/(?:MSSV\s*\/\s*student\s*ID|MSSV|student\s*ID)[^\w]*(CE\d+)/i);
        const courseMatch = text.match(/Course[^\d]*(\d{4}-\d{4})/i);
        const validFromMatch = text.match(/Valid from[^\d]*(\d{2}\/\d{4})|(\d{2}\/\d{4})$/i);
        console.log("OCR Full Text:\n", text);

        // Ví dụ: cập nhật input hoặc UI khác
        document.getElementById("studentId").value = idMatch?.[1] || "Student ID not found";

        // Có thể gán các thông tin khác nếu cần:
        // document.getElementById("name").value = capitalizeVietnameseName(name);
        // document.getElementById("dob").value = dobMatch?.[1] || "Không rõ";
        // document.getElementById("course").value = courseMatch?.[1] || "Không rõ";
        // document.getElementById("validFrom").value = validFromMatch?.[1] || validFromMatch?.[2] || "Không rõ";

    } catch (error) {
        console.error("Lỗi OCR:", error);
        alert("Lỗi khi quét OCR");
    } finally {
        LoadingSpinner.hide();
    }
}