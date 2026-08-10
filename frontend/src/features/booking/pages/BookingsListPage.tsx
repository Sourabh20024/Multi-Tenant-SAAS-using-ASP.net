import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { CalendarDays, Plus, Search, Filter, AlertCircle, Clock, CheckCircle2, UserCheck } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '@/components/ui/table';
import { bookingApi } from '../api/bookingApi';
import type { BookingStatus } from '../api/booking.types';
import { BookingForm } from '../components/BookingForm';
import { propertyApi } from '@/features/property/api/propertyApi';

const STATUS_META: Record<BookingStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline' }> = {
    Pending: { label: 'Pending Approval', variant: 'outline' },
    Approved: { label: 'Approved', variant: 'default' },
    Cancelled: { label: 'Cancelled', variant: 'secondary' },
    Expired: { label: 'Expired', variant: 'secondary' },
    Rejected: { label: 'Rejected', variant: 'destructive' },
    CheckedIn: { label: 'Checked In', variant: 'secondary' },
    Waitlisted: { label: 'Waitlisted', variant: 'secondary' },
};

const STATUS_OPTIONS: Array<BookingStatus | 'All'> = ['All', 'Pending', 'Approved', 'Waitlisted', 'CheckedIn', 'Rejected', 'Cancelled'];

