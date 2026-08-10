import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { AlertCircle, Plus, Search, Filter, Clock, CheckCircle2, ClipboardList, ShieldAlert } from 'lucide-react';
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
import { complaintApi } from '../api/complaintApi';
import type { ComplaintStatus, ComplaintPriority } from '../api/complaint.types';
import { ComplaintForm } from '../components/ComplaintForm';
import { propertyApi } from '@/features/property/api/propertyApi';
import { useAuthStore } from '@/store/auth.store';

const STATUS_META: Record<ComplaintStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline' }> = {
    New: { label: 'New Ticket', variant: 'outline' },
    Assigned: { label: 'Assigned', variant: 'secondary' },
    InProgress: { label: 'In Progress', variant: 'default' },
    WaitingForResident: { label: 'Waiting for Resident', variant: 'outline' },
    WaitingForVendor: { label: 'Waiting for Vendor', variant: 'outline' },
    Resolved: { label: 'Resolved', variant: 'secondary' },
    Closed: { label: 'Closed', variant: 'secondary' },
    Escalated: { label: 'Escalated', variant: 'destructive' },
};

const PRIORITY_META: Record<ComplaintPriority, { label: string; className: string }> = {
    Low: { label: 'Low', className: 'bg-slate-100 text-slate-700 border-slate-200' },
    Medium: { label: 'Medium', className: 'bg-blue-50 text-blue-700 border-blue-200' },
    High: { label: 'High', className: 'bg-amber-50 text-amber-700 border-amber-200' },
    Critical: { label: 'Critical', className: 'bg-red-100 text-red-700 border-red-300 font-bold animate-pulse' },
};

const STATUS_OPTIONS: Array<ComplaintStatus | 'All'> = [
    'All', 'New', 'Assigned', 'InProgress', 'WaitingForResident', 'WaitingForVendor', 'Resolved', 'Closed', 'Escalated'
];

export function ComplaintsListPage() {
    const navigate = useNavigate();
    const [page, setPage] = useState(1);
    const [selectedPropertyId, setSelectedPropertyId] = useState<string>('All');
    const [status, setStatus] = useState<ComplaintStatus | 'All'>('All');
    const [searchTerm, setSearchTerm] = useState('');

    const hasRole = useAuthStore(state => state.hasRole);
    const isTenant = hasRole('Tenant');

    // Fetch dashboard stats
    const { data: dashboardData } = useQuery({
        queryKey: ['complaint-dashboard', selectedPropertyId],
        queryFn: () => complaintApi.getDashboard({
            propertyId: selectedPropertyId === 'All' ? undefined : selectedPropertyId
        }),
    });

    // Fetch properties for filter
    const { data: propertiesData } = useQuery({
        queryKey: ['properties-list-simple'],
        queryFn: () => propertyApi.list({ page: 1, pageSize: 120 }),
        enabled: !isTenant,
    });

    // Fetch paginated complaints list
    const { data, isLoading } = useQuery({
        queryKey: ['complaints', page, selectedPropertyId, status, searchTerm],
        queryFn: () =>
            complaintApi.list({
                page,
                pageSize: 20,
                propertyId: selectedPropertyId === 'All' ? undefined : selectedPropertyId,
                status: status === 'All' ? undefined : status,
            }),
    });

    const formatDate = (dateStr: string) => {
        return new Date(dateStr).toLocaleDateString('en-US', {
            year: 'numeric',
            month: 'short',
            day: 'numeric',
        });
    };

    // Filter items locally for simple search filtering
    const filteredItems = data?.items.filter(item => {
        if (!searchTerm) return true;
        const term = searchTerm.toLowerCase();
        return (
            item.complaintNumber.toLowerCase().includes(term) ||
            item.title.toLowerCase().includes(term) ||
            item.category.toLowerCase().includes(term) ||
            (item.residentName && item.residentName.toLowerCase().includes(term))
        );
    }) ?? [];

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Header */}
            <div className="flex items-center justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-primary text-primary-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                        <ClipboardList className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Complaints & Grievances</h1>
                        <p className="text-sm font-medium text-muted-foreground">Raise tickets, track resolutions and manage accommodation issues</p>
                    </div>
                </div>
                <ComplaintForm
                    trigger={
                        <Button className="gap-2">
                            <Plus className="h-4 w-4" />
                            Report Complaint
                        </Button>
                    }
                />
            </div>

            {/* Dashboard Stats */}
            <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
                <div className="bg-card p-4 rounded border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] flex items-center justify-between">
                    <div>
                        <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Active Tickets</p>
                        <p className="text-2xl font-black font-serif italic text-foreground mt-1">
                            {((dashboardData?.new ?? 0) + (dashboardData?.assigned ?? 0) + (dashboardData?.inProgress ?? 0))}
                        </p>
                    </div>
                    <div className="h-10 w-10 bg-amber-50 text-amber-600 rounded border border-amber-200 flex items-center justify-center">
                        <Clock className="h-5 w-5" />
                    </div>
                </div>

                <div className="bg-card p-4 rounded border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] flex items-center justify-between">
                    <div>
                        <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Critical Tickets</p>
                        <p className="text-2xl font-black font-serif italic text-destructive mt-1">
                            {dashboardData?.critical ?? 0}
                        </p>
                    </div>
                    <div className="h-10 w-10 bg-red-50 text-red-600 rounded border border-red-200 flex items-center justify-center">
                        <ShieldAlert className="h-5 w-5" />
                    </div>
                </div>

                <div className="bg-card p-4 rounded border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] flex items-center justify-between">
                    <div>
                        <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Escalated</p>
                        <p className="text-2xl font-black font-serif italic text-amber-700 mt-1">
                            {dashboardData?.escalated ?? 0}
                        </p>
                    </div>
                    <div className="h-10 w-10 bg-orange-50 text-orange-600 rounded border border-orange-200 flex items-center justify-center">
                        <AlertCircle className="h-5 w-5" />
                    </div>
                </div>

                <div className="bg-card p-4 rounded border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] flex items-center justify-between">
                    <div>
                        <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Completed / Resolved</p>
                        <p className="text-2xl font-black font-serif italic text-green-700 mt-1">
                            {((dashboardData?.resolved ?? 0) + (dashboardData?.closed ?? 0))}
                        </p>
                    </div>
                    <div className="h-10 w-10 bg-emerald-50 text-emerald-600 rounded border border-emerald-200 flex items-center justify-center">
                        <CheckCircle2 className="h-5 w-5" />
                    </div>
                </div>
            </div>

            {/* Filters */}
            <div className="flex flex-col gap-4 md:flex-row md:items-center bg-card p-4 rounded border-2 border-border shadow-[3px_3px_0px_0px_#2D2824]">
                <div className="relative flex-1">
                    <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                    <Input
                        id="complaints-search"
                        placeholder="Search by ticket #, title, resident or category..."
                        value={searchTerm}
                        onChange={(e) => setSearchTerm(e.target.value)}
                        className="pl-9"
                    />
                </div>
                <div className="flex flex-wrap items-center gap-4">
                    {!isTenant && (
                        <div className="flex items-center gap-2">
                            <Filter className="h-4 w-4 text-muted-foreground" />
                            <select
                                id="complaints-property-filter"
                                className="rounded-md border border-border px-3 py-2 text-sm bg-background font-medium"
                                value={selectedPropertyId}
                                onChange={(e) => { setSelectedPropertyId(e.target.value); setPage(1); }}
                            >
                                <option value="All">All Properties</option>
                                {propertiesData?.items.map(p => (
                                    <option key={p.id} value={p.id}>{p.name}</option>
                                ))}
                            </select>
                        </div>
                    )}

                    <div className="flex items-center gap-2">
                        <select
                            id="complaints-status-filter"
                            className="rounded-md border border-border px-3 py-2 text-sm bg-background font-medium"
                            value={status}
                            onChange={(e) => { setStatus(e.target.value as ComplaintStatus | 'All'); setPage(1); }}
                        >
                            {STATUS_OPTIONS.map(s => (
                                <option key={s} value={s}>
                                    {s === 'All' ? 'All Statuses' : STATUS_META[s as ComplaintStatus]?.label ?? s}
                                </option>
                            ))}
                        </select>
                    </div>
                </div>
            </div>

            {/* Table */}
            <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                <Table aria-label="Complaints List">
                    <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                        <TableHead isRowHeader className="font-semibold text-primary">Ticket #</TableHead>
                        <TableHead className="text-primary font-semibold">Title & Category</TableHead>
                        <TableHead className="text-primary font-semibold">Resident</TableHead>
                        <TableHead className="text-primary font-semibold">Property</TableHead>
                        <TableHead className="text-primary font-semibold">Raised On</TableHead>
                        <TableHead className="text-primary font-semibold">Priority</TableHead>
                        <TableHead className="text-primary font-semibold">Status</TableHead>
                        <TableHead className="text-right text-primary font-semibold">Actions</TableHead>
                    </TableHeader>
                    <TableBody>
                        {isLoading ? (
                            Array.from({ length: 5 }).map((_, i) => (
                                <TableRow key={i}>
                                    {Array.from({ length: 8 }).map((_, j) => (
                                        <TableCell key={j}>
                                            <div className="h-4 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                                        </TableCell>
                                    ))}
                                </TableRow>
                            ))
                        ) : filteredItems.length === 0 ? (
                            <TableRow>
                                <TableCell colSpan={8} className="py-12 text-center text-muted-foreground font-medium">
                                    No complaints found. File a ticket to raise an issue.
                                </TableCell>
                            </TableRow>
                        ) : (
                            filteredItems.map((comp) => (
                                <TableRow
                                    key={comp.id}
                                    className="cursor-pointer hover:bg-slate-50 dark:hover:bg-slate-800/50"
                                    onClick={() => navigate(`/app/complaints/${comp.id}`)}
                                >
                                    <TableCell className="font-medium font-mono text-xs text-primary">
                                        #{comp.complaintNumber}
                                    </TableCell>
                                    <TableCell>
                                        <div>
                                            <p className="font-bold text-sm text-foreground">{comp.title}</p>
                                            <span className="inline-block text-[10px] uppercase font-bold tracking-wider px-1.5 py-0.5 mt-0.5 bg-slate-100 rounded text-slate-600 border border-slate-200">
                                                {comp.category}
                                            </span>
                                        </div>
                                    </TableCell>
                                    <TableCell className="font-semibold text-slate-800">{comp.residentName ?? '—'}</TableCell>
                                    <TableCell className="font-medium text-slate-700">{comp.propertyName}</TableCell>
                                    <TableCell className="text-sm">{formatDate(comp.createdAt)}</TableCell>
                                    <TableCell>
                                        <span className={`inline-block text-xs border rounded-full px-2.5 py-0.5 font-semibold ${PRIORITY_META[comp.priority]?.className ?? ''}`}>
                                            {PRIORITY_META[comp.priority]?.label ?? comp.priority}
                                        </span>
                                    </TableCell>
                                    <TableCell>
                                        <Badge variant={STATUS_META[comp.status]?.variant ?? 'outline'}>
                                            {STATUS_META[comp.status]?.label ?? comp.status}
                                        </Badge>
                                    </TableCell>
                                    <TableCell className="text-right">
                                        <Button
                                            variant="ghost"
                                            size="sm"
                                            onPress={() => navigate(`/app/complaints/${comp.id}`)}
                                        >
                                            View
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

export default ComplaintsListPage;
