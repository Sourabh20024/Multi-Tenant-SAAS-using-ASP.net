import { useState, useEffect } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import {
    Dialog,
    DialogHeader,
    DialogTitle,
    DialogDescription,
    DialogFooter,
    DialogTrigger,
} from '@/components/ui/dialog';
import { toast } from 'sonner';
import { paymentsApi, billingApi, type RecordPaymentPayload } from '../api/billingApi';
import { residentApi } from '../../resident/api/residentApi';

interface RecordPaymentDialogProps {
    invoiceId?: string;
    invoiceNumber?: string;
    residentId?: string;
    residentName?: string;
    outstandingAmount?: number;
    trigger: React.ReactNode;
    onSuccess?: () => void;
}

const PAYMENT_METHODS = ['Cash', 'Card', 'UPI', 'BankTransfer', 'NetBanking'];

export function RecordPaymentDialog({
    invoiceId,
    invoiceNumber,
    residentId: initialResidentId,
    residentName: initialResidentName,
    outstandingAmount,
    trigger,
    onSuccess,
}: RecordPaymentDialogProps) {
    const queryClient = useQueryClient();
    const [open, setOpen] = useState(false);

    const [residentId, setResidentId] = useState(initialResidentId || '');
    const [amount, setAmount] = useState<number>(outstandingAmount || 0);
    const [paymentMethod, setPaymentMethod] = useState<'Cash' | 'Card' | 'UPI' | 'BankTransfer' | 'NetBanking'>('Cash');
    const [transactionReference, setTransactionReference] = useState('');
    const [date, setDate] = useState(new Date().toISOString().split('T')[0]);

    // Track chosen allocations
    // If invoiceId is provided, we default to allocating the full outstandingAmount or amount to it.
    const [allocationAmount, setAllocationAmount] = useState<number>(outstandingAmount || 0);

    // Fetch active residents if not loaded
    const { data: residentsData } = useQuery({
        queryKey: ['residents-select'],
        queryFn: () => residentApi.list({ page: 1, pageSize: 100 }),
        enabled: open && !initialResidentId,
    });

    // If residentId changes (for manual payments list entry), fetch outstanding invoices for that resident
    const { data: residentInvoices } = useQuery({
        queryKey: ['resident-unpaid-invoices', residentId],
        queryFn: () => billingApi.listInvoices({ residentId: residentId || undefined, page: 1, pageSize: 50 }),
        enabled: open && !!residentId && !invoiceId,
    });

    const unpaidInvoices = residentInvoices?.items.filter(inv => inv.outstandingAmount > 0) || [];

    // State for paged allocations when resident is selected manually
    const [allocations, setAllocations] = useState<Record<string, number>>({});

    // Sync state if trigger dependencies vary
    useEffect(() => {
        if (open) {
            setResidentId(initialResidentId || '');
            setAmount(outstandingAmount || 0);
            setAllocationAmount(outstandingAmount || 0);
            setPaymentMethod('Cash');
            setTransactionReference('');
            setDate(new Date().toISOString().split('T')[0]);
            setAllocations({});
        }
    }, [open, initialResidentId, outstandingAmount]);

    const mutation = useMutation({
        mutationFn: (payload: RecordPaymentPayload) => paymentsApi.recordPayment(payload),
        onSuccess: () => {
            toast.success('Payment recorded successfully!');
            queryClient.invalidateQueries({ queryKey: ['payments'] });
            if (invoiceId) {
                queryClient.invalidateQueries({ queryKey: ['invoice', invoiceId] });
            }
            queryClient.invalidateQueries({ queryKey: ['invoices'] });
            onSuccess?.();
            setOpen(false);
        },
        onError: (err: any) => {
            const msg = err?.response?.data?.message ?? err?.message ?? 'Failed to record payment.';
            toast.error(msg);
        },
    });

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        if (!residentId) {
            toast.error('Resident is required.');
            return;
        }

        let payloadAllocations: Array<{ invoiceId: string; amount: number }> = [];

        if (invoiceId) {
            payloadAllocations.push({
                invoiceId,
                amount: allocationAmount,
            });
        } else {
            payloadAllocations = Object.entries(allocations)
                .map(([invId, amt]) => ({ invoiceId: invId, amount: amt }))
                .filter(a => a.amount > 0);

            if (payloadAllocations.length === 0) {
                toast.error('Payment must be allocated to at least one invoice.');
                return;
            }

            const totalAllocated = payloadAllocations.reduce((acc, a) => acc + a.amount, 0);
            if (totalAllocated > amount) {
                toast.error(`Allocated amount ₹${totalAllocated} exceeds payment amount ₹${amount}.`);
                return;
            }
        }

        mutation.mutate({
            residentId,
            amount,
            paymentMethod,
            transactionReference: transactionReference || undefined,
            date,
            allocations: payloadAllocations,
        });
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            {trigger}
            <Dialog isDismissable className="max-w-md max-h-[85vh] overflow-y-auto">
                <DialogHeader>
                    <DialogTitle>Record Payment</DialogTitle>
                    <DialogDescription>Log a resident payment cash receipt or online transfer.</DialogDescription>
                </DialogHeader>
                <form onSubmit={handleSubmit} className="mt-4 space-y-4">
                    {/* Resident Info or Selector */}
                    {initialResidentName ? (
                        <div className="bg-slate-50 p-3 border rounded text-sm text-primary">
                            <span className="font-semibold text-muted-foreground mr-1">Resident:</span>
                            <span className="font-bold">{initialResidentName}</span>
                        </div>
                    ) : (
                        <div className="space-y-1">
                            <Label htmlFor="rp-resident">Resident *</Label>
                            <select
                                id="rp-resident"
                                className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                                value={residentId}
                                onChange={e => {
                                    setResidentId(e.target.value);
                                    setAllocations({});
                                }}
                                required
                            >
                                <option value="">-- Select Resident --</option>
                                {residentsData?.items.map(res => (
                                    <option key={res.id} value={res.id}>
                                        {res.fullName} ({res.mobileNumber})
                                    </option>
                                ))}
                            </select>
                        </div>
                    )}

                    {/* Amount & Method */}
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="rp-amount">Amount (₹) *</Label>
                            <Input
                                id="rp-amount"
                                type="number"
                                min="0.01"
                                step="0.01"
                                value={amount}
                                onChange={e => {
                                    const val = parseFloat(e.target.value) || 0;
                                    setAmount(val);
                                    if (invoiceId) {
                                        setAllocationAmount(Math.min(val, outstandingAmount || 0));
                                    }
                                }}
                                required
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="rp-method">Payment Method *</Label>
                            <select
                                id="rp-method"
                                className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background h-10"
                                value={paymentMethod}
                                onChange={e => setPaymentMethod(e.target.value as any)}
                            >
                                {PAYMENT_METHODS.map(m => (
                                    <option key={m} value={m}>{m}</option>
                                ))}
                            </select>
                        </div>
                    </div>

                    {/* Trans ID & Date */}
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="rp-ref">Transaction Ref</Label>
                            <Input
                                id="rp-ref"
                                placeholder="Txn ID, Cheque #, etc."
                                value={transactionReference}
                                onChange={e => setTransactionReference(e.target.value)}
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="rp-date">Payment Date *</Label>
                            <Input
                                id="rp-date"
                                type="date"
                                value={date}
                                onChange={e => setDate(e.target.value)}
                                required
                            />
                        </div>
                    </div>

                    {/* Allocation Section */}
                    {invoiceId ? (
                        <div className="space-y-1 bg-slate-50/50 border p-3 rounded">
                            <Label className="text-xs">Allocating against Invoice *</Label>
                            <div className="flex items-center justify-between text-sm">
                                <span className="font-mono text-primary font-semibold">{invoiceNumber}</span>
                                <span className="font-medium text-destructive">₹{outstandingAmount?.toFixed(2)} unpaid</span>
                            </div>
                            <div className="mt-2 space-y-1">
                                <Label className="text-xs text-slate-500">Allocation Amount (₹)</Label>
                                <Input
                                    type="number"
                                    min="0.01"
                                    step="0.01"
                                    max={outstandingAmount}
                                    value={allocationAmount}
                                    onChange={e => setAllocationAmount(parseFloat(e.target.value) || 0)}
                                    required
                                />
                            </div>
                        </div>
                    ) : (
                        residentId && (
                            <div className="space-y-2 border-t pt-3">
                                <Label className="text-xs font-bold text-primary">Invoice Allocations</Label>
                                {unpaidInvoices.length === 0 ? (
                                    <p className="text-xs text-muted-foreground">No outstanding invoices for this resident.</p>
                                ) : (
                                    <div className="space-y-3 max-h-40 overflow-y-auto pr-1">
                                        {unpaidInvoices.map(inv => (
                                            <div key={inv.id} className="flex items-center justify-between gap-3 text-xs border-b pb-2">
                                                <div className="flex-1">
                                                    <p className="font-mono font-bold text-primary">{inv.invoiceNumber}</p>
                                                    <p className="text-slate-400">Due: {new Date(inv.dueDate).toLocaleDateString()} • Unpaid: ₹{inv.outstandingAmount.toFixed(2)}</p>
                                                </div>
                                                <div className="w-24 mt-2">
                                                    <Input
                                                        type="number"
                                                        placeholder="Pay ₹"
                                                        value={allocations[inv.id] || ''}
                                                        onChange={e => {
                                                            const val = parseFloat(e.target.value) || 0;
                                                            setAllocations(prev => ({
                                                                ...prev,
                                                                [inv.id]: val,
                                                            }));
                                                        }}
                                                    />
                                                </div>
                                            </div>
                                        ))}
                                    </div>
                                )}
                            </div>
                        )
                    )}

                    <DialogFooter className="pt-4 border-t-2 border-border/10">
                        <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Record Payment
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}
