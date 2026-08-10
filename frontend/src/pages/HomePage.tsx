import { Link } from "react-router-dom";

export default function HomePage() {
    return (
        <div className="min-h-screen bg-background text-foreground font-sans flex flex-col items-center justify-center px-4 py-16 relative overflow-hidden">
            {/* Grid Pattern Decorative Background */}
            <div className="absolute inset-0 opacity-[0.03] pointer-events-none bg-[linear-gradient(to_right,#000_1px,transparent_1px),linear-gradient(to_bottom,#000_1px,transparent_1px)] bg-[size:4rem_4rem]"></div>

            <div className="relative z-10 max-w-3xl w-full text-center bg-card border-4 border-border p-8 sm:p-16 rounded shadow-[8px_8px_0px_0px_#2D2824] bg-radial from-card to-muted/20">
                <span className="inline-block px-3 py-1.5 border-2 border-border bg-accent text-foreground text-xs font-black uppercase tracking-wider rounded mb-6 shadow-[2px_2px_0px_0px_#2D2824]">
                    ★ Premium SaaS Management ★
                </span>

                <h1 className="text-5xl sm:text-7xl font-serif font-black italic text-primary tracking-tight leading-none mb-6">
                    PG Management Platform
                </h1>

                <p className="mt-4 max-w-lg mx-auto text-base sm:text-lg leading-relaxed text-muted-foreground font-medium border-y-2 border-border/10 py-6 my-6">
                    Welcome to the ultimate system for managing PG properties, occupants, floors, rooms, and payments. Elegant, classic, and robust.
                </p>

                <div className="mt-10 flex flex-col sm:flex-row items-center justify-center gap-4">
                    <Link
                        to="/auth/login"
                        className="inline-flex items-center justify-center px-8 py-3 rounded border-2 border-border bg-primary text-primary-foreground font-bold shadow-[4px_4px_0px_0px_#2D2824] hover:shadow-[2px_2px_0px_0px_#2D2824] hover:translate-x-[1px] hover:translate-y-[1px] active:translate-x-[2px] active:translate-y-[2px] active:shadow-none transition-all text-base w-full sm:w-auto"
                    >
                        Enter Platform
                    </Link>

                    <span className="text-xs font-semibold text-muted-foreground uppercase tracking-widest">
                        v1.0 Retro Classic
                    </span>
                </div>
            </div>
        </div>
    );
}
