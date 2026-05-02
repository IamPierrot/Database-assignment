// Thư mục: wwwroot/js/api-client.js
const API_BASE_URL = "http://localhost:5133";

const apiClient = {
    async fetch(endpoint, options = {}) {
        const token = localStorage.getItem("jwt_token"); //

        const headers = {
            "Content-Type": "application/json",
            Authorization: token ? `Bearer ${token}` : "", //
            ...options.headers,
        };

        const response = await fetch(`${API_BASE_URL}${endpoint}`, {
            ...options,
            headers,
        });

        // Nếu Token hết hạn (401), đá về trang Login
        if (response.status === 401) {
            fetch("/auth/logout", { method: "POST" }).catch(() => {});
            localStorage.clear();
            // Prevent redirect loop by checking if already on login page
            if (
                window.location.pathname !== "/App/Login" &&
                window.location.pathname !== "/App/Register" &&
                window.location.pathname !== "/"
            ) {
                window.location.href = "/App/Login";
            }
            return null;
        }
        return response;
    },
};
