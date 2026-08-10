import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { Users, Plus, Search, Filter } from 'lucide-react';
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
import { residentApi, type ResidentSummaryDto } from '../api/residentApi';
import type { ResidentStatus } from '../api/resident.types';
import { ResidentForm } from '../components/ResidentForm';

// ── Status badge helpers ──────────────────────────────────────────────────────
const STATUS_META: Record<ResidentStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline' }> = {
    Registered: { label: 'Registered', variant: 'outline' },
    Active: { label: 'Active', variant: 'default' },
    OnLeave: { label: 'On Leave', variant: 'secondary' },
    CheckedOut: { label: 'Checked Out', variant: 'secondary' },
    Archived: { label: 'Archived', variant: 'destructive' },
};

const STATUS_OPTIONS: Array<ResidentStatus | 'All'> = ['All', 'Registered', 'Active', 'OnLeave', 'CheckedOut', 'Archived'];

export function ResidentsListPage() {
    const navigate = useNavigate();
    const queryClient = useQueryClient();
    const [page, setPage] = useState(1);
    const [searchTerm, setSearchTerm] = useState('');
    const [status, setStatus] = useState<ResidentStatus | 'All'>('All');

    const { data, isLoading } = useQuery({
        queryKey: ['residents', page, searchTerm, status],
        queryFn: () =>
            residentApi.list({
                page,
                pageSize: 20,
                searchTerm: searchTerm || undefined,
                status: status === 'All' ? undefined : status,
            }),
    });

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Header */}
            <div className="flex items-center justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-primary text-primary-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                        <Users className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Residents</h1>
                        <p className="text-sm font-medium text-muted-foreground">Manage registrations, check-ins and check-outs</p>
                    </div>
                </div>
                <ResidentForm
                    trigger={
                        <Button className="gap-2">
                            <Plus className="h-4 w-4" />
                            Register Resident
                        </Button>
                    }
                    onSuccess={() => queryClient.invalidateQueries({ queryKey: ['residents'] })}
                />
            </div>

            {/* Filters */}
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center bg-card p-4 rounded border-2 border-border shadow-[3px_3px_0px_0px_#2D2824]">
                <div className="relative flex-1">
                    <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                    <Input
                        id="resident-search"
                        placeholder="Search by name, email or mobile..."
                        value={searchTerm}
                        onChange={(e: React.ChangeEvent<HTMLInputElement>) => { setSearchTerm(e.target.value); setPage(1); }}
                        className="pl-9"
                    />
                </div>
                <div className="flex items-center gap-2">
                    <Filter className="h-4 w-4 text-muted-foreground" />
                    <select
                        id="resident-status-filter"
                        className="rounded-md border border-border px-3 py-2 text-sm bg-background"
                        value={status}
                        onChange={(e) => { setStatus(e.target.value as ResidentStatus | 'All'); setPage(1); }}
                    >
                        {STATUS_OPTIONS.map(s => (
                            <option key={s} value={s}>{s === 'All' ? 'All Statuses' : STATUS_META[s as ResidentStatus]?.label ?? s}</option>
                        ))}
                    </select>
                </div>
            </div>

            {/* Table */}
            <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                <Table aria-label="Residents List">
                    <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                        <TableHead isRowHeader className="font-semibold">Name</TableHead>
                        <TableHead>Mobile</TableHead>
                        <TableHead>Email</TableHead>
                        <TableHead>Current Property</TableHead>
                        <TableHead>Bed</TableHead>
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
                                <TableCell colSpan={7} className="py-12 text-center text-muted-foreground">
                                    No residents found. Register your first resident to get started.
                                </TableCell>
                            </TableRow>
                        ) : (
                            data?.items.map((resident: ResidentSummaryDto) => (
                                <TableRow
                                    key={resident.id}
                                    className="cursor-pointer hover:bg-slate-50 dark:hover:bg-slate-800/50"
                                    onClick={() => navigate(`/app/residents/${resident.id}`)}
                                >
                                    <TableCell className="font-medium">{resident.fullName}</TableCell>
                                    <TableCell>{resident.mobileNumber}</TableCell>
                                    <TableCell className="text-muted-foreground">{resident.email ?? '—'}</TableCell>
                                    <TableCell>{resident.currentProperty ?? <span className="text-muted-foreground">—</span>}</TableCell>
                                    <TableCell>
                                        {resident.currentBed
                                            ? <span className="text-xs font-mono">{resident.currentRoom}/{resident.currentBed}</span>
                                            : <span className="text-muted-foreground">—</span>}
                                    </TableCell>
                                    <TableCell>
                                        <Badge variant={STATUS_META[resident.status]?.variant ?? 'outline'}>
                                            {STATUS_META[resident.status]?.label ?? resident.status}
                                        </Badge>
                                    </TableCell>
                                    <TableCell className="text-right">
                                        <Button
                                            variant="ghost"
                                            size="sm"
                                            onPress={() => navigate(`/app/residents/${resident.id}`)}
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
