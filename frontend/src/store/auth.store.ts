import { create } from "zustand";
import { persist } from "zustand/middleware";

export interface User {
    id: string;
    email: string;
    roles: string[];
    tenantId?: string;
}

interface AuthState {
    token: string | null;
    refreshToken: string | null;
    user: User | null;
    isAuthenticated: boolean;
    setAuth: (token: string, refreshToken: string, user: User) => void;
    logout: () => void;
    hasRole: (role: string) => boolean;
}

export const useAuthStore = create<AuthState>()(
    persist(
        (set, get) => ({
            token: null,
            refreshToken: null,
            user: null,
            isAuthenticated: false,

            setAuth: (token: string, refreshToken: string, user: User) => {
                set({ token, refreshToken, user, isAuthenticated: true });
            },

            logout: () => {
                set({ token: null, refreshToken: null, user: null, isAuthenticated: false });
            },

            hasRole: (role: string) => {
                const userRoles = get().user?.roles || [];
                return userRoles.includes(role) || userRoles.includes("SuperAdmin");
            },
        }),
        {
            name: "pgms-auth-storage", // localStorage key
        }
    )
);
