import { useParams, useNavigate } from 'react-router-dom';
import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { ChevronLeft, CalendarDays, User, Mail, Phone, Clock, FileText, Loader2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Label } from '@/components/ui/label';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import {
    Dialog,
    DialogHeader,
    DialogTitle,
    DialogDescription,
    DialogFooter,
    DialogTrigger,
} from '@/components/ui/dialog';
import { toast } from 'sonner';
import { bookingApi } from '../api/bookingApi';
import { propertyApi } from '@/features/property/api/propertyApi';
import type { BookingStatus } from '../api/booking.types';
import { BookingForm } from '../components/BookingForm';

const STATUS_META: Record<BookingStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline'; colorClass: string }> = {
    Pending: { label: 'Pending Approval', variant: 'outline', colorClass: 'text-amber-600 border-amber-200 bg-amber-50' },
    Approved: { label: 'Approved & Reserved', variant: 'default', colorClass: 'text-emerald-600 border-emerald-200 bg-emerald-50' },
    Cancelled: { label: 'Cancelled', variant: 'secondary', colorClass: 'text-slate-500 border-slate-200 bg-slate-50' },
    Expired: { label: 'Expired', variant: 'secondary', colorClass: 'text-slate-400 border-slate-200 bg-slate-50' },
    Rejected: { label: 'Rejected', variant: 'destructive', colorClass: 'text-red-600 border-red-200 bg-red-50' },
    CheckedIn: { label: 'Checked In', variant: 'secondary', colorClass: 'text-blue-600 border-blue-200 bg-blue-50' },
    Waitlisted: { label: 'Waitlisted', variant: 'secondary', colorClass: 'text-indigo-600 border-indigo-200 bg-indigo-50' },
};

