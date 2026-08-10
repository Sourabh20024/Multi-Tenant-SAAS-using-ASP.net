import { useParams, useNavigate } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Check, X, CreditCard, Loader2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { toast } from 'sonner';
import { billingApi } from '../api/billingApi';
import type { InvoiceStatus } from '../api/billing.types';
import { RecordPaymentDialog } from '../components/RecordPaymentDialog';

const STATUS_META: Record<InvoiceStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline' }> = {
    Draft: { label: 'Draft', variant: 'outline' },
    Approved: { label: 'Approved', variant: 'secondary' },
    Issued: { label: 'Issued', variant: 'secondary' },
    PartiallyPaid: { label: 'Partially Paid', variant: 'default' },
    Paid: { label: 'Paid', variant: 'default' },
    Overdue: { label: 'Overdue', variant: 'destructive' },
    Cancelled: { label: 'Cancelled', variant: 'destructive' },
};

export function InvoiceDetailPage() {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();
    const queryClient = useQueryClient();

    const { data: invoice, isLoading, error } = useQuery({
        queryKey: ['invoice', id],
        queryFn: () => billingApi.getInvoiceById(id!),
        enabled: !!id,
    });

    const approveMutation = useMutation({
        mutationFn: () => billingApi.approveInvoice(id!),
        onSuccess: () => {
            toast.success('Invoice approved and issued!');
            queryClient.invalidateQueries({ queryKey: ['invoice', id] });
            queryClient.invalidateQueries({ queryKey: ['invoices'] });
        },
        onError: (err: any) => {
            const msg = err?.response?.data?.message ?? err?.message ?? 'Failed to approve invoice.';
            toast.error(msg);
        },
    });

    const cancelMutation = useMutation({
        mutationFn: () => billingApi.cancelInvoice(id!),
        onSuccess: () => {
            toast.success('Invoice cancelled!');
            queryClient.invalidateQueries({ queryKey: ['invoice', id] });
            queryClient.invalidateQueries({ queryKey: ['invoices'] });
        },
        onError: (err: any) => {
            const msg = err?.response?.data?.message ?? err?.message ?? 'Failed to cancel invoice.';
            toast.error(msg);
        },
    });

    if (isLoading) {
        return (
            <div className="flex h-64 items-center justify-center">
                <Loader2 className="h-8 w-8 animate-spin text-primary" />
            </div>
        );
    }

    if (error || !invoice) {
        return (
            <div className="p-6 text-center text-destructive">
                Invoice not found or failed to load.
            </div>
        );
    }

    const canApprove = invoice.status === 'Draft';
    const canCancel = ['Draft', 'Approved', 'Issued'].includes(invoice.status) && invoice.outstandingAmount > 0;
    const canPay = ['Issued', 'PartiallyPaid'].includes(invoice.status) && invoice.outstandingAmount > 0;

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Back Header */}
            <div className="flex items-center gap-3">
                <Button variant="ghost" size="sm" onPress={() => navigate('/app/invoices')} className="h-8 w-8 p-0">
                    <ArrowLeft className="h-4 w-4" />
                </Button>
                <div className="flex-1">
                    <div className="flex items-center gap-2">
                        <span className="font-mono text-xs font-semibold text-muted-foreground mr-1">INVOICE</span>
                        <h1 className="text-xl font-serif font-black italic text-primary">{invoice.invoiceNumber}</h1>
                        <Badge variant={STATUS_META[invoice.status]?.variant ?? 'outline'}>
                            {STATUS_META[invoice.status]?.label ?? invoice.status}
                        </Badge>
                    </div>
                </div>
            </div>

            {/* Content Split Layout */}
            <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                {/* Details card */}
                <div className="md:col-span-2 space-y-6">
                    <div className="bg-card p-6 rounded border-2 border-border shadow-[3px_3px_0px_0px_#2D2824]">
                        <h2 className="text-lg font-serif font-black italic text-primary border-b border-border/10 pb-2 mb-4">Invoice Info</h2>
                        <div className="grid grid-cols-2 gap-4 text-sm">
                            <div>
                                <p className="text-muted-foreground font-medium">Resident</p>
                                <p className="font-bold text-primary">{invoice.residentName}</p>
                            </div>
                            <div>
                                <p className="text-muted-foreground font-medium">Issue Date</p>
                                <p className="font-semibold text-primary">{new Date(invoice.issueDate).toLocaleDateString()}</p>
                            </div>
                            <div>
                                <p className="text-muted-foreground font-medium">Billing Period</p>
                                <p className="font-semibold text-primary">
                                    {new Date(invoice.billingPeriodStart).toLocaleDateString()} - {new Date(invoice.billingPeriodEnd).toLocaleDateString()}
                                </p>
                            </div>
                            <div>
                                <p className="text-muted-foreground font-medium">Due Date</p>
                                <span className={`font-semibold ${invoice.status === 'Overdue' ? 'text-destructive font-bold' : 'text-primary'}`}>
                                    {new Date(invoice.dueDate).toLocaleDateString()}
                                </span>
                            </div>
                        </div>
                    </div>

                    {/* Line Items Table */}
                    <div className="bg-card rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                        <div className="p-4 bg-slate-50 dark:bg-slate-800/30 border-b-2 border-border/10 border-solid">
                            <h3 className="font-serif font-black italic text-primary">Line Items</h3>
                        </div>
                        <table className="w-full text-left border-collapse">
                            <thead>
                                <tr className="border-b border-border/10 bg-slate-50/50 dark:bg-slate-800/10 text-xs font-semibold text-primary">
                                    <th className="p-4">Description</th>
                                    <th className="p-4">Type</th>
                                    <th className="p-4 text-right">Price</th>
                                    <th className="p-4 text-center">Qty</th>
                                    <th className="p-4 text-right">Total</th>
                                </tr>
                            </thead>
                            <tbody>
                                {invoice.items.map(item => (
                                    <tr key={item.id} className="border-b border-border/10 text-sm">
                                        <td className="p-4 font-medium text-primary">{item.description}</td>
                                        <td className="p-4 text-slate-500">{item.type}</td>
                                        <td className="p-4 text-right">₹{item.amount.toFixed(2)}</td>
                                        <td className="p-4 text-center">{item.quantity}</td>
                                        <td className="p-4 text-right font-semibold text-primary">
                                            {item.type === 'Discount' ? '-' : ''}₹{(item.amount * item.quantity).toFixed(2)}
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </div>

                {/* Summary / Sidebar actions */}
                <div className="space-y-6">
                    <div className="bg-card p-6 rounded border-2 border-border shadow-[3px_3px_0px_0px_#2D2824] space-y-4">
                        <h2 className="text-lg font-serif font-black italic text-primary border-b border-border/10 pb-2 mb-3">Amount Summary</h2>
                        <div className="space-y-2 text-sm">
                            <div className="flex justify-between">
                                <span className="text-muted-foreground font-medium">Subtotal</span>
                                <span className="text-primary font-medium">₹{invoice.subTotal.toFixed(2)}</span>
                            </div>
                            <div className="flex justify-between">
                                <span className="text-muted-foreground font-medium">Tax Surcharge</span>
                                <span className="text-primary font-medium">₹{invoice.taxAmount.toFixed(2)}</span>
                            </div>
                            <div className="flex justify-between border-t border-border/10 pt-2 text-base font-black italic font-serif">
                                <span className="text-primary">Total Amount</span>
                                <span className="text-primary font-bold">₹{invoice.totalAmount.toFixed(2)}</span>
                            </div>
                            <div className="flex justify-between border-t border-border/10 pt-2 text-base font-bold">
                                <span className="text-destructive font-serif font-black italic">Outstanding</span>
                                <span className="text-destructive font-mono font-bold">₹{invoice.outstandingAmount.toFixed(2)}</span>
                            </div>
                        </div>

                        {/* Actions */}
                        <div className="pt-4 flex flex-col gap-2 border-t border-border/10">
                            {canApprove && (
                                <Button
                                    className="w-full gap-2"
                                    isDisabled={approveMutation.isPending}
                                    onPress={() => approveMutation.mutate()}
                                >
                                    {approveMutation.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : <Check className="h-4 w-4" />}
                                    Approve & Issue
                                </Button>
                            )}

                            {canPay && (
                                <RecordPaymentDialog
                                    invoiceId={invoice.id}
                                    invoiceNumber={invoice.invoiceNumber}
                                    residentId={invoice.residentId}
                                    residentName={invoice.residentName}
                                    outstandingAmount={invoice.outstandingAmount}
                                    trigger={
                                        <Button className="w-full gap-2 decoration-0">
                                            <CreditCard className="h-4 w-4" />
                                            Record Payment
                                        </Button>
                                    }
                                />
                            )}

                            {canCancel && (
                                <Button
                                    variant="outline"
                                    className="w-full gap-2 text-destructive border-destructive hover:bg-destructive/10"
                                    isDisabled={cancelMutation.isPending}
                                    onPress={() => cancelMutation.mutate()}
                                >
                                    {cancelMutation.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : <X className="h-4 w-4" />}
                                    Cancel Invoice
                                </Button>
                            )}
                        </div>
                    </div>
                </div>
            </div>
        </div>
    );
}
