import { useAuthStore } from "@/store/auth.store";
import { useQuery } from "@tanstack/react-query";
import { residentApi } from "@/features/resident/api/residentApi";
import { propertyApi } from "@/features/property/api/propertyApi";
import { bookingApi } from "@/features/booking/api/bookingApi";
import { Users, Building2, CalendarDays, Loader2, Home, UserCheck, AlertTriangle } from "lucide-react";
import { useNavigate } from "react-router-dom";

export default function DashboardPage() {
  const user = useAuthStore((state) => state.user);
  const hasRole = useAuthStore((state) => state.hasRole);
  const navigate = useNavigate();

  const isTenant = hasRole("Tenant");

  const { data: properties, isLoading: loadingProperties } = useQuery({
    queryKey: ["properties-count"],
    queryFn: () => propertyApi.list({ pageSize: 1 }),
    enabled: !isTenant,
  });

  const { data: residents, isLoading: loadingResidents } = useQuery({
    queryKey: ["residents-count"],
    queryFn: () => residentApi.list({ pageSize: 1 }),
    enabled: !isTenant,
  });

  const { data: bookingDashboard, isLoading: loadingBookings } = useQuery({
    queryKey: ["booking-dashboard-simple"],
    queryFn: () => bookingApi.getDashboard(),
    enabled: !isTenant,
  });

  const { data: profile, isLoading: loadingProfile } = useQuery({
    queryKey: ["my-resident-profile"],
    queryFn: () => residentApi.me(),
    enabled: isTenant,
  });

  const totalProperties = properties?.totalCount ?? 0;
  const totalResidents = residents?.totalCount ?? 0;
  const pendingBookings = bookingDashboard?.pendingCount ?? 0;

  const activeStay = profile?.stays?.find((s: any) => s.isActive);

  if (isTenant) {
    return (
      <div className="space-y-6 font-sans">
        <div>
          <h1 className="text-3xl font-serif font-black italic text-primary">
            Welcome back, {user?.email}
          </h1>
          <p className="mt-1 text-sm font-medium text-muted-foreground">
            View your resident profile and system stay overview.
          </p>
        </div>

        <div className="max-w-2xl rounded border-2 border-border bg-card p-6 shadow-[3px_3px_0px_0px_#2D2824]">
          <h2 className="text-lg font-black font-serif italic text-foreground mb-4">
            Active Stay & Room Info
          </h2>
          <div className="space-y-4">
            <div className="rounded border border-border/60 bg-muted/20 p-4">
              <p className="text-sm font-semibold text-muted-foreground">
                Your role restricts access to PG operations management functions. Below are your stay details.
              </p>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div className="p-4 border-2 border-border bg-background rounded shadow-[2px_2px_0px_0px_#2D2824]">
                <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider mb-1">
                  Registered Email
                </p>
                <p className="font-bold text-foreground text-sm truncate">{user?.email}</p>
              </div>

              <div className="p-4 border-2 border-border bg-background rounded shadow-[2px_2px_0px_0px_#2D2824]">
                <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider mb-1">
                  Account Status
                </p>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-1 text-xs font-bold text-green-700 bg-green-100 rounded-full border border-green-300">
                  <span className="h-1.5 w-1.5 rounded-full bg-green-700" />
                  Active Resident
                </span>
              </div>
            </div>

            {loadingProfile ? (
              <div className="flex items-center gap-2 py-4 justify-center">
                <Loader2 className="h-5 w-5 animate-spin text-muted-foreground" />
                <span className="text-sm font-medium text-muted-foreground">Loading stay details...</span>
              </div>
            ) : activeStay ? (
              <div className="border-2 border-border bg-background p-5 rounded shadow-[3px_3px_0px_0px_#2D2824] space-y-4">
                <h3 className="text-md font-black font-serif italic text-primary flex items-center gap-2 border-b border-border/40 pb-2">
                  <Home className="h-5 w-5" /> PG Property & Host Details
                </h3>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <div className="space-y-1">
                    <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">PG Name</p>
                    <p className="font-extrabold text-foreground text-base">{activeStay.propertyName}</p>
                  </div>

                  <div className="space-y-1">
                    <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">PG Owner / Host</p>
                    <p className="font-extrabold text-foreground text-base flex items-center gap-1.5">
                      <UserCheck className="h-4 w-4 text-emerald-600" />
                      {activeStay.pgOwnerName || "Host"}
                    </p>
                  </div>

                  <div className="space-y-1">
                    <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Room & Bed Details</p>
                    <p className="font-extrabold text-foreground text-sm flex items-center gap-x-2">
                      <span className="inline-flex items-center gap-1 font-bold text-xs px-2 py-0.5 border border-border bg-amber-50 rounded">
                        Room {activeStay.roomNumber}
                      </span>
                      <span className="inline-flex items-center gap-1 font-bold text-xs px-2 py-0.5 border border-border bg-blue-50 rounded">
                        Bed {activeStay.bedLabel}
                      </span>
                    </p>
                  </div>

                  <div className="space-y-1">
                    <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Check-In Date</p>
                    <p className="font-bold text-foreground text-sm flex items-center gap-1">
                      <CalendarDays className="h-4 w-4 text-primary" />
                      {new Date(activeStay.checkInDate).toLocaleDateString("en-US", {
                        year: "numeric",
                        month: "long",
                        day: "numeric"
                      })}
                    </p>
                  </div>
                </div>
              </div>
            ) : (
              <div className="border-2 border-dashed border-amber-300 bg-amber-50/50 p-5 rounded shadow-[3px_3px_0px_0px_#2D2824] flex items-start gap-3">
                <AlertTriangle className="h-6 w-6 text-amber-600 shrink-0 mt-0.5 animate-pulse" />
                <div className="space-y-1">
                  <h4 className="text-sm font-black text-amber-800 uppercase tracking-wide">No Active Check-in Found</h4>
                  <p className="text-xs text-amber-700 font-medium">
                    You are not currently checked in to any active Room or Property. Please contact your PG Owner to initialize your check-in status.
                  </p>
                </div>
              </div>
            )}

            <div className="pt-2">
              <button
                onClick={() => navigate("/app/profile")}
                className="w-full sm:w-auto inline-flex items-center justify-center gap-2 rounded border-2 border-border bg-accent px-4 py-2.5 text-sm font-bold text-foreground shadow-[2px_2px_0px_0px_#2D2824] hover:translate-x-[-1px] hover:translate-y-[-1px] hover:shadow-[3px_3px_0px_0px_#2D2824] transition-all"
              >
                View / Edit Full Profile
              </button>
            </div>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-6 font-sans">
      <div>
        <h1 className="text-3xl font-serif font-black italic text-primary">
          Welcome back, {user?.email}
        </h1>
        <p className="mt-1 text-sm font-medium text-muted-foreground">
          Here is an overview of your paying guest operations today.
        </p>
      </div>

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <div
          onClick={() => navigate("/app/properties")}
          className="cursor-pointer rounded border-2 border-border bg-card p-6 shadow-[3px_3px_0px_0px_#2D2824] hover:translate-x-[-1px] hover:translate-y-[-1px] hover:shadow-[4px_4px_0px_0px_#2D2824] transition-all"
        >
          <div className="flex items-center justify-between">
            <div>
              <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider mb-1">
                Managed Properties
              </p>
              {loadingProperties ? (
                <Loader2 className="h-6 w-6 animate-spin text-muted-foreground" />
              ) : (
                <h3 className="text-2xl font-black font-serif italic text-foreground">
                  {totalProperties}
                </h3>
              )}
            </div>
            <div className="flex h-10 w-10 items-center justify-center rounded border-2 border-border bg-primary/10 text-primary">
              <Building2 className="h-5 w-5" />
            </div>
          </div>
          <p className="mt-4 text-xs font-medium text-muted-foreground">
            Click to manage properties, floors, and rooms
          </p>
        </div>

        <div
          onClick={() => navigate("/app/residents")}
          className="cursor-pointer rounded border-2 border-border bg-card p-6 shadow-[3px_3px_0px_0px_#2D2824] hover:translate-x-[-1px] hover:translate-y-[-1px] hover:shadow-[4px_4px_0px_0px_#2D2824] transition-all"
        >
          <div className="flex items-center justify-between">
            <div>
              <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider mb-1">
                Total Residents
              </p>
              {loadingResidents ? (
                <Loader2 className="h-6 w-6 animate-spin text-muted-foreground" />
              ) : (
                <h3 className="text-2xl font-black font-serif italic text-foreground">
                  {totalResidents}
                </h3>
              )}
            </div>
            <div className="flex h-10 w-10 items-center justify-center rounded border-2 border-border bg-primary/10 text-primary">
              <Users className="h-5 w-5" />
            </div>
          </div>
          <p className="mt-4 text-xs font-medium text-muted-foreground">
            Click to view resident profiles and stays
          </p>
        </div>

        <div
          onClick={() => navigate("/app/bookings")}
          className="cursor-pointer rounded border-2 border-border bg-card p-6 shadow-[3px_3px_0px_0px_#2D2824] hover:translate-x-[-1px] hover:translate-y-[-1px] hover:shadow-[4px_4px_0px_0px_#2D2824] transition-all"
        >
          <div className="flex items-center justify-between">
            <div>
              <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider mb-1">
                Pending Bookings
              </p>
              {loadingBookings ? (
                <Loader2 className="h-6 w-6 animate-spin text-muted-foreground" />
              ) : (
                <h3 className="text-2xl font-black font-serif italic text-foreground">
                  {pendingBookings}
                </h3>
              )}
            </div>
            <div className="flex h-10 w-10 items-center justify-center rounded border-2 border-border bg-primary/10 text-primary">
              <CalendarDays className="h-5 w-5" />
            </div>
          </div>
          <p className="mt-4 text-xs font-medium text-muted-foreground">
            Click to manage bookings and assignments
          </p>
        </div>
      </div>
    </div>
  );
}
