import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2, Plus, Trash2 } from 'lucide-react';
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
import { billingApi, type CreateInvoicePayload } from '../api/billingApi';
import { residentApi } from '../../resident/api/residentApi';

interface CreateInvoiceDialogProps {
    trigger: React.ReactNode;
    onSuccess?: () => void;
}

export function CreateInvoiceDialog({ trigger, onSuccess }: CreateInvoiceDialogProps) {
    const queryClient = useQueryClient();
    const [open, setOpen] = useState(false);

    const [residentId, setResidentId] = useState('');
    const [billingPeriodStart, setBillingPeriodStart] = useState('');
    const [billingPeriodEnd, setBillingPeriodEnd] = useState('');
    const [issueDate, setIssueDate] = useState(new Date().toISOString().split('T')[0]);
    const [dueDate, setDueDate] = useState('');
    const [taxAmount, setTaxAmount] = useState<number>(0);

    const [items, setItems] = useState<Array<{ description: string; amount: number; quantity: number; type: 'Rent' | 'SecurityDeposit' | 'Utility' | 'LateFee' | 'Discount' | 'Adjustment' }>>([
        { description: 'Monthly Rent', amount: 0, quantity: 1, type: 'Rent' }
    ]);

    // Fetch active/registered residents for selection
    const { data: residentsData } = useQuery({
        queryKey: ['residents-select'],
        queryFn: () => residentApi.list({ page: 1, pageSize: 100 }),
        enabled: open,
    });

    const mutation = useMutation({
        mutationFn: (payload: CreateInvoicePayload) => billingApi.createInvoice(payload),
        onSuccess: () => {
            toast.success('Invoice created successfully!');
            queryClient.invalidateQueries({ queryKey: ['invoices'] });
            onSuccess?.();
            setOpen(false);
            // Reset form
            setResidentId('');
            setBillingPeriodStart('');
            setBillingPeriodEnd('');
            setIssueDate(new Date().toISOString().split('T')[0]);
            setDueDate('');
            setTaxAmount(0);
            setItems([{ description: 'Monthly Rent', amount: 0, quantity: 1, type: 'Rent' }]);
        },
        onError: (err: any) => {
            const msg = err?.response?.data?.message ?? err?.message ?? 'Failed to create invoice.';
            toast.error(msg);
        },
    });

    const handleAddItem = () => {
        setItems(prev => [...prev, { description: '', amount: 0, quantity: 1, type: 'Utility' }]);
    };

    const handleRemoveItem = (index: number) => {
        if (items.length === 1) return;
        setItems(prev => prev.filter((_, i) => i !== index));
    };

    const handleItemChange = (index: number, field: string, value: any) => {
        setItems(prev => prev.map((item, i) => {
            if (i === index) {
                return { ...item, [field]: value };
            }
            return item;
        }));
    };

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        if (!residentId) {
            toast.error('Please select a resident.');
            return;
        }

        mutation.mutate({
            residentId,
            billingPeriodStart,
            billingPeriodEnd,
            issueDate,
            dueDate,
            taxAmount,
            items,
        });
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            {trigger}
            <Dialog isDismissable className="max-w-2xl max-h-[85vh] overflow-y-auto">
                <DialogHeader>
                    <DialogTitle>Create Manual Invoice</DialogTitle>
                    <DialogDescription>Generate an invoice with custom charges for a resident.</DialogDescription>
                </DialogHeader>
                <form onSubmit={handleSubmit} className="mt-4 space-y-4">
                    {/* Resident Select */}
                    <div className="space-y-1">
                        <Label htmlFor="ci-resident">Resident *</Label>
                        <select
                            id="ci-resident"
                            className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                            value={residentId}
                            onChange={e => setResidentId(e.target.value)}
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

                    {/* Dates Grid */}
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="ci-period-start">Billing Period Start *</Label>
                            <Input
                                id="ci-period-start"
                                type="date"
                                value={billingPeriodStart}
                                onChange={e => setBillingPeriodStart(e.target.value)}
                                required
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="ci-period-end">Billing Period End *</Label>
                            <Input
                                id="ci-period-end"
                                type="date"
                                value={billingPeriodEnd}
                                onChange={e => setBillingPeriodEnd(e.target.value)}
                                required
                            />
                        </div>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="ci-issue">Issue Date *</Label>
                            <Input
                                id="ci-issue"
                                type="date"
                                value={issueDate}
                                onChange={e => setIssueDate(e.target.value)}
                                required
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="ci-due">Due Date *</Label>
                            <Input
                                id="ci-due"
                                type="date"
                                value={dueDate}
                                onChange={e => setDueDate(e.target.value)}
                                required
                            />
                        </div>
                    </div>

                    {/* Tax Amount */}
                    <div className="space-y-1">
                        <Label htmlFor="ci-tax">Tax Surcharges (₹)</Label>
                        <Input
                            id="ci-tax"
                            type="number"
                            min="0"
                            step="0.01"
                            value={taxAmount}
                            onChange={e => setTaxAmount(parseFloat(e.target.value) || 0)}
                        />
                    </div>

                    {/* Items Section */}
                    <div className="space-y-3 pt-2 border-t-2 border-border/10">
                        <div className="flex items-center justify-between">
                            <h3 className="text-sm font-bold text-primary font-serif">Line Items</h3>
                            <Button type="button" variant="outline" size="sm" onPress={handleAddItem} className="gap-1 decoration-0">
                                <Plus className="h-3 w-3" /> Add Item
                            </Button>
                        </div>

                        <div className="space-y-3">
                            {items.map((item, index) => (
                                <div key={index} className="flex gap-2 items-end border p-3 rounded bg-slate-50/50">
                                    <div className="flex-1 space-y-1">
                                        <Label className="text-xs">Description</Label>
                                        <Input
                                            value={item.description}
                                            onChange={e => handleItemChange(index, 'description', e.target.value)}
                                            placeholder="Rent, Electricity, etc."
                                            required
                                        />
                                    </div>
                                    <div className="w-24 space-y-1">
                                        <Label className="text-xs">Amount (₹)</Label>
                                        <Input
                                            type="number"
                                            min="0"
                                            step="0.01"
                                            value={item.amount}
                                            onChange={e => handleItemChange(index, 'amount', parseFloat(e.target.value) || 0)}
                                            required
                                        />
                                    </div>
                                    <div className="w-16 space-y-1">
                                        <Label className="text-xs">Qty</Label>
                                        <Input
                                            type="number"
                                            min="1"
                                            value={item.quantity}
                                            onChange={e => handleItemChange(index, 'quantity', parseInt(e.target.value) || 1)}
                                            required
                                        />
                                    </div>
                                    <div className="w-28 space-y-1">
                                        <Label className="text-xs">Type</Label>
                                        <select
                                            className="w-full rounded-md border border-border px-2 py-2 text-xs bg-background h-9"
                                            value={item.type}
                                            onChange={e => handleItemChange(index, 'type', e.target.value)}
                                        >
                                            <option value="Rent">Rent</option>
                                            <option value="SecurityDeposit">Deposit</option>
                                            <option value="Utility">Utility</option>
                                            <option value="LateFee">Late Fee</option>
                                            <option value="Discount">Discount</option>
                                            <option value="Adjustment">Adjustment</option>
                                        </select>
                                    </div>
                                    <Button
                                        type="button"
                                        variant="ghost"
                                        className="text-destructive h-9 w-9 p-0"
                                        isDisabled={items.length === 1}
                                        onPress={() => handleRemoveItem(index)}
                                    >
                                        <Trash2 className="h-4 w-4" />
                                    </Button>
                                </div>
                            ))}
                        </div>
                    </div>

                    <DialogFooter className="pt-4 border-t-2 border-border/10">
                        <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Create Invoice
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}
