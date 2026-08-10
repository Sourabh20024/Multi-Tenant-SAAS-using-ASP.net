import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link } from "react-router-dom";
import { z } from "zod";
import apiClient from "@/lib/axios";

const schema = z.object({ email: z.email() });
export default function ForgotPasswordPage() {
  const [sent, setSent] = useState(false); const [error, setError] = useState<string>();
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<z.infer<typeof schema>>({ resolver: zodResolver(schema) });
  const onSubmit = async (values: z.infer<typeof schema>) => { try { await apiClient.post("/auth/forgot-password", values); setSent(true); } catch (requestError) { setError(requestError instanceof Error ? requestError.message : "Unable to send reset email."); } };
  return <section><h1 className="text-2xl font-semibold text-slate-900">Reset password</h1><p className="mt-2 text-sm text-slate-600">Enter your email and we’ll send reset instructions.</p>{sent ? <p className="mt-6 rounded-md bg-green-50 p-3 text-sm text-green-800">If an account exists, reset instructions have been sent.</p> : <form className="mt-6 space-y-4" onSubmit={handleSubmit(onSubmit)}><label className="block text-sm font-medium text-slate-700">Email<input className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2" type="email" autoComplete="email" {...register("email")} /></label>{errors.email && <p className="text-sm text-red-600">{errors.email.message}</p>}{error && <p className="text-sm text-red-600">{error}</p>}<button className="w-full rounded-md bg-slate-900 px-4 py-2 font-medium text-white disabled:opacity-60" disabled={isSubmitting}>{isSubmitting ? "Sending..." : "Send reset instructions"}</button></form>}<Link className="mt-5 inline-block text-sm underline" to="/auth/login">Back to sign in</Link></section>;
}
