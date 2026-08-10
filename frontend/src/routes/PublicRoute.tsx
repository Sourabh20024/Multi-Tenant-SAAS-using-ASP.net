import { Navigate, Outlet } from "react-router-dom";
import { useAuthStore } from "@/store/auth.store";

export default function PublicRoute() {
    const { isAuthenticated } = useAuthStore();

    // If already logged in, public routes (like login/signup) should redirect to dashboard
    if (isAuthenticated) {
        return <Navigate to="/app" replace />;
    }

    return <Outlet />;
}
