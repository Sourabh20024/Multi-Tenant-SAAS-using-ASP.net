import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { CreditCard, Plus, Filter } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '@/components/ui/table';
import { paymentsApi, type PaymentDto } from '../api/billingApi';
import type { PaymentStatus } from '../api/billing.types';
import { RecordPaymentDialog } from '../components/RecordPaymentDialog';

const STATUS_META: Record<PaymentStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline' }> = {
    Initiated: { label: 'Initiated', variant: 'outline' },
    PendingVerification: { label: 'Pending', variant: 'secondary' },
    Successful: { label: 'Successful', variant: 'default' },
    Failed: { label: 'Failed', variant: 'destructive' },
    Refunded: { label: 'Refunded', variant: 'outline' },
};

const STATUS_OPTIONS: Array<PaymentStatus | 'All'> = ['All', 'Initiated', 'PendingVerification', 'Successful', 'Failed', 'Refunded'];

export function PaymentsListPage() {
    const [page, setPage] = useState(1);
    const [status, setStatus] = useState<PaymentStatus | 'All'>('All');

    const { data, isLoading } = useQuery({
        queryKey: ['payments', page, status],
        queryFn: () =>
            paymentsApi.listPayments({
                page,
                pageSize: 20,
                status: status === 'All' ? undefined : status,
            }),
    });

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Header */}
            <div className="flex items-center justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-primary text-primary-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                        <CreditCard className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Payments</h1>
                        <p className="text-sm font-medium text-muted-foreground">Log offline/online payments and track billing transactions</p>
                    </div>
                </div>
                <RecordPaymentDialog
                    trigger={
                        <Button className="gap-2">
                            <Plus className="h-4 w-4" />
                            Record Payment
                        </Button>
                    }
                />
            </div>

            {/* Filters */}
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center bg-card p-4 rounded border-2 border-border shadow-[3px_3px_0px_0px_#2D2824]">
                <div className="flex items-center gap-2">
                    <Filter className="h-4 w-4 text-muted-foreground" />
                    <select
                        id="payment-status-filter"
                        className="rounded-md border border-border px-3 py-2 text-sm bg-background font-medium text-primary select-none cursor-pointer"
                        value={status}
                        onChange={(e) => { setStatus(e.target.value as PaymentStatus | 'All'); setPage(1); }}
                    >
                        {STATUS_OPTIONS.map(s => (
                            <option key={s} value={s}>{s === 'All' ? 'All Statuses' : STATUS_META[s as PaymentStatus]?.label ?? s}</option>
                        ))}
                    </select>
                </div>
            </div>

            {/* Table */}
            <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                <Table aria-label="Payments List">
                    <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                        <TableHead isRowHeader className="font-semibold text-primary">Transaction Date</TableHead>
                        <TableHead className="text-primary font-semibold font-serif">Resident</TableHead>
                        <TableHead className="text-primary font-semibold">Amount</TableHead>
                        <TableHead className="text-primary font-semibold">Method</TableHead>
                        <TableHead className="text-primary font-semibold font-mono">Reference</TableHead>
                        <TableHead className="text-primary font-semibold">Invoice Allocations</TableHead>
                        <TableHead className="text-primary font-semibold">Status</TableHead>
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
                                    No payments recorded yet.
                                </TableCell>
                            </TableRow>
                        ) : (
                            data?.items.map((payment: PaymentDto) => (
                                <TableRow key={payment.id}>
                                    <TableCell className="font-medium text-slate-800">
                                        {new Date(payment.date).toLocaleDateString()}
                                    </TableCell>
                                    <TableCell className="font-semibold text-primary font-medium">{payment.residentName}</TableCell>
                                    <TableCell className="font-semibold text-primary">₹{payment.amount.toFixed(2)}</TableCell>
                                    <TableCell className="text-sm text-slate-600">{payment.paymentMethod}</TableCell>
                                    <TableCell className="font-mono text-sm text-slate-600">
                                        {payment.transactionReference || <span className="text-muted-foreground">—</span>}
                                    </TableCell>
                                    <TableCell className="text-xs">
                                        <div className="flex flex-col gap-1">
                                            {payment.allocations.map(alloc => (
                                                <span key={alloc.id} className="font-mono bg-slate-100 rounded px-1.5 py-0.5 w-fit border">
                                                    {alloc.invoiceNumber}: ₹{alloc.amount.toFixed(2)}
                                                </span>
                                            ))}
                                        </div>
                                    </TableCell>
                                    <TableCell>
                                        <Badge variant={STATUS_META[payment.status]?.variant ?? 'outline'}>
                                            {STATUS_META[payment.status]?.label ?? payment.status}
                                        </Badge>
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
