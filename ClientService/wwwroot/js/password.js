function setupPasswordStrength(passwordId, barId, textId) {
    const passwordInput = document.getElementById(passwordId);
    const strengthBar = document.getElementById(barId);
    const strengthText = document.getElementById(textId);

    if (!passwordInput || !strengthBar || !strengthText) return;

    passwordInput.addEventListener('input', () => {
        const password = passwordInput.value;
        let strength = 0;
        let strengthMessage = '';

        if (password.length < 4) {
            strength = 1;
            strengthMessage = 'Weak';
        } else if (password.length >= 12) {
            strength = 3;
            strengthMessage = 'Strong';
        } else {
            strength = 2;
            strengthMessage = 'Medium';
        }

        const strengthPercent = (strength / 3) * 100;
        strengthBar.style.width = `${strengthPercent}%`;

        const color = strength === 1 ? 'red' : (strength === 2 ? 'yellow' : 'green');
        strengthBar.style.backgroundColor = color;

        strengthText.textContent = strengthMessage;
        strengthText.style.color = color;
    });
}


//Ẩn hiện mật khẩu
function togglePasswordVisibility(inputId, eyeIconId) {
    const passwordInput = document.getElementById(inputId);
    const passwordEyeIcon = document.getElementById(eyeIconId);

    if (passwordInput.type === 'password') {
        passwordInput.type = 'text';
        passwordEyeIcon.classList.remove('bx-hide');
        passwordEyeIcon.classList.add('bx-show');
    } else {
        passwordInput.type = 'password';
        passwordEyeIcon.classList.remove('bx-show');
        passwordEyeIcon.classList.add('bx-hide');
    }
}