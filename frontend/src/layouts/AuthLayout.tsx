import { Outlet } from "react-router-dom";

/// <summary>
/// Layout for authentication pages (Login, Register, Forgot Password).
/// Typically a split screen or centered card layout.
/// </summary>
export default function AuthLayout() {
    return (
        <div className="min-h-screen bg-background flex flex-col justify-center py-12 sm:px-6 lg:px-8 font-sans text-foreground">
            <div className="sm:mx-auto sm:w-full sm:max-w-md">
                <h2 className="mt-6 text-center text-4xl font-black font-serif italic text-primary">
                    PG Management SaaS
                </h2>
            </div>

            <div className="mt-8 sm:mx-auto sm:w-full sm:max-w-md px-4">
                <div className="bg-card py-8 px-6 sm:px-10 border-2 border-border shadow-[6px_6px_0px_0px_#2D2824] rounded">
                    <Outlet />
                </div>
            </div>
        </div>
    );
}
