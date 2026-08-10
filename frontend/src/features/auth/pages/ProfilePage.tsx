import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import toast from "react-hot-toast";
import { User, Mail, Phone, ShieldCheck, BadgeCheck, Calendar, LogOut } from "lucide-react";
import apiClient from "@/lib/axios";
import { useAuthStore } from "@/store/auth.store";
import type { ApiResponse, UserProfileDto } from "../auth.types";

// ── Schema ────────────────────────────────────────────────────────────────────
// ── Shared patterns ───────────────────────────────────────────────────────────
const namePattern = /^[a-zA-Z\s'\-]+$/;
const phonePattern = /^[6-9][0-9]{9}$/;

// ── Schema ────────────────────────────────────────────────────────────────────
const updateProfileSchema = z.object({
    firstName: z
        .string()
        .max(50, "First name must be between 2 and 50 characters.")
        .regex(namePattern, "First name contains invalid characters.")
        .refine((v) => v === v.trim(), "Remove extra spaces.")
        .optional()
        .or(z.literal("")),
    lastName: z
        .string()
        .max(50, "Last name must be between 2 and 50 characters.")
        .regex(namePattern, "Last name contains invalid characters.")
        .refine((v) => v === v.trim(), "Remove extra spaces.")
        .optional()
        .or(z.literal("")),
    phoneNumber: z
        .string()
        .refine((v) => v === "" || /^\d+$/.test(v), "Phone number can only contain digits.")
        .refine((v) => v === "" || v.length === 10, "Enter a valid 10-digit phone number.")
        .refine((v) => v === "" || phonePattern.test(v), "Enter a valid Indian mobile number.")
        .optional()
        .or(z.literal("")),
    profilePictureUrl: z
        .string()
        .url("Must be a valid URL")
        .optional()
        .or(z.literal("")),
});

type UpdateProfileValues = z.infer<typeof updateProfileSchema>;

const specialCharPattern = /[!@#$%^&*()_+\-=[\]{};':"|\\,.<>/?`~]/;

const changePasswordSchema = z
    .object({
        currentPassword: z.string().min(1, "Current password is required"),
        newPassword: z
            .string()
            .min(1, "Password is required.")
            .min(8, "Password must be at least 8 characters long.")
            .max(64, "Password cannot exceed 64 characters.")
            .regex(/[A-Z]/, "Include at least one uppercase letter.")
            .regex(/[a-z]/, "Include at least one lowercase letter.")
            .regex(/[0-9]/, "Include at least one number.")
            .regex(specialCharPattern, "Include at least one special character.")
            .refine((v) => !v.includes(" "), "Password cannot contain spaces."),
        confirmPassword: z.string().min(1, "Please confirm your new password"),
    })
    .refine((data) => data.newPassword === data.confirmPassword, {
        message: "Passwords do not match",
        path: ["confirmPassword"],
    });

type ChangePasswordValues = z.infer<typeof changePasswordSchema>;

// ── API Helpers ───────────────────────────────────────────────────────────────
async function fetchProfile(): Promise<UserProfileDto> {
    const res = (await apiClient.get("/auth/profile")) as ApiResponse<UserProfileDto>;
    return res.data;
}

async function updateProfile(values: UpdateProfileValues): Promise<void> {
    await apiClient.put("/auth/profile", values);
}

async function changePassword(values: Omit<ChangePasswordValues, "confirmPassword">): Promise<void> {
    await apiClient.post("/auth/change-password", values);
}

// ── Sub-components ────────────────────────────────────────────────────────────
function InfoRow({
    icon: Icon,
    label,
    value,
}: {
    icon: React.ElementType;
    label: string;
    value?: string | null;
}) {
    return (
        <div className="flex items-center gap-3 py-3 border-b border-border/60 last:border-0">
            <Icon size={16} className="text-slate-400 shrink-0" />
            <span className="w-36 text-xs font-semibold text-slate-500 uppercase tracking-wide shrink-0">
                {label}
            </span>
            <span className="text-sm font-bold text-slate-800">{value || <span className="italic text-slate-400">not set</span>}</span>
        </div>
    );
}

// ── Main Component ────────────────────────────────────────────────────────────
export default function ProfilePage() {
    const queryClient = useQueryClient();
    const [isEditing, setIsEditing] = useState(false);
    const logout = useAuthStore((state) => state.logout);

    // Fetch profile
    const { data: profile, isLoading, isError } = useQuery<UserProfileDto>({
        queryKey: ["auth", "profile"],
        queryFn: fetchProfile,
        staleTime: 5 * 60 * 1000, // 5 minutes
    });

    // Update profile
    const mutation = useMutation({
        mutationFn: updateProfile,
        onSuccess: () => {
            toast.success("Profile updated successfully.");
            queryClient.invalidateQueries({ queryKey: ["auth", "profile"] });
            setIsEditing(false);
        },
        onError: (error: Error) => {
            toast.error(error.message ?? "Failed to update profile.");
        },
    });

    // Change password
    const pwdMutation = useMutation({
        mutationFn: changePassword,
        onSuccess: () => {
            toast.success("Password changed successfully.");
            resetPwd();
        },
        onError: (error: Error) => {
            toast.error(error.message ?? "Failed to change password.");
        },
    });

    const {
        register,
        handleSubmit,
        reset,
        formState: { errors, isDirty },
    } = useForm<UpdateProfileValues>({
        resolver: zodResolver(updateProfileSchema),
        values: {
            firstName: profile?.firstName ?? "",
            lastName: profile?.lastName ?? "",
            phoneNumber: profile?.phoneNumber ?? "",
            profilePictureUrl: profile?.profilePictureUrl ?? "",
        },
    });

    const {
        register: registerPwd,
        handleSubmit: handleSubmitPwd,
        reset: resetPwd,
        formState: { errors: errorsPwd },
    } = useForm<ChangePasswordValues>({
        resolver: zodResolver(changePasswordSchema),
        defaultValues: {
            currentPassword: "",
            newPassword: "",
            confirmPassword: "",
        },
    });

    const onSubmit = (values: UpdateProfileValues) => {
        // Normalise: convert empty strings to undefined so the backend ignores them
        const cleaned: UpdateProfileValues = {
            firstName: values.firstName || undefined,
            lastName: values.lastName || undefined,
            phoneNumber: values.phoneNumber || undefined,
            profilePictureUrl: values.profilePictureUrl || undefined,
        };
        mutation.mutate(cleaned);
    };

    const onSubmitPwd = (values: ChangePasswordValues) => {
        pwdMutation.mutate({
            currentPassword: values.currentPassword,
            newPassword: values.newPassword,
        });
    };

    const handleCancelEdit = () => {
        reset();
        setIsEditing(false);
    };

    // ── Loading & Error States ────────────────────────────────────────────────
    if (isLoading) {
        return (
            <div className="flex items-center justify-center h-64">
                <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-slate-900" />
            </div>
        );
    }

    if (isError || !profile) {
        return (
            <div className="rounded-lg border-2 border-red-300 bg-red-50 p-6 text-center">
                <p className="text-red-700 font-bold">Failed to load profile. Please try again later.</p>
            </div>
        );
    }

    return (
        <div className="max-w-2xl mx-auto space-y-6 font-sans">
            {/* Header */}
            <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
                <div>
                    <h1 className="text-3xl font-serif font-black italic text-primary">My Profile</h1>
                    <p className="mt-1 text-sm font-medium text-muted-foreground">View and manage your account information.</p>
                </div>
                <button
                    onClick={() => logout()}
                    className="inline-flex items-center justify-center gap-2 rounded border-2 border-border bg-rose-100 hover:bg-rose-200 px-4 py-2 text-sm font-bold text-rose-800 shadow-[2px_2px_0px_0px_#2D2824] hover:translate-x-[-1px] hover:translate-y-[-1px] hover:shadow-[3px_3px_0px_0px_#2D2824] transition-all self-start sm:self-auto"
                >
                    <LogOut size={16} />
                    Logout
                </button>
            </div>

            {/* Avatar + Identity Card */}
            <div className="rounded border-2 border-border bg-card shadow-[3px_3px_0px_0px_#2D2824] overflow-hidden">
                <div className="bg-gradient-to-r from-slate-800 to-slate-700 h-24 border-b-2 border-border" />
                <div className="px-6 pb-6">
                    <div className="-mt-10 mb-4 flex items-end gap-4">
                        <div className="h-20 w-20 rounded border-2 border-border bg-slate-200 flex items-center justify-center shadow-[3px_3px_0px_0px_#2D2824]">
                            {profile.profilePictureUrl ? (
                                <img
                                    src={profile.profilePictureUrl}
                                    alt={profile.fullName || "Avatar"}
                                    className="h-full w-full rounded object-cover"
                                />
                            ) : (
                                <User size={36} className="text-slate-500" />
                            )}
                        </div>
                        <div className="mb-1">
                            <p className="text-lg font-black font-serif italic text-foreground">{profile.fullName || profile.email}</p>
                            <span className="inline-block text-xs font-bold text-foreground bg-primary/20 border border-primary/30 rounded px-2 py-0.5 mt-1">
                                {profile.role}
                            </span>
                        </div>
                    </div>

                    {/* Status badges */}
                    <div className="flex gap-2 mb-4">
                        <span
                            className={`inline-flex items-center gap-1.5 px-2.5 py-1 text-xs font-bold rounded-full border ${profile.status === "Active"
                                ? "bg-green-150 text-green-700 border-green-300"
                                : profile.status === "Suspended"
                                    ? "bg-red-100 text-red-700 border-red-300"
                                    : "bg-yellow-105 text-yellow-700 border-yellow-300"
                                }`}
                        >
                            <span className="h-1.5 w-1.5 rounded-full bg-current" />
                            {profile.status}
                        </span>
                        {profile.isEmailVerified && (
                            <span className="inline-flex items-center gap-1 text-xs font-bold px-2.5 py-1 rounded bg-blue-105 border border-blue-300 text-blue-700 font-sans">
                                <BadgeCheck size={12} />
                                Email Verified
                            </span>
                        )}
                    </div>

                    {/* Info rows */}
                    <div className="rounded border-2 border-border bg-background px-4 py-1">
                        <InfoRow icon={Mail} label="Email" value={profile.email} />
                        <InfoRow icon={Phone} label="Phone" value={profile.phoneNumber} />
                        <InfoRow icon={ShieldCheck} label="Role" value={profile.role} />
                        {profile.lastLoginAt && (
                            <InfoRow
                                icon={Calendar}
                                label="Last Login"
                                value={new Date(profile.lastLoginAt).toLocaleString()}
                            />
                        )}
                    </div>
                </div>
            </div>

            {/* Edit Profile Card */}
            <div className="rounded border-2 border-border bg-card shadow-[3px_3px_0px_0px_#2D2824]">
                <div className="flex items-center justify-between px-6 py-4 border-b-2 border-border">
                    <h2 className="text-base font-black font-serif italic text-foreground">Edit Profile Details</h2>
                    {!isEditing && (
                        <button
                            onClick={() => setIsEditing(true)}
                            className="text-sm font-bold text-primary underline hover:text-primary-dark"
                        >
                            Edit Profile
                        </button>
                    )}
                </div>

                <form className="px-6 py-5 space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
                    <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                        <div>
                            <label className="block text-xs font-bold text-foreground mb-1 uppercase tracking-wide">First Name</label>
                            <input
                                {...register("firstName")}
                                disabled={!isEditing}
                                placeholder="Jane"
                                className="w-full rounded border-2 border-border bg-background px-3 py-2 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary focus:border-transparent transition disabled:opacity-60"
                            />
                            {errors.firstName && (
                                <p className="mt-1 text-xs text-rose-600 font-bold">{errors.firstName.message}</p>
                            )}
                        </div>

                        <div>
                            <label className="block text-xs font-bold text-foreground mb-1 uppercase tracking-wide">Last Name</label>
                            <input
                                {...register("lastName")}
                                disabled={!isEditing}
                                placeholder="Doe"
                                className="w-full rounded border-2 border-border bg-background px-3 py-2 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary focus:border-transparent transition disabled:opacity-60"
                            />
                            {errors.lastName && (
                                <p className="mt-1 text-xs text-rose-600 font-bold">{errors.lastName.message}</p>
                            )}
                        </div>
                    </div>

                    <div>
                        <label className="block text-xs font-bold text-foreground mb-1 uppercase tracking-wide">Phone Number</label>
                        <input
                            {...register("phoneNumber")}
                            disabled={!isEditing}
                            type="tel"
                            placeholder="+91 12345 67890"
                            className="w-full rounded border-2 border-border bg-background px-3 py-2 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary focus:border-transparent transition disabled:opacity-60"
                        />
                        {errors.phoneNumber && (
                            <p className="mt-1 text-xs text-rose-600 font-bold">{errors.phoneNumber.message}</p>
                        )}
                    </div>

                    <div>
                        <label className="block text-xs font-bold text-foreground mb-1 uppercase tracking-wide">Profile Picture URL</label>
                        <input
                            {...register("profilePictureUrl")}
                            disabled={!isEditing}
                            type="url"
                            placeholder="https://example.com/avatar.jpg"
                            className="w-full rounded border-2 border-border bg-background px-3 py-2 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary focus:border-transparent transition disabled:opacity-60"
                        />
                        {errors.profilePictureUrl && (
                            <p className="mt-1 text-xs text-rose-600 font-bold">{errors.profilePictureUrl.message}</p>
                        )}
                    </div>

                    {isEditing && (
                        <div className="flex gap-3 pt-2">
                            <button
                                type="submit"
                                disabled={mutation.isPending || !isDirty}
                                className="rounded border-2 border-border bg-primary px-5 py-2 text-sm font-bold text-white shadow-[2px_2px_0px_0px_#2D2824] hover:translate-x-[-1px] hover:translate-y-[-1px] hover:shadow-[3px_3px_0px_0px_#2D2824] transition-all disabled:opacity-50"
                            >
                                {mutation.isPending ? "Saving..." : "Save Changes"}
                            </button>
                            <button
                                type="button"
                                onClick={handleCancelEdit}
                                className="rounded border-2 border-border bg-background px-5 py-2 text-sm font-bold text-foreground hover:bg-slate-50 transition"
                            >
                                Cancel
                            </button>
                        </div>
                    )}
                </form>
            </div>

            {/* Change Password Card */}
            <div className="rounded border-2 border-border bg-card shadow-[3px_3px_0px_0px_#2D2824]">
                <div className="px-6 py-4 border-b-2 border-border">
                    <h2 className="text-base font-black font-serif italic text-foreground">Change Password</h2>
                </div>

                <form className="px-6 py-5 space-y-4" onSubmit={handleSubmitPwd(onSubmitPwd)} noValidate>
                    <div>
                        <label className="block text-xs font-bold text-foreground mb-1 uppercase tracking-wide">Current Password</label>
                        <input
                            {...registerPwd("currentPassword")}
                            type="password"
                            placeholder="••••••••"
                            className="w-full rounded border-2 border-border bg-background px-3 py-2 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary focus:border-transparent transition"
                        />
                        {errorsPwd.currentPassword && (
                            <p className="mt-1 text-xs text-rose-600 font-bold">{errorsPwd.currentPassword.message}</p>
                        )}
                    </div>

                    <div>
                        <label className="block text-xs font-bold text-foreground mb-1 uppercase tracking-wide">New Password</label>
                        <input
                            {...registerPwd("newPassword")}
                            type="password"
                            placeholder="••••••••"
                            className="w-full rounded border-2 border-border bg-background px-3 py-2 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary focus:border-transparent transition"
                        />
                        {errorsPwd.newPassword && (
                            <p className="mt-1 text-xs text-rose-600 font-bold">{errorsPwd.newPassword.message}</p>
                        )}
                    </div>

                    <div>
                        <label className="block text-xs font-bold text-foreground mb-1 uppercase tracking-wide">Confirm New Password</label>
                        <input
                            {...registerPwd("confirmPassword")}
                            type="password"
                            placeholder="••••••••"
                            className="w-full rounded border-2 border-border bg-background px-3 py-2 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary focus:border-transparent transition"
                        />
                        {errorsPwd.confirmPassword && (
                            <p className="mt-1 text-xs text-rose-600 font-bold">{errorsPwd.confirmPassword.message}</p>
                        )}
                    </div>

                    <div className="pt-2">
                        <button
                            type="submit"
                            disabled={pwdMutation.isPending}
                            className="w-full sm:w-auto rounded border-2 border-border bg-accent px-5 py-2.5 text-sm font-bold text-foreground shadow-[2px_2px_0px_0px_#2D2824] hover:translate-x-[-1px] hover:translate-y-[-1px] hover:shadow-[3px_3px_0px_0px_#2D2824] transition-all disabled:opacity-50"
                        >
                            {pwdMutation.isPending ? "Updating Password..." : "Update Password"}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
}
