const API_KEY = 'f2da916244d84b84afd35824252507';
const DEFAULT_LOCATION = 'Can Tho';

async function fetchWeather(location = DEFAULT_LOCATION) {
    try {
        const response = await fetch(`https://api.weatherapi.com/v1/current.json?key=${API_KEY}&q=${location}`);
        const data = await response.json();

        if (data.error) throw new Error(data.error.message);

        // Cập nhật UI
        document.getElementById("weather-location").textContent = `${data.location.name}, ${data.location.country}`;
        document.getElementById("weather-icon").innerHTML = `<img src="https:${data.current.condition.icon}" alt="icon" class="w-12 h-12" />`;
        document.getElementById("weather-temp").textContent = `${data.current.temp_c}°C`;
        document.getElementById("weather-desc").textContent = `${data.current.condition.text}`;
        document.getElementById("weather-wind").textContent = `Wind: ${data.current.wind_kph} km/h`;
    } catch (err) {
        document.getElementById("weather-location").textContent = "Can't get weather!";
        document.getElementById("weather-icon").textContent = "⚠️";
        document.getElementById("weather-temp").textContent = "--";
        document.getElementById("weather-desc").textContent = err.message;
        document.getElementById("weather-wind").textContent = "--";
    }
}

fetchWeather();