import { createBrowserRouter } from "react-router-dom";

// Layouts
import AppLayout from "@/layouts/AppLayout";
import AuthLayout from "@/layouts/AuthLayout";
import DashboardLayout from "@/layouts/DashboardLayout";

// Route Guards
import ProtectedRoute from "./ProtectedRoute";
import PublicRoute from "./PublicRoute";

// Pages
import HomePage from "@/pages/HomePage";
import NotFoundPage from "@/pages/NotFoundPage";
import UnauthorizedPage from "@/pages/UnauthorizedPage";

// Auth Feature Pages
import LoginPage from "@/features/auth/pages/LoginPage";
import RegisterPage from "@/features/auth/pages/RegisterPage";
import ForgotPasswordPage from "@/features/auth/pages/ForgotPasswordPage";
import ResetPasswordPage from "@/features/auth/pages/ResetPasswordPage";
import PendingApprovalPage from "@/features/auth/pages/PendingApprovalPage";
import ProfilePage from "@/features/auth/pages/ProfilePage";
import PendingOwnersPage from "@/features/admin/pages/PendingOwnersPage";


// Feature Pages
import DashboardPage from "@/features/dashboard/pages/DashboardPage";

// Property Feature Pages
import { PropertiesListPage } from "@/features/property/pages/PropertiesListPage";
import { PropertyDetailPage } from "@/features/property/pages/PropertyDetailPage";

// Resident Feature Pages
import { ResidentsListPage } from "@/features/resident/pages/ResidentsListPage";
import { ResidentDetailPage } from "@/features/resident/pages/ResidentDetailPage";

// Booking Feature Pages
import { BookingsListPage } from "@/features/booking/pages/BookingsListPage";
import { BookingDetailPage } from "@/features/booking/pages/BookingDetailPage";

// Billing & Payment Feature Pages
import { InvoicesListPage } from "@/features/billing/pages/InvoicesListPage";
import { InvoiceDetailPage } from "@/features/billing/pages/InvoiceDetailPage";
import { PaymentsListPage } from "@/features/billing/pages/PaymentsListPage";

// Complaint Feature Pages
import { ComplaintsListPage } from "@/features/complaints/pages/ComplaintsListPage";
import { ComplaintDetailPage } from "@/features/complaints/pages/ComplaintDetailPage";

// Visitor Feature Pages
import { VisitorInvitePage } from "@/features/visitor/pages/VisitorInvitePage";
import { SecurityDeskPage } from "@/features/visitor/pages/SecurityDeskPage";

// Staff Feature Pages
import StaffPage from "@/features/staff/pages/StaffPage";

const router = createBrowserRouter([
    {
        element: <AppLayout />,
        children: [
            // ── Public / Landing ──────────────────────────────────────────
            {
                path: "/",
                element: <HomePage />,
            },

            // ── Authentication (Redirects to App if logged in) ────────────
            {
                element: <PublicRoute />,
                children: [
                    {
                        path: "/auth",
                        element: <AuthLayout />,
                        children: [
                            { path: "login", element: <LoginPage /> },
                            { path: "register", element: <RegisterPage /> },
                            { path: "forgot-password", element: <ForgotPasswordPage /> },
                            { path: "reset-password", element: <ResetPasswordPage /> },
                            { path: "pending-approval", element: <PendingApprovalPage /> },
                        ],
                    },
                ],
            },

            // ── Authenticated Application (Dashboard) ─────────────────────
            {
                path: "/app",
                element: <ProtectedRoute />,
                children: [
                    {
                        element: <DashboardLayout />,
                        children: [
                            { index: true, element: <DashboardPage /> },
                            { path: "profile", element: <ProfilePage /> },

                            // SuperAdmin-only Routes
                            {
                                element: <ProtectedRoute allowedRoles={["SuperAdmin"]} />,
                                children: [
                                    { path: "admin/pending-owners", element: <PendingOwnersPage /> },
                                ],
                            },

                            // Phase 9 — Staff Management Routes
                            {
                                element: <ProtectedRoute allowedRoles={["SuperAdmin", "PgOwner", "PropertyManager", "Warden"]} />,
                                children: [
                                    { path: "staff", element: <StaffPage /> },
                                ],
                            },


                            // Phase 7 — Complaints Module (Accessible by all roles including Tenant)
                            { path: "complaints", element: <ComplaintsListPage /> },
                            { path: "complaints/:id", element: <ComplaintDetailPage /> },

                            // Phase 8 — Visitor Module
                            { path: "visitors", element: <VisitorInvitePage /> },

                            // Management & Operations Routes (Restricted from Tenant role)
                            {
                                element: <ProtectedRoute allowedRoles={["SuperAdmin", "PgOwner", "PropertyManager", "Warden", "Staff"]} />,
                                children: [
                                    // Phase 3 — Property Module
                                    { path: "properties", element: <PropertiesListPage /> },
                                    { path: "properties/:id", element: <PropertyDetailPage /> },
                                    // Phase 4 — Resident Module
                                    { path: "residents", element: <ResidentsListPage /> },
                                    { path: "residents/:id", element: <ResidentDetailPage /> },
                                    // Phase 5 — Booking Module
                                    { path: "bookings", element: <BookingsListPage /> },
                                    { path: "bookings/:id", element: <BookingDetailPage /> },
                                    // Phase 6 — Billing & Payments Module
                                    { path: "invoices", element: <InvoicesListPage /> },
                                    { path: "invoices/:id", element: <InvoiceDetailPage /> },
                                    { path: "payments", element: <PaymentsListPage /> },
                                    // Phase 8 — Security Desk (staff+ only)
                                    { path: "security-desk", element: <SecurityDeskPage /> },
                                ],
                            },
                        ],
                    },
                ],
            },

            // ── Global Errors ─────────────────────────────────────────────
            { path: "/unauthorized", element: <UnauthorizedPage /> },
            { path: "*", element: <NotFoundPage /> },
        ],
    },
]);

export default router;
