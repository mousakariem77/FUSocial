document.addEventListener("DOMContentLoaded", () => {
    console.log("✅ Holiday script loaded");

    const holidays = [
        {
            date: "01-01",
            title: "New Year's Day 🎆",
            message: "Happy New Year! Wishing you a year full of success and happiness!",
            iconLeft: "🎉",
            iconRight: "🎆"
        },
        {
            date: "14-02",
            title: "Valentine's Day 💖",
            message: "Spread the love today! 💕 Happy Valentine’s Day!",
            iconLeft: "💘",
            iconRight: "💝"
        },
        {
            date: "08-03",
            title: "International Women's Day 🌸",
            message: "Celebrating all the amazing women around the world. Happy Women's Day!",
            iconLeft: "🌺",
            iconRight: "🌼"
        },
        {
            date: "30-04",
            title: "Reunification Day 🇻🇳",
            message: "Commemorating Vietnam's reunification and the end of the war on April 30th!",
            iconLeft: "🇻🇳",
            iconRight: "🎊"
        },
        {
            date: "01-05",
            title: "International Workers' Day ⚒️",
            message: "Happy International Labor Day! Take a break and enjoy your well-deserved rest!",
            iconLeft: "💼",
            iconRight: "🛠️"
        },
        {
            date: "01-06",
            title: "International Children's Day 🎈",
            message: "Happy Children's Day! Wishing joy and love to all the kids around the world!",
            iconLeft: "🎁",
            iconRight: "🧸"
        },
        {
            date: "02-09",
            title: "Vietnam National Day 🇻🇳",
            message: "Celebrating Vietnam's National Day! 🇻🇳",
            iconLeft: "🎉",
            iconRight: "🇻🇳"
        },
        {
            date: "20-10",
            title: "Vietnamese Women's Day 🌹",
            message: "Honoring all the amazing Vietnamese women today!",
            iconLeft: "🌸",
            iconRight: "💐"
        },
        {
            date: "20-11",
            title: "Vietnamese Teachers' Day 🍎",
            message: "A day to show gratitude to teachers — the silent mentors shaping our future!",
            iconLeft: "📚",
            iconRight: "👩‍🏫"
        },
        {
            date: "24-12",
            title: "Christmas Eve 🎄",
            message: "Merry Christmas Eve! ❄️ May your night be cozy, bright, and joyful!",
            iconLeft: "❄️",
            iconRight: "🎁"
        },
        {
            date: "16-07",
            title: "Christmas Day 🎅",
            message: "Wishing you peace, love, and joy this Christmas season!",
            iconLeft: "🎄",
            iconRight: "🎉"
        }
    ];


    const today = new Date();
    const day = String(today.getDate()).padStart(2, '0');
    const month = String(today.getMonth() + 1).padStart(2, '0');
    const todayStr = `${day}-${month}`;

    console.log("👉 Hôm nay:", todayStr);
    console.log("📅 Holidays available:", holidays.map(h => h.date));

    const holiday = holidays.find(h => h.date === todayStr);

    if (holiday) {
        console.log("🎉 Holiday found:", holiday.title);
        document.getElementById("holidayTitle").textContent = holiday.title;
        document.getElementById("holidayMessage").textContent = holiday.message;
        document.getElementById("iconLeft").textContent = holiday.iconLeft;
        document.getElementById("iconRight").textContent = holiday.iconRight;

        document.getElementById("holidayCard").classList.remove("hidden");
    } else {
        console.warn("❌ No holiday today.");
    }


    // WEATHER
    const weatherIcon = document.getElementById('weather-icon');
    const weatherTemp = document.getElementById('weather-temp');
    const weatherDesc = document.getElementById('weather-desc');
    const weatherWind = document.getElementById('weather-wind');
    const locationTitle = document.querySelector("h2");

    const weatherMap = {
        0: {desc: "Clear sky", icon: "☀️"},
        1: {desc: "Mainly clear", icon: "🌤️"},
        2: {desc: "Partly cloudy", icon: "⛅"},
        3: {desc: "Overcast", icon: "☁️"},
        45: {desc: "Fog", icon: "🌫️"},
        48: {desc: "Depositing rime fog", icon: "🌁"},
        51: {desc: "Light drizzle", icon: "🌦️"},
        53: {desc: "Moderate drizzle", icon: "🌧️"},
        55: {desc: "Dense drizzle", icon: "🌧️"},
        61: {desc: "Slight rain", icon: "🌦️"},
        63: {desc: "Moderate rain", icon: "🌧️"},
        65: {desc: "Heavy rain", icon: "⛈️"},
        80: {desc: "Light rain showers", icon: "🌦️"},
        81: {desc: "Rain showers", icon: "🌧️"},
        82: {desc: "Heavy rain showers", icon: "⛈️"}
    };

    function fetchWeather(lat, lon, locationName = "your location") {
        const url = `https://api.open-meteo.com/v1/forecast?latitude=${lat}&longitude=${lon}&current_weather=true&timezone=auto`;

        fetch(url)
            .then(res => res.json())
            .then(data => {
                const weather = data.current_weather;
                const code = weather.weathercode;
                const info = weatherMap[code] || {desc: "Unknown", icon: "❓"};

                weatherIcon.textContent = info.icon;
                weatherTemp.textContent = `Temperature: ${weather.temperature}°C`;
                weatherDesc.textContent = `Condition: ${info.desc} (${code})`;
                weatherWind.textContent = `Wind: ${weather.windspeed} km/h`;

                // Only show the location name, no prefix
                locationTitle.textContent = locationName;
            })
            .catch(error => {
                console.error("❌ Unable to load weather data:", error);
                weatherIcon.textContent = "⚠️";
                weatherTemp.textContent = "Unable to load data";
                weatherDesc.textContent = "";
                weatherWind.textContent = "";
                locationTitle.textContent = `Unable to load weather data`;
            });
    }

    function fetchLocationName(lat, lon) {
        const geoURL = `https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=${lat}&lon=${lon}&accept-language=en`;

        return fetch(geoURL)
            .then(res => res.json())
            .then(data => {
                const address = data.address;
                // Lấy ra các trường tiếng Anh (ở địa chỉ trả về có thể vẫn dùng trường city, town, ...)
                return (
                    address.city ||
                    address.town ||
                    address.village ||
                    address.state ||
                    address.county ||
                    "your location"
                );
            })
            .catch(err => {
                console.warn("⚠️ Unable to determine location name:", err);
                return "your location";
            });
    }

    if (navigator.geolocation) {
        navigator.geolocation.getCurrentPosition(
            async (position) => {
                const lat = position.coords.latitude;
                const lon = position.coords.longitude;
                const placeName = await fetchLocationName(lat, lon);
                fetchWeather(lat, lon, placeName);
            },
            (error) => {
                console.warn("⚠️ Cannot access location, using default location.");
                fetchWeather(10.24, 106.38, "Ben Tre (default)");
            }
        );
    } else {
        console.warn("⚠️ Geolocation not supported.");
        fetchWeather(10.24, 106.38, "Ben Tre (default)");
    }

});