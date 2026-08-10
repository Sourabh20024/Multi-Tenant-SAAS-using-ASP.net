import { Link } from "react-router-dom";
import { Clock } from "lucide-react";

export default function PendingApprovalPage() {
    return (
        <section className="text-center py-6 flex flex-col items-center">
            <div className="flex h-16 w-16 items-center justify-center rounded border-2 border-border bg-yellow-500/20 text-yellow-700 dark:text-yellow-400 shadow-[3px_3px_0px_0px_#2D2824] mb-6">
                <Clock className="h-8 w-8" />
            </div>

            <h1 className="text-3xl font-serif font-black italic text-primary">Registration Registered</h1>
            <p className="mt-2 text-sm font-semibold text-muted-foreground uppercase tracking-wider">
                Waiting for Approval
            </p>

            <div className="mt-6 p-4 rounded border-2 border-border bg-slate-50 dark:bg-slate-800/50 text-sm md:text-base text-foreground leading-relaxed max-w-sm">
                Your PG Owner account has been successfully registered and is currently waiting for approval from a Super Admin. Please wait for authorization before logging in.
            </div>

            <Link
                to="/auth/login"
                className="mt-8 inline-block rounded border-2 border-border bg-primary px-6 py-2.5 text-xs font-black uppercase tracking-wider text-primary-foreground shadow-[3px_3px_0px_0px_#2D2824] hover:shadow-[2px_2px_0px_0px_#2D2824] hover:translate-x-[0.5px] hover:translate-y-[0.5px] active:translate-x-[1.5px] active:translate-y-[1.5px] active:shadow-none transition-all"
            >
                Back to Login
            </Link>
        </section>
    );
}
