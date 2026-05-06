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

    async getErrorMessage(response) {
        if (!response) {
            return "Không thể kết nối đến máy chủ.";
        }

        const contentType = response.headers.get("content-type") || "";
        if (contentType.includes("application/json")) {
            try {
                const body = await response.json();
                if (body && body.message) {
                    return body.message;
                }
                return JSON.stringify(body);
            } catch {
                // ignore parse error
            }
        }

        try {
            const text = await response.text();
            if (text) {
                return text;
            }
        } catch {
            // ignore parse error
        }

        return response.statusText || `HTTP ${response.status}`;
    },
};