export function BookingsListPage() {
    const navigate = useNavigate();
    const queryClient = useQueryClient();
    const [page, setPage] = useState(1);
    const [searchTerm, setSearchTerm] = useState('');
    const [status, setStatus] = useState<BookingStatus | 'All'>('All');
    const [selectedPropertyId, setSelectedPropertyId] = useState<string>('All');

    // Fetch dashboard stats
    const { data: dashboardData } = useQuery({
        queryKey: ['booking-dashboard'],
        queryFn: () => bookingApi.getDashboard(),
    });

    // Fetch properties for property filter
    const { data: propertiesData } = useQuery({
        queryKey: ['properties-list-simple'],
        queryFn: () => propertyApi.list({ page: 1, pageSize: 100 }),
    });

    // Fetch paginated bookings
    const { data, isLoading } = useQuery({
        queryKey: ['bookings', page, searchTerm, status, selectedPropertyId],
        queryFn: () =>
            bookingApi.list({
                page,
                pageSize: 20,
                searchTerm: searchTerm || undefined,
                status: status === 'All' ? undefined : status,
                propertyId: selectedPropertyId === 'All' ? undefined : selectedPropertyId,
            }),
    });

    const formatDate = (dateStr: string) => {
        return new Date(dateStr).toLocaleDateString('en-US', {
            year: 'numeric',
            month: 'short',
            day: 'numeric',
        });
    };

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Header */}
            <div className="flex items-center justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-primary text-primary-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                        <CalendarDays className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Bookings</h1>
                        <p className="text-sm font-medium text-muted-foreground">Manage tenant inquiries, waitlists and room reservations</p>
                    </div>
                </div>
                <BookingForm
                    trigger={
                        <Button className="gap-2">
                            <Plus className="h-4 w-4" />
                            Create Booking Request
                        </Button>
                    }
                    onSuccess={() => {
                        queryClient.invalidateQueries({ queryKey: ['bookings'] });
                        queryClient.invalidateQueries({ queryKey: ['booking-dashboard'] });
                    }}
                />
            </div>

            {/* Dashboard Stats */}
            <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
                <div className="bg-card p-4 rounded border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] flex items-center justify-between">
                    <div>
                        <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Pending Bookings</p>
                        <p className="text-2xl font-black font-serif italic text-foreground mt-1">{dashboardData?.pendingCount ?? 0}</p>
                    </div>
                    <div className="h-10 w-10 bg-amber-50 text-amber-600 rounded border border-amber-200 flex items-center justify-center">
                        <Clock className="h-5 w-5" />
                    </div>
                </div>

                <div className="bg-card p-4 rounded border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] flex items-center justify-between">
                    <div>
                        <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Approved Bookings</p>
                        <p className="text-2xl font-black font-serif italic text-foreground mt-1">{dashboardData?.approvedCount ?? 0}</p>
                    </div>
                    <div className="h-10 w-10 bg-emerald-50 text-emerald-600 rounded border border-emerald-200 flex items-center justify-center">
                        <CheckCircle2 className="h-5 w-5" />
                    </div>
                </div>

                <div className="bg-card p-4 rounded border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] flex items-center justify-between">
                    <div>
                        <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Today's Check-ins</p>
                        <p className="text-2xl font-black font-serif italic text-foreground mt-1">{dashboardData?.todayCheckInsCount ?? 0}</p>
                    </div>
                    <div className="h-10 w-10 bg-blue-50 text-blue-600 rounded border border-blue-200 flex items-center justify-center">
                        <UserCheck className="h-5 w-5" />
                    </div>
                </div>

                <div className="bg-card p-4 rounded border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] flex items-center justify-between">
                    <div>
                        <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Waitlisted List</p>
                        <p className="text-2xl font-black font-serif italic text-foreground mt-1">{dashboardData?.waitlistedCount ?? 0}</p>
                    </div>
                    <div className="h-10 w-10 bg-slate-50 text-slate-600 rounded border border-slate-200 flex items-center justify-center">
                        <AlertCircle className="h-5 w-5" />
                    </div>
                </div>
            </div>

            {/* Filters */}
            <div className="flex flex-col gap-4 md:flex-row md:items-center bg-card p-4 rounded border-2 border-border shadow-[3px_3px_0px_0px_#2D2824]">
                <div className="relative flex-1">
                    <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                    <Input
                        id="booking-search"
                        placeholder="Search by name, email or mobile..."
                        value={searchTerm}
                        onChange={(e) => { setSearchTerm(e.target.value); setPage(1); }}
                        className="pl-9"
                    />
                </div>
                <div className="flex flex-wrap items-center gap-4">
                    <div className="flex items-center gap-2">
                        <Filter className="h-4 w-4 text-muted-foreground" />
                        <select
                            id="booking-property-filter"
                            className="rounded-md border border-border px-3 py-2 text-sm bg-background"
                            value={selectedPropertyId}
                            onChange={(e) => { setSelectedPropertyId(e.target.value); setPage(1); }}
                        >
                            <option value="All">All Properties</option>
                            {propertiesData?.items.map(p => (
                                <option key={p.id} value={p.id}>{p.name}</option>
                            ))}
                        </select>
                    </div>

                    <div className="flex items-center gap-2">
                        <select
                            id="booking-status-filter"
                            className="rounded-md border border-border px-3 py-2 text-sm bg-background"
                            value={status}
                            onChange={(e) => { setStatus(e.target.value as BookingStatus | 'All'); setPage(1); }}
                        >
                            {STATUS_OPTIONS.map(s => (
                                <option key={s} value={s}>
                                    {s === 'All' ? 'All Statuses' : STATUS_META[s as BookingStatus]?.label ?? s}
                                </option>
                            ))}
                        </select>
                    </div>
                </div>
            </div>

            {/* Table */}
            <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                <Table aria-label="Bookings List">
                    <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                        <TableHead isRowHeader className="font-semibold">Applicant</TableHead>
                        <TableHead>Mobile</TableHead>
                        <TableHead>Property</TableHead>
                        <TableHead>Expected Check-in</TableHead>
                        <TableHead>Reserved Bed</TableHead>
                        <TableHead>Status</TableHead>
                        <TableHead className="text-right">Actions</TableHead>
                    </TableHeader>
                    <TableBody>
                        {isLoading ? (
                            Array.from({ length: 5 }).map((_, i) => (
                                <TableRow key={i}>
                                    {Array.from({ length: 7 }).map((_, j) => (
                                        <TableCell key={j}>
                                            <div className="h-4 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                                        </TableCell>
                                    ))}
                                </TableRow>
                            ))
                        ) : data?.items.length === 0 ? (
                            <TableRow>
                                <TableCell colSpan={7} className="py-12 text-center text-muted-foreground font-medium">
                                    No bookings found. Create a booking request to get started.
                                </TableCell>
                            </TableRow>
                        ) : (
                            data?.items.map((booking) => (
                                <TableRow
                                    key={booking.id}
                                    className="cursor-pointer hover:bg-slate-50 dark:hover:bg-slate-800/50"
                                    onClick={() => navigate(`/app/bookings/${booking.id}`)}
                                >
                                    <TableCell className="font-medium">
                                        <div>
                                            <p className="font-bold">{booking.fullName}</p>
                                            <p className="text-xs text-muted-foreground">{booking.email}</p>
                                        </div>
                                    </TableCell>
                                    <TableCell className="font-mono text-sm">{booking.mobileNumber}</TableCell>
                                    <TableCell className="font-semibold text-primary">{booking.propertyName ?? '—'}</TableCell>
                                    <TableCell>{formatDate(booking.expectedCheckInDate)}</TableCell>
                                    <TableCell>
                                        {booking.bedId ? (
                                            <span className="font-mono text-xs bg-slate-100 text-slate-700 px-2 py-0.5 rounded border border-slate-200">
                                                Room {booking.roomNumber} - Bed {booking.bedLabel}
                                            </span>
                                        ) : booking.status === 'Waitlisted' ? (
                                            <span className="text-xs bg-gray-100 text-gray-600 px-2 py-0.5 rounded font-bold">
                                                Waitlist #{booking.waitlistPriority ?? '—'}
                                            </span>
                                        ) : (
                                            <span className="text-muted-foreground">—</span>
                                        )}
                                    </TableCell>
                                    <TableCell>
                                        <Badge variant={STATUS_META[booking.status]?.variant ?? 'outline'}>
                                            {STATUS_META[booking.status]?.label ?? booking.status}
                                        </Badge>
                                    </TableCell>
                                    <TableCell className="text-right">
                                        <Button
                                            variant="ghost"
                                            size="sm"
                                            onPress={() => navigate(`/app/bookings/${booking.id}`)}
                                        >
                                            Manage
                                        </Button>
                                    </TableCell>
                                </TableRow>
                            ))
                        )}
                    </TableBody>
                </Table>

                {/* Pagination */}
                {data && data.totalPages > 1 && (
                    <div className="flex items-center justify-between border-t border-border p-4">
                        <p className="text-sm text-muted-foreground">
                            Showing {(page - 1) * 20 + 1}–{Math.min(page * 20, data.totalCount)} of {data.totalCount}
                        </p>
                        <div className="flex gap-2">
                            <Button variant="outline" size="sm" isDisabled={page === 1} onPress={() => setPage(p => p - 1)}>Previous</Button>
                            <Button variant="outline" size="sm" isDisabled={page === data.totalPages} onPress={() => setPage(p => p + 1)}>Next</Button>
                        </div>
                    </div>
                )}
            </div>
        </div>
    );
}
export default BookingsListPage;
