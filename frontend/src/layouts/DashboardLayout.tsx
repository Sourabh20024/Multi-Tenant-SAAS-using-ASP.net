import { useAuthStore } from "@/store/auth.store";
import { NavLink, Outlet } from "react-router-dom";
import { LayoutDashboard, User, Building2, Users, CalendarDays, Receipt, CreditCard, ClipboardList, UserCheck, Shield } from "lucide-react";

/// <summary>
/// Layout for authenticated application pages (Dashboard, Properties, etc.)
/// Contains the Sidebar with navigation links and a Header.
/// </summary>

interface NavItem {
    to: string;
    label: string;
    icon: React.ElementType;
    end?: boolean;
    allowedRoles?: string[];
}

const navItems: NavItem[] = [
    { to: "/app", label: "Dashboard", icon: LayoutDashboard, end: true },
    { to: "/app/admin/pending-owners", label: "Pending Owners", icon: UserCheck, allowedRoles: ["SuperAdmin"] },
    { to: "/app/properties", label: "Properties", icon: Building2, allowedRoles: ["SuperAdmin", "PgOwner", "PropertyManager", "Warden", "Staff"] },
    { to: "/app/residents", label: "Residents", icon: Users, allowedRoles: ["SuperAdmin", "PgOwner", "PropertyManager", "Warden", "Staff"] },
    { to: "/app/staff", label: "Staff & Shifts", icon: Users, allowedRoles: ["SuperAdmin", "PgOwner", "PropertyManager", "Warden"] },
    { to: "/app/bookings", label: "Bookings", icon: CalendarDays, allowedRoles: ["SuperAdmin", "PgOwner", "PropertyManager", "Warden", "Staff"] },
    { to: "/app/invoices", label: "Invoices", icon: Receipt, allowedRoles: ["SuperAdmin", "PgOwner", "PropertyManager", "Warden", "Staff"] },
    { to: "/app/payments", label: "Payments", icon: CreditCard, allowedRoles: ["SuperAdmin", "PgOwner", "PropertyManager", "Warden", "Staff"] },
    { to: "/app/complaints", label: "Complaints", icon: ClipboardList },
    { to: "/app/visitors", label: "Guest Portal", icon: Users },
    { to: "/app/security-desk", label: "Security Desk", icon: Shield, allowedRoles: ["SuperAdmin", "PgOwner", "PropertyManager", "Warden", "Staff"] },
    { to: "/app/profile", label: "Profile", icon: User },
];

export default function DashboardLayout() {
    const { hasRole } = useAuthStore();

    const filteredNavItems = navItems.filter((item) => {
        if (!item.allowedRoles) return true;
        return item.allowedRoles.some((role) => hasRole(role));
    });

    return (
        <div className="flex min-h-screen bg-background font-sans">
            {/* Sidebar */}
            <aside className="w-64 bg-card text-foreground hidden md:flex flex-col border-r-2 border-border">
                {/* Logo */}
                <div className="p-5 text-2xl font-black font-serif italic border-b-2 border-border tracking-tight text-primary">
                    PG Manager
                </div>

                {/* Navigation */}
                <nav className="flex-1 py-6 px-3 space-y-2">
                    {filteredNavItems.map(({ to, label, icon: Icon, end }) => (
                        <NavLink
                            key={to}
                            to={to}
                            end={end}
                            className={({ isActive }) =>
                                `flex items-center gap-3 px-3.5 py-2.5 rounded border-2 transition-all text-sm font-semibold ${isActive
                                    ? "bg-accent text-foreground border-border shadow-[2px_2px_0px_0px_#2d2824] translate-x-[-1px] translate-y-[-1px]"
                                    : "border-transparent text-muted-foreground hover:bg-muted/40 hover:text-foreground"
                                }`
                            }
                        >
                            <Icon size={18} className="stroke-[2.5]" />
                            {label}
                        </NavLink>
                    ))}
                </nav>

                {/* Footer */}
                <div className="p-4 border-t-2 border-border text-xs text-muted-foreground font-semibold bg-accent/20">
                    PG Management SaaS
                </div>
            </aside>

            <div className="flex-1 flex flex-col min-w-0">
                {/* Header */}
                <header className="h-16 border-b-2 border-border bg-card flex items-center px-6 justify-between">
                    <div className="font-serif italic text-xl font-black text-foreground">Dashboard Overview</div>
                </header>

                {/* Main Content Area */}
                <main className="flex-1 p-8 overflow-y-auto bg-background">
                    <Outlet />
                </main>
            </div>
        </div>
    );
}
