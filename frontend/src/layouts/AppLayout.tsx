import { Outlet } from "react-router-dom";
import { Toaster } from "react-hot-toast";

/// <summary>
/// Root layout that wraps the entire application.
/// Provides global providers like Toaster.
/// </summary>
export default function AppLayout() {
  return (
    <div className="min-h-screen bg-slate-50 font-sans text-slate-900 antialiased">
      <Outlet />
      <Toaster position="top-right" />
    </div>
  );
}