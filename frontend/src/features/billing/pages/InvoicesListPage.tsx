import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { Receipt, Plus, Filter } from 'lucide-react';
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
import { billingApi, type InvoiceDto } from '../api/billingApi';
import type { InvoiceStatus } from '../api/billing.types';
import { CreateInvoiceDialog } from '../components/CreateInvoiceDialog';

const STATUS_META: Record<InvoiceStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline' }> = {
    Draft: { label: 'Draft', variant: 'outline' },
    Approved: { label: 'Approved', variant: 'secondary' },
    Issued: { label: 'Issued', variant: 'secondary' },
    PartiallyPaid: { label: 'Partially Paid', variant: 'default' },
    Paid: { label: 'Paid', variant: 'default' },
    Overdue: { label: 'Overdue', variant: 'destructive' },
    Cancelled: { label: 'Cancelled', variant: 'destructive' },
};

const STATUS_OPTIONS: Array<InvoiceStatus | 'All'> = ['All', 'Draft', 'Approved', 'Issued', 'PartiallyPaid', 'Paid', 'Overdue', 'Cancelled'];

export function InvoicesListPage() {
    const navigate = useNavigate();
    const [page, setPage] = useState(1);
    const [status, setStatus] = useState<InvoiceStatus | 'All'>('All');

    const { data, isLoading } = useQuery({
        queryKey: ['invoices', page, status],
        queryFn: () =>
            billingApi.listInvoices({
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
                        <Receipt className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Invoices</h1>
                        <p className="text-sm font-medium text-muted-foreground">Manage bills, rent cycles and resident invoices</p>
                    </div>
                </div>
                <CreateInvoiceDialog
                    trigger={
                        <Button className="gap-2">
                            <Plus className="h-4 w-4" />
                            Create Invoice
                        </Button>
                    }
                />
            </div>

            {/* Filters */}
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center bg-card p-4 rounded border-2 border-border shadow-[3px_3px_0px_0px_#2D2824]">
                <div className="flex items-center gap-2">
                    <Filter className="h-4 w-4 text-muted-foreground" />
                    <select
                        id="invoice-status-filter"
                        className="rounded-md border border-border px-3 py-2 text-sm bg-background font-medium text-primary select-none cursor-pointer"
                        value={status}
                        onChange={(e) => { setStatus(e.target.value as InvoiceStatus | 'All'); setPage(1); }}
                    >
                        {STATUS_OPTIONS.map(s => (
                            <option key={s} value={s}>{s === 'All' ? 'All Statuses' : STATUS_META[s as InvoiceStatus]?.label ?? s}</option>
                        ))}
                    </select>
                </div>
            </div>

            {/* Table */}
            <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                <Table aria-label="Invoices List">
                    <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                        <TableHead isRowHeader className="font-semibold text-primary">Invoice Number</TableHead>
                        <TableHead className="text-primary font-semibold">Resident</TableHead>
                        <TableHead className="text-primary font-semibold">Billing Period</TableHead>
                        <TableHead className="text-primary font-semibold">Due Date</TableHead>
                        <TableHead className="text-primary font-semibold">Total Amount</TableHead>
                        <TableHead className="text-primary font-semibold">Outstanding</TableHead>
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
                        ) : data?.items.length === 0 ? (
                            <TableRow>
                                <TableCell colSpan={8} className="py-12 text-center text-muted-foreground">
                                    No invoices found. Generate a manual invoice to get started.
                                </TableCell>
                            </TableRow>
                        ) : (
                            data?.items.map((invoice: InvoiceDto) => (
                                <TableRow
                                    key={invoice.id}
                                    className="cursor-pointer hover:bg-slate-50 dark:hover:bg-slate-800/50"
                                    onClick={() => navigate(`/app/invoices/${invoice.id}`)}
                                >
                                    <TableCell className="font-medium font-mono text-primary">{invoice.invoiceNumber}</TableCell>
                                    <TableCell>{invoice.residentName}</TableCell>
                                    <TableCell className="text-sm text-slate-600">
                                        {new Date(invoice.billingPeriodStart).toLocaleDateString()} - {new Date(invoice.billingPeriodEnd).toLocaleDateString()}
                                    </TableCell>
                                    <TableCell className="text-sm text-slate-600">
                                        {new Date(invoice.dueDate).toLocaleDateString()}
                                    </TableCell>
                                    <TableCell className="font-semibold text-primary">₹{invoice.totalAmount.toFixed(2)}</TableCell>
                                    <TableCell className="font-semibold text-destructive">₹{invoice.outstandingAmount.toFixed(2)}</TableCell>
                                    <TableCell>
                                        <Badge variant={STATUS_META[invoice.status]?.variant ?? 'outline'}>
                                            {STATUS_META[invoice.status]?.label ?? invoice.status}
                                        </Badge>
                                    </TableCell>
                                    <TableCell className="text-right" onClick={(e) => e.stopPropagation()}>
                                        <Button
                                            variant="ghost"
                                            size="sm"
                                            onPress={() => navigate(`/app/invoices/${invoice.id}`)}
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
