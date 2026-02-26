function setToken(token) { localStorage.setItem("jwt", token); }
function getToken() { return localStorage.getItem("jwt"); }
function clearToken() { localStorage.removeItem("jwt"); }

async function apiLogin() {
    const userName = document.getElementById("apiUser").value.trim();
    const password = document.getElementById("apiPass").value.trim();

    const res = await fetch("/api/auth/login", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ userName, password })
    });

    const text = await res.text();
    if (!res.ok) {
        document.getElementById("apiResult").textContent = "LOGIN FAIL: " + text;
        return;
    }

    const data = JSON.parse(text);
    setToken(data.accessToken);

    document.getElementById("apiResult").textContent =
        "LOGIN OK ✅\nUser: " + data.userName + "\nRoles: " + data.roles.join(", ");
}

async function apiMe() {
    const token = getToken();
    if (!token) {
        document.getElementById("apiResult").textContent = "Chưa có token. Hãy Login API trước.";
        return;
    }

    const res = await fetch("/api/auth/me", {
        method: "GET",
        headers: { "Authorization": `Bearer ${token}` }
    });

    const text = await res.text();

    if (res.status === 401) {
        clearToken();
        document.getElementById("apiResult").textContent =
            "Token hết hạn / không hợp lệ (401). Đã xóa token, hãy login lại.";
        return;
    }

    if (!res.ok) {
        document.getElementById("apiResult").textContent = "ME FAIL: " + text;
        return;
    }

    document.getElementById("apiResult").textContent = "ME OK ✅\n" + text;
}

async function apiCall(path) {
    const token = getToken();
    const headers = token ? { "Authorization": `Bearer ${token}` } : {};

    const res = await fetch(path, { headers });
    const text = await res.text();

    document.getElementById("apiResult").textContent =
        `CALL ${path}\nStatus: ${res.status}\nBody: ${text}`;
}

// Test các role endpoints (api/test/*)
function apiAdminTest() { return apiCall("/api/test/admin"); }
function apiHrTest() { return apiCall("/api/test/hr"); }
function apiCbTest() { return apiCall("/api/test/cb"); }
function apiQdTest() { return apiCall("/api/test/qd"); }
function apiNvTest() { return apiCall("/api/test/nv"); }

function apiLogout() {
    clearToken();
    document.getElementById("apiResult").textContent = "Đã xóa token (logout API).";
}
