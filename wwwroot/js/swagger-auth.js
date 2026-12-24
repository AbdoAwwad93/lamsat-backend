(() => {
    let accessToken = null;
    let refreshToken = null;
    let accessTokenExpiresAt = 0;
    let refreshInProgress = null;
    let apiPrefix = "";

    function parseTokenExpiry(token) {
        try {
            const payload = token.split(".")[1]
                .replace(/-/g, "+")
                .replace(/_/g, "/");
            const paddedPayload = payload.padEnd(Math.ceil(payload.length / 4) * 4, "=");
            return JSON.parse(atob(paddedPayload)).exp * 1000;
        } catch {
            return 0;
        }
    }

    function saveTokens(tokens) {
        if (!tokens ||
            typeof tokens.accessToken !== "string" ||
            typeof tokens.refreshToken !== "string") {
            return false;
        }

        accessToken = tokens.accessToken;
        refreshToken = tokens.refreshToken;
        accessTokenExpiresAt = parseTokenExpiry(accessToken);
        window.ui?.preauthorizeApiKey?.("Bearer", accessToken);
        return true;
    }

    function clearTokens() {
        accessToken = null;
        refreshToken = null;
        accessTokenExpiresAt = 0;
    }

    function getPath(value) {
        try {
            return new URL(value, window.location.href).pathname;
        } catch {
            return "";
        }
    }

    function getResponseBody(response) {
        for (const value of [response.obj, response.data, response.body, response.text]) {
            if (value && typeof value === "object") {
                return value;
            }

            if (typeof value === "string") {
                try {
                    return JSON.parse(value);
                } catch {
                    continue;
                }
            }
        }

        return null;
    }

    async function refreshAccessToken() {
        if (!refreshToken) {
            return null;
        }
        if (refreshInProgress) {
            return refreshInProgress;
        }

        refreshInProgress = (async () => {
            const response = await fetch(`${apiPrefix}/api/admin/auth/refresh`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ refreshToken })
            });
            if (!response.ok) {
                throw new Error(`Refresh failed with HTTP ${response.status}.`);
            }

            const tokens = await response.json();
            if (!saveTokens(tokens)) {
                throw new Error("Refresh response did not contain new tokens.");
            }

            return accessToken;
        })()
            .catch(error => {
                clearTokens();
                console.warn("Swagger UI token refresh failed; log in again.", error);
                return null;
            })
            .finally(() => {
                refreshInProgress = null;
            });

        return refreshInProgress;
    }

    async function requestInterceptor(request) {
        const path = getPath(request.url);
        const adminPath = path.indexOf("/api/admin/");
        if (adminPath < 0 || /\/api\/admin\/auth\/(login|refresh|logout)$/.test(path)) {
            return request;
        }

        apiPrefix = path.slice(0, adminPath);
        if (refreshToken && accessTokenExpiresAt <= Date.now() + 60_000) {
            await refreshAccessToken();
        }

        if (accessToken) {
            request.headers = request.headers || {};
            request.headers.Authorization = `Bearer ${accessToken}`;
        }
        return request;
    }

    function responseInterceptor(response) {
        const path = getPath(response.url || response.request?.url || "");
        const authMatch = path.match(/^(.*)\/api\/admin\/auth\/(login|refresh|logout)$/);
        if (!authMatch) {
            return response;
        }

        apiPrefix = authMatch[1];
        const action = authMatch[2];
        if (action === "logout" && response.status >= 200 && response.status < 300) {
            clearTokens();
            return response;
        }

        if (action === "login" || action === "refresh") {
            if (response.status >= 200 && response.status < 300) {
                if (!saveTokens(getResponseBody(response))) {
                    clearTokens();
                }
            } else {
                clearTokens();
            }
        }

        return response;
    }

    window.LamsatSwaggerAuth = { requestInterceptor, responseInterceptor };
})();
