import axios from "axios";
import { useAuthStore } from "@/store/auth.store";

interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
}

interface RefreshResponse {
  accessToken: string;
  refreshToken: string;
}

// Auto-correct if the VITE_API_URL was configured directly to the domain instead of the API path
let apiURL = import.meta.env.VITE_API_URL || "http://localhost:5230/api";
if (apiURL && !apiURL.endsWith("/api") && !apiURL.endsWith("/api/")) {
  apiURL = apiURL.endsWith("/") ? `${apiURL}api` : `${apiURL}/api`;
}

const apiClient = axios.create({
  baseURL: apiURL,
  headers: {
    "Content-Type": "application/json",
  },
});

// Request Interceptor: Attach JWT Token & Resolve relative path resolution
apiClient.interceptors.request.use(
  (config) => {
    // If the URL starts with a slash and the baseURL has a subpath (like /api),
    // Axios would strip the subpath. We resolve this dynamically:
    if (config.url && config.url.startsWith("/")) {
      config.url = config.url.substring(1);
    }

    if (config.baseURL && !config.baseURL.endsWith("/")) {
      config.baseURL = `${config.baseURL}/`;
    }

    const token = useAuthStore.getState().token;
    if (token && config.headers) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Response Interceptor: Handle 401/403 and API Envelopes
apiClient.interceptors.response.use(
  (response) => {
    // Our backend always wraps success in ApiResponse<T>
    return response.data;
  },
  async (error) => {
    const authStore = useAuthStore.getState();
    const originalRequest = error.config as (typeof error.config & { _retry?: boolean });

    if (
      error.response?.status === 401 &&
      !originalRequest?._retry &&
      !originalRequest?.url?.includes("/auth/refresh") &&
      authStore.token &&
      authStore.refreshToken
    ) {
      originalRequest._retry = true;

      try {
        const refreshResponse = await apiClient.post("/auth/refresh", {
          accessToken: authStore.token,
          refreshToken: authStore.refreshToken,
        }) as ApiResponse<RefreshResponse>;
        const tokenData = refreshResponse.data;

        authStore.setAuth(tokenData.accessToken, tokenData.refreshToken, authStore.user!);
        originalRequest.headers.Authorization = `Bearer ${tokenData.accessToken}`;
        return apiClient(originalRequest);
      } catch {
        authStore.logout();
        window.location.assign("/auth/login");
      }
    }

    if (error.response?.status === 401) {
      authStore.logout();
      window.location.assign("/auth/login");
    }

    // Extract our standard ApiResponse<T> error format if present
    const apiError = error.response?.data?.message || "An unexpected error occurred. Please try again later.";
    return Promise.reject(new Error(apiError));
  }
);

export default apiClient;
