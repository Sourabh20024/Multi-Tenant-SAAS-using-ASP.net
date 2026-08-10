import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link, useNavigate } from "react-router-dom";
import { z } from "zod";
import apiClient from "@/lib/axios";
import { useAuthStore } from "@/store/auth.store";
import { toAuthUser, type ApiResponse, type AuthResponse } from "../auth.types";

const namePattern = /^[a-zA-Z\s'\-]+$/;
const phonePattern = /^[6-9][0-9]{9}$/;
const specialCharPattern = /[!@#$%^&*()_+\-=[\]{};':"\\|,.<>/?`~]/;

const schema = z.object({
  firstName: z
    .string()
    .min(1, "First name is required.")
    .min(2, "First name must be between 2 and 50 characters.")
    .max(50, "First name must be between 2 and 50 characters.")
    .regex(namePattern, "First name contains invalid characters.")
    .refine((v) => v === v.trim(), "Remove extra spaces."),
  lastName: z
    .string()
    .min(1, "Last name is required.")
    .min(2, "Last name must be between 2 and 50 characters.")
    .max(50, "Last name must be between 2 and 50 characters.")
    .regex(namePattern, "Last name contains invalid characters.")
    .refine((v) => v === v.trim(), "Remove extra spaces."),
  phoneNumber: z
    .string()
    .min(1, "Phone number is required.")
    .regex(/^\d+$/, "Phone number can only contain digits.")
    .length(10, "Enter a valid 10-digit phone number.")
    .regex(phonePattern, "Enter a valid Indian mobile number."),
  email: z
    .string()
    .min(1, "Email is required.")
    .email("Enter a valid email address.")
    .max(100, "Email address is too long."),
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
  role: z.literal("PgOwner"),
});
type RegisterValues = z.infer<typeof schema>;


export default function RegisterPage() {
  const navigate = useNavigate();
  const setAuth = useAuthStore((state) => state.setAuth);
  const [error, setError] = useState<string>();
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<RegisterValues>({
    resolver: zodResolver(schema),
    defaultValues: { role: "PgOwner" }
  });
  const onSubmit = async (values: RegisterValues) => {
    setError(undefined);
    try {
      const response = await apiClient.post("/auth/register", values) as unknown as ApiResponse<AuthResponse>;
      const auth = response.data;
      if (auth.user.status === "PendingApproval") {
        navigate("/auth/pending-approval", { replace: true });
        return;
      }
      setAuth(auth.accessToken, auth.refreshToken, toAuthUser(auth.user));
      navigate("/app", { replace: true });
    } catch (requestError) { setError(requestError instanceof Error ? requestError.message : "Unable to create your account."); }
  };
  const fields: Array<[keyof RegisterValues, string, string]> = [["firstName", "First name", "text"], ["lastName", "Last name", "text"], ["phoneNumber", "Phone number", "tel"], ["email", "Email", "email"], ["password", "Password", "password"]];
  return <section><h1 className="text-2xl font-semibold text-slate-900">Create your account</h1><p className="mt-2 text-sm text-slate-600">Start managing your PG with confidence.</p>
    <form className="mt-6 space-y-3" onSubmit={handleSubmit(onSubmit)} noValidate>
      {fields.map(([name, label, type]) => {
        if (name === "role") return null;
        return <div key={name}><label className="block text-sm font-medium text-slate-700">{label}<input className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2" type={type} autoComplete={name === "password" ? "new-password" : undefined} {...register(name)} /></label>{errors[name] && <p className="text-sm text-red-600">{errors[name]?.message}</p>}</div>
      })}

      {error && <p role="alert" className="text-sm text-red-600">{error}</p>}<button className="w-full rounded-md bg-slate-900 px-4 py-2 font-medium text-white disabled:opacity-60" disabled={isSubmitting}>{isSubmitting ? "Creating account..." : "Create account"}</button></form>
    <p className="mt-5 text-sm text-slate-600">Already have an account? <Link className="underline" to="/auth/login">Sign in</Link></p></section>;
}