export function BookingDetailPage() {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();
    const queryClient = useQueryClient();

    const { data, isLoading } = useQuery({
        queryKey: ['booking', id],
        queryFn: () => bookingApi.getById(id!),
        enabled: !!id,
    });

    if (isLoading) {
        return (
            <div className="space-y-4 p-6">
                <div className="h-8 w-64 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                <div className="h-48 animate-pulse rounded-xl bg-slate-100 dark:bg-slate-850" />
            </div>
        );
    }

    if (!data) {
        return (
            <div className="flex flex-col items-center justify-center p-24 text-slate-400">
                <CalendarDays className="mb-4 h-12 w-12" />
                <p className="font-serif italic font-bold">Booking not found.</p>
                <Button variant="ghost" className="mt-4" onClick={() => navigate('/app/bookings')}>Back to Bookings</Button>
            </div>
        );
    }

    const { details, history } = data;

    const formatDate = (dateStr: string) => {
        return new Date(dateStr).toLocaleDateString('en-US', {
            year: 'numeric',
            month: 'long',
            day: 'numeric',
        });
    };

    const formatDateTime = (dateStr: string) => {
        return new Date(dateStr).toLocaleString('en-US', {
            year: 'numeric',
            month: 'short',
            day: 'numeric',
            hour: '2-digit',
            minute: '2-digit',
        });
    };

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Breadcrumb */}
            <Button variant="ghost" size="sm" className="gap-1 text-slate-500 pb-2" onClick={() => navigate('/app/bookings')}>
                <ChevronLeft className="h-4 w-4" />
                Bookings list
            </Button>

            {/* Header */}
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-slate-100 text-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                        <User className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">{details.fullName}</h1>
                        <p className="text-sm font-medium text-muted-foreground">Booking ID: <span className="font-mono text-xs font-semibold">{details.id}</span></p>
                    </div>
                </div>
                <div className="flex items-center gap-3">
                    <Badge variant={STATUS_META[details.status]?.variant ?? 'outline'} className="text-sm px-3 py-1">
                        {STATUS_META[details.status]?.label ?? details.status}
                    </Badge>
                    {(details.status === 'Pending' || details.status === 'Waitlisted') && (
                        <BookingForm
                            booking={details}
                            trigger={
                                <Button variant="outline" size="sm">
                                    Edit Details
                                </Button>
                            }
                            onSuccess={() => {
                                queryClient.invalidateQueries({ queryKey: ['booking', id] });
                                queryClient.invalidateQueries({ queryKey: ['bookings'] });
                            }}
                        />
                    )}
                </div>
            </div>

            <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
                {/* Details Section */}
                <div className="lg:col-span-2 space-y-6">
                    {/* Booking Stats Panel */}
                    <div className={`p-5 rounded-lg border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] ${STATUS_META[details.status]?.colorClass}`}>
                        <div className="flex items-start gap-3">
                            <Clock className="h-5 w-5 mt-0.5" />
                            <div>
                                <h3 className="font-bold text-sm">Status Detail</h3>
                                <p className="text-xs font-semibold mt-1">
                                    {details.status === 'Pending' && 'This request is pending bed assignment. Check availability below to approve.'}
                                    {details.status === 'Approved' && `Approved and bed reserved: Room ${details.roomNumber} - Bed ${details.bedLabel}.`}
                                    {details.status === 'Waitlisted' && `Waitlisted priority: #${details.waitlistPriority ?? '—'}. Will auto-promote if resource is freed.`}
                                    {details.status === 'CheckedIn' && `Resident stay activated on ${formatDate(details.expectedCheckInDate)}.`}
                                    {details.status === 'Rejected' && `Rejected reason: ${details.rejectionReason ?? 'None provided'}.`}
                                    {details.status === 'Cancelled' && 'Booking was cancelled by staff or customer preference.'}
                                </p>
                            </div>
                        </div>
                    </div>

                    {/* Basic Info */}
                    <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-4">
                        <h2 className="text-lg font-serif font-black italic text-primary pb-2 border-b border-border/10">Applicant Profile</h2>
                        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                            <div className="flex items-center gap-3">
                                <Phone className="h-4 w-4 text-muted-foreground" />
                                <div>
                                    <p className="text-xs text-muted-foreground font-semibold">Mobile Number</p>
                                    <p className="text-sm font-bold font-mono">{details.mobileNumber}</p>
                                </div>
                            </div>
                            <div className="flex items-center gap-3">
                                <Mail className="h-4 w-4 text-muted-foreground" />
                                <div>
                                    <p className="text-xs text-muted-foreground font-semibold">Email Address</p>
                                    <p className="text-sm font-bold">{details.email ?? '—'}</p>
                                </div>
                            </div>
                            <div className="flex items-center gap-3">
                                <CalendarDays className="h-4 w-4 text-muted-foreground" />
                                <div>
                                    <p className="text-xs text-muted-foreground font-semibold">Expected Check-in</p>
                                    <p className="text-sm font-bold">{formatDate(details.expectedCheckInDate)}</p>
                                </div>
                            </div>
                            <div className="flex items-center gap-3">
                                <FileText className="h-4 w-4 text-muted-foreground" />
                                <div>
                                    <p className="text-xs text-muted-foreground font-semibold">Preferred Property</p>
                                    <p className="text-sm font-bold text-primary">{details.propertyName ?? '—'}</p>
                                </div>
                            </div>
                        </div>

                        {details.notes && (
                            <div className="mt-4 p-3 bg-muted/30 rounded border border-border text-sm">
                                <p className="text-xs text-muted-foreground font-bold mb-1">Notes / Demands:</p>
                                <p className="font-medium text-foreground">{details.notes}</p>
                            </div>
                        )}
                    </div>

                    {/* Room Allocations / Resident Check-in actions */}
                    {(details.status === 'Pending' || details.status === 'Waitlisted') && (
                        <ChooseBedPanel bookingId={details.id} propertyId={details.propertyId} queryClient={queryClient} />
                    )}

                    {details.status === 'Approved' && (
                        <CheckInActionPanel booking={details} queryClient={queryClient} />
                    )}
                </div>

                {/* Sidebar Actions & History */}
                <div className="space-y-6">
                    {/* Management Actions */}
                    {(details.status === 'Pending' || details.status === 'Approved' || details.status === 'Waitlisted') && (
                        <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-4">
                            <h2 className="text-md font-serif font-black italic text-primary pb-2 border-b border-border/10">Actions</h2>
                            <div className="flex flex-col gap-2">
                                {(details.status === 'Pending' || details.status === 'Waitlisted') && (
                                    <RejectBookingDialog bookingId={details.id} queryClient={queryClient} />
                                )}
                                <CancelBookingDialog bookingId={details.id} queryClient={queryClient} />
                            </div>
                        </div>
                    )}

                    {/* Timeline History */}
                    <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824]">
                        <h2 className="text-md font-serif font-black italic text-primary pb-3 border-b border-border/10 mb-4">Request Logs</h2>
                        <div className="space-y-4 relative before:absolute before:left-2 before:top-2 before:bottom-2 before:w-[2px] before:bg-border">
                            {history.map((log) => (
                                <div key={log.id} className="relative pl-6 text-sm">
                                    <div className="absolute left-[3px] top-[4px] h-[10px] w-[10px] rounded-full border-2 border-border bg-background" />
                                    <div className="flex flex-wrap items-center gap-1.5 font-semibold text-xs text-muted-foreground pb-0.5">
                                        <span>Status: {STATUS_META[log.fromStatus]?.label ?? log.fromStatus}</span>
                                        <span>→</span>
                                        <span className="text-foreground">{STATUS_META[log.toStatus]?.label ?? log.toStatus}</span>
                                    </div>
                                    {log.notes && <p className="text-xs text-foreground font-medium bg-muted/20 p-2 rounded border border-border/10 mt-1">{log.notes}</p>}
                                    <p className="text-[10px] text-muted-foreground mt-1 font-mono">{formatDateTime(log.createdAt)}</p>
                                </div>
                            ))}
                        </div>
                    </div>
                </div>
            </div>
        </div>
    );
}

