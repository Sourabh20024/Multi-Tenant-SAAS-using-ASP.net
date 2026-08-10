import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { z } from "zod";
import apiClient from "@/lib/axios";
import { useAuthStore } from "@/store/auth.store";
import { toAuthUser, type ApiResponse, type AuthResponse } from "../auth.types";

const schema = z.object({ email: z.email(), password: z.string().min(1, "Password is required.") });
type LoginValues = z.infer<typeof schema>;

export default function LoginPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const setAuth = useAuthStore((state) => state.setAuth);
  const [error, setError] = useState<string>();
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<LoginValues>({ resolver: zodResolver(schema) });

  const onSubmit = async (values: LoginValues) => {
    setError(undefined);
    try {
      const response = await apiClient.post("/auth/login", values) as unknown as ApiResponse<AuthResponse>;
      const auth = response.data;
      setAuth(auth.accessToken, auth.refreshToken, toAuthUser(auth.user));
      const destination = (location.state as { from?: Location })?.from?.pathname ?? "/app";
      navigate(destination, { replace: true });
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : "Unable to sign in.");
    }
  };

  return <section>
    <h1 className="text-3xl font-serif font-black italic text-primary">Welcome back</h1>
    <p className="mt-1 text-sm text-muted-foreground font-semibold">Sign in to manage your properties.</p>

    <form className="mt-6 space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
      <div>
        <label className="block text-xs font-black uppercase text-foreground tracking-wider">Email Address</label>
        <input
          className="mt-1.5 w-full rounded border-2 border-border bg-background px-3 py-2 text-foreground font-sans outline-none focus:shadow-[2px_2px_0px_0px_#2d2824] transition-all text-sm"
          type="email"
          autoComplete="email"
          {...register("email")}
        />
        {errors.email && <p className="text-xs font-bold text-destructive mt-1">{errors.email.message}</p>}
      </div>

      <div>
        <label className="block text-xs font-black uppercase text-foreground tracking-wider">Password</label>
        <input
          className="mt-1.5 w-full rounded border-2 border-border bg-background px-3 py-2 text-foreground font-sans outline-none focus:shadow-[2px_2px_0px_0px_#2d2824] transition-all text-sm"
          type="password"
          autoComplete="current-password"
          {...register("password")}
        />
        {errors.password && <p className="text-xs font-bold text-destructive mt-1">{errors.password.message}</p>}
      </div>

      {error && <p role="alert" className="text-xs font-bold text-destructive mt-1">{error}</p>}

      <button
        className="w-full mt-2 rounded border-2 border-border bg-primary px-4 py-2.5 font-black text-primary-foreground shadow-[3px_3px_0px_0px_#2D2824] hover:shadow-[2px_2px_0px_0px_#2D2824] hover:translate-x-[0.5px] hover:translate-y-[0.5px] active:translate-x-[1.5px] active:translate-y-[1.5px] active:shadow-none transition-all disabled:opacity-60"
        disabled={isSubmitting}
      >
        {isSubmitting ? "Signing in..." : "Sign in"}
      </button>
    </form>

    <div className="mt-6 pt-4 border-t-2 border-border/5 flex justify-between text-xs font-black uppercase tracking-wider text-muted-foreground">
      <Link className="hover:text-primary transition-all underline decoration-2 decoration-accent" to="/auth/forgot-password">Forgot password?</Link>
      <Link className="hover:text-primary transition-all underline decoration-2 decoration-accent" to="/auth/register">Create account</Link>
    </div>
  </section>;
}
