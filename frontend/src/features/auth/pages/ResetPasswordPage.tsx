import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { z } from "zod";
import apiClient from "@/lib/axios";

const specialCharPattern = /[!@#$%^&*()_+\-=[\]{};':"\\|,.<>/?`~]/;
const schema = z
  .object({
    password: z
      .string()
      .min(1, "Password is required.")
      .min(8, "Password must be at least 8 characters long.")
      .max(64, "Password cannot exceed 64 characters.")
      .regex(/[A-Z]/, "Include at least one uppercase letter.")
      .regex(/[a-z]/, "Include at least one lowercase letter.")
      .regex(/[0-9]/, "Include at least one number.")
      .regex(specialCharPattern, "Include at least one special character.")
      .refine((v) => !v.includes(" "), "Password cannot contain spaces."),
    confirmPassword: z.string(),
  })
  .refine((data) => data.password === data.confirmPassword, {
    path: ["confirmPassword"],
    message: "Passwords do not match.",
  });

export default function ResetPasswordPage() {
  const [params] = useSearchParams(); const navigate = useNavigate(); const [error, setError] = useState<string>(); const token = params.get("token");
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<z.infer<typeof schema>>({ resolver: zodResolver(schema) });
  const onSubmit = async (values: z.infer<typeof schema>) => { if (!token) return; try { await apiClient.post("/auth/reset-password", { token, newPassword: values.password, confirmPassword: values.confirmPassword }); navigate("/auth/login", { replace: true }); } catch (requestError) { setError(requestError instanceof Error ? requestError.message : "Unable to reset password."); } };
  if (!token) return <section><h1 className="text-2xl font-semibold">Invalid reset link</h1><p className="mt-2 text-sm text-slate-600">Request a new password reset link.</p><Link className="mt-5 inline-block text-sm underline" to="/auth/forgot-password">Forgot password?</Link></section>;
  return <section><h1 className="text-2xl font-semibold text-slate-900">Choose a new password</h1><form className="mt-6 space-y-4" onSubmit={handleSubmit(onSubmit)}><label className="block text-sm font-medium text-slate-700">New password<input className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2" type="password" {...register("password")} /></label>{errors.password && <p className="text-sm text-red-600">{errors.password.message}</p>}<label className="block text-sm font-medium text-slate-700">Confirm password<input className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2" type="password" {...register("confirmPassword")} /></label>{errors.confirmPassword && <p className="text-sm text-red-600">{errors.confirmPassword.message}</p>}{error && <p className="text-sm text-red-600">{error}</p>}<button className="w-full rounded-md bg-slate-900 px-4 py-2 font-medium text-white disabled:opacity-60" disabled={isSubmitting}>{isSubmitting ? "Saving..." : "Reset password"}</button></form></section>;
}