// ── Bed Selection Panel ──────────────────────────────────────────────────────────
function ChooseBedPanel({ bookingId, propertyId, queryClient }: { bookingId: string; propertyId: string; queryClient: any }) {
    const [selectedBedId, setSelectedBedId] = useState('');
    const [open, setOpen] = useState(false);

    const { data: beds, isLoading } = useQuery({
        queryKey: ['available-beds', propertyId],
        queryFn: () => propertyApi.getAvailableBeds(propertyId),
        enabled: open,
    });

    const mutation = useMutation({
        mutationFn: () => bookingApi.approve(bookingId, { bedId: selectedBedId }),
        onSuccess: () => {
            toast.success('Booking approved and bed reserved successfully!');
            queryClient.invalidateQueries({ queryKey: ['booking', bookingId] });
            queryClient.invalidateQueries({ queryKey: ['bookings'] });
            queryClient.invalidateQueries({ queryKey: ['booking-dashboard'] });
            setOpen(false);
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Approval failed.');
        },
    });

    const handleApprove = (e: React.FormEvent) => {
        e.preventDefault();
        if (!selectedBedId) {
            toast.error('Please select a bed for reservation.');
            return;
        }
        mutation.mutate();
    };

    return (
        <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-4">
            <h2 className="text-lg font-serif font-black italic text-primary pb-2 border-b border-border/10">Bed Assignment</h2>
            <p className="text-sm text-muted-foreground font-medium">To approve this booking, assign an available bed for the resident.</p>
            <DialogTrigger isOpen={open} onOpenChange={setOpen}>
                <Button className="w-full sm:w-auto bg-primary hover:bg-primary/90 text-primary-foreground font-medium">
                    Assign Bed & Approve
                </Button>
                <Dialog isDismissable>
                    <DialogHeader>
                        <DialogTitle>Select Room Bed</DialogTitle>
                        <DialogDescription>Choose one of the free beds in this PG property.</DialogDescription>
                    </DialogHeader>
                    <form onSubmit={handleApprove} className="space-y-4 mt-2">
                        {isLoading ? (
                            <div className="flex justify-center py-6">
                                <Loader2 className="animate-spin text-muted-foreground" />
                            </div>
                        ) : !beds || beds.length === 0 ? (
                            <div className="p-4 bg-teal-50 border border-teal-200 text-teal-800 text-sm rounded">
                                <strong>No beds available:</strong> If you approve this request, it can remain in waitlisted status. Free beds are occupied.
                            </div>
                        ) : (
                            <div className="space-y-1">
                                <Label htmlFor="select-bed">Available Beds</Label>
                                <select
                                    id="select-bed"
                                    className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                                    value={selectedBedId}
                                    onChange={e => setSelectedBedId(e.target.value)}
                                    required
                                >
                                    <option value="">Choose a bed...</option>
                                    {beds.map(b => (
                                        <option key={b.id} value={b.id}>
                                            Room {b.roomNumber} - Bed {b.bedLabel} ({b.status})
                                        </option>
                                    ))}
                                </select>
                            </div>
                        )}
                        <DialogFooter>
                            <Button type="submit" isDisabled={mutation.isPending || !selectedBedId} className="w-full sm:w-auto">
                                {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                                Confirm Reservation
                            </Button>
                        </DialogFooter>
                    </form>
                </Dialog>
            </DialogTrigger>
        </div>
    );
}

// ── Check-In Action Panel ───────────────────────────────────────────────────────
function CheckInActionPanel({ booking, queryClient }: { booking: any; queryClient: any }) {
    const [open, setOpen] = useState(false);
    const [checkInDate, setCheckInDate] = useState(new Date().toISOString().slice(0, 10));

    const mutation = useMutation({
        mutationFn: () => bookingApi.checkIn(booking.id, { checkInDate: new Date(checkInDate).toISOString() }),
        onSuccess: () => {
            toast.success('Resident checked in successfully! Stay activated.');
            queryClient.invalidateQueries({ queryKey: ['booking', booking.id] });
            queryClient.invalidateQueries({ queryKey: ['bookings'] });
            queryClient.invalidateQueries({ queryKey: ['residents'] });
            queryClient.invalidateQueries({ queryKey: ['booking-dashboard'] });
            setOpen(false);
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Check-in failed.');
        },
    });

    const handleCheckIn = (e: React.FormEvent) => {
        e.preventDefault();
        mutation.mutate();
    };

    return (
        <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-4">
            <h2 className="text-lg font-serif font-black italic text-primary pb-2 border-b border-border/10 font-bold">Resident Check-In</h2>
            <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
                <div>
                    <p className="text-sm font-medium text-foreground">Bed reserved: <strong className="font-mono text-xs bg-slate-100 text-slate-700 px-1.5 py-0.5 rounded border border-slate-200">Room {booking.roomNumber} - Bed {booking.bedLabel}</strong></p>
                    <p className="text-xs text-muted-foreground mt-1">This will activate the stay and convert them into a Resident record.</p>
                </div>
                <DialogTrigger isOpen={open} onOpenChange={setOpen}>
                    <Button className="w-full sm:w-auto bg-primary hover:bg-primary/90 text-primary-foreground font-medium">
                        Confirm Check-In
                    </Button>
                    <Dialog isDismissable>
                        <DialogHeader>
                            <DialogTitle>Activate Resident Stay</DialogTitle>
                            <DialogDescription>Confirm the date when the applicant checks into the room.</DialogDescription>
                        </DialogHeader>
                        <form onSubmit={handleCheckIn} className="space-y-4 mt-2">
                            <div className="space-y-1">
                                <Label htmlFor="cin-date">Check-in Date *</Label>
                                <Input
                                    id="cin-date"
                                    type="date"
                                    value={checkInDate}
                                    onChange={e => setCheckInDate(e.target.value)}
                                    required
                                />
                            </div>
                            <DialogFooter>
                                <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                                    {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                                    Confirm Check-in
                                </Button>
                            </DialogFooter>
                        </form>
                    </Dialog>
                </DialogTrigger>
            </div>
        </div>
    );
}

// ── Reject Dialog ───────────────────────────────────────────────────────────────
function RejectBookingDialog({ bookingId, queryClient }: { bookingId: string; queryClient: any }) {
    const [open, setOpen] = useState(false);
    const [reason, setReason] = useState('');

    const mutation = useMutation({
        mutationFn: () => bookingApi.reject(bookingId, { rejectionReason: reason }),
        onSuccess: () => {
            toast.success('Booking rejected successfully.');
            queryClient.invalidateQueries({ queryKey: ['booking', bookingId] });
            queryClient.invalidateQueries({ queryKey: ['bookings'] });
            queryClient.invalidateQueries({ queryKey: ['booking-dashboard'] });
            setOpen(false);
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Rejection failed.');
        },
    });

    const handleReject = (e: React.FormEvent) => {
        e.preventDefault();
        if (!reason) {
            toast.error('Rejection reason is required.');
            return;
        }
        mutation.mutate();
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button variant="outline" className="text-red-600 hover:text-red-700 hover:bg-red-50 border-red-200">
                Reject Inquiry
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Reject Inquiry</DialogTitle>
                    <DialogDescription>Please provide a reason. If waitlisted applicants exist, the next one will be auto-promoted.</DialogDescription>
                </DialogHeader>
                <form onSubmit={handleReject} className="space-y-4 mt-2">
                    <div className="space-y-1">
                        <Label htmlFor="rej-reason">Rejection Reason *</Label>
                        <Textarea
                            id="rej-reason"
                            placeholder="e.g. No vacancy, preferred double room unavailable, background check failed"
                            value={reason}
                            onChange={e => setReason(e.target.value)}
                            required
                        />
                    </div>
                    <DialogFooter>
                        <Button type="submit" variant="destructive" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Confirm Rejection
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}

// ── Cancel Dialog ───────────────────────────────────────────────────────────────
function CancelBookingDialog({ bookingId, queryClient }: { bookingId: string; queryClient: any }) {
    const [open, setOpen] = useState(false);
    const [reason, setReason] = useState('');

    const mutation = useMutation({
        mutationFn: () => bookingApi.cancel(bookingId, { reason }),
        onSuccess: () => {
            toast.success('Booking cancelled successfully.');
            queryClient.invalidateQueries({ queryKey: ['booking', bookingId] });
            queryClient.invalidateQueries({ queryKey: ['bookings'] });
            queryClient.invalidateQueries({ queryKey: ['booking-dashboard'] });
            setOpen(false);
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Cancellation failed.');
        },
    });

    const handleCancel = (e: React.FormEvent) => {
        e.preventDefault();
        mutation.mutate();
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button variant="outline" className="text-slate-600 border-slate-200">
                Cancel Booking
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Cancel Booking Request</DialogTitle>
                    <DialogDescription>Are you sure you want to cancel this room request? Any reserved bed will be released.</DialogDescription>
                </DialogHeader>
                <form onSubmit={handleCancel} className="space-y-4 mt-2">
                    <div className="space-y-1">
                        <Label htmlFor="can-reason">Cancellation Note (Optional)</Label>
                        <Input
                            id="can-reason"
                            placeholder="e.g. Requested by customer, plans changed"
                            value={reason}
                            onChange={e => setReason(e.target.value)}
                        />
                    </div>
                    <DialogFooter>
                        <Button type="submit" variant="outline" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Confirm Cancellation
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}
