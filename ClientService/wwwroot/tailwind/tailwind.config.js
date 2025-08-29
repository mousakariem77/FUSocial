/** @type {import('tailwindcss').Config} */
module.exports = {
    darkMode: 'class',
    content: [
        "./src/**/*.{html,js,jsx,ts,tsx}", // Quét tất cả file trong src
        "./components/**/*.{html,js,jsx,ts,tsx}", // Nếu có thư mục components
    ],
    theme: {
        extend: {},
    },
    plugins: [
        require('@tailwindcss/line-clamp'),
    ],

};
