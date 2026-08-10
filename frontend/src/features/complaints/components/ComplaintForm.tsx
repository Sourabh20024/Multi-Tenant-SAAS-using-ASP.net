import { useState, useEffect } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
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
import { useAuthStore } from '@/store/auth.store';
import { complaintApi } from '../api/complaintApi';
import type { ComplaintPriority } from '../api/complaint.types';
import { propertyApi } from '@/features/property/api/propertyApi';
import { residentApi } from '@/features/resident/api/residentApi';

interface ComplaintFormProps {
    trigger: React.ReactNode;
    onSuccess?: () => void;
}

const CATEGORIES = ['Plumbing', 'Electrical', 'Housekeeping', 'Water', 'Wi-Fi/Internet', 'Others'];
const PRIORITIES: ComplaintPriority[] = ['Low', 'Medium', 'High', 'Critical'];

export function ComplaintForm({ trigger, onSuccess }: ComplaintFormProps) {
    const queryClient = useQueryClient();
    const [open, setOpen] = useState(false);
    const hasRole = useAuthStore(state => state.hasRole);
    const isTenant = hasRole('Tenant');

    const [form, setForm] = useState({
        title: '',
        description: '',
        category: 'Housekeeping',
        priority: 'Medium' as ComplaintPriority,
        propertyId: '',
        residentId: '',
    });

    const [isResidentLoading, setIsResidentLoading] = useState(false);

    // Fetch properties for property selection
    const { data: propertiesData } = useQuery({
        queryKey: ['properties-list-simple'],
        queryFn: () => propertyApi.list({ page: 1, pageSize: 100 }),
        enabled: open && !isTenant,
    });

    // Fetch all active residents for manager/owner selection
    const { data: residentsData } = useQuery({
        queryKey: ['residents-list-simple'],
        queryFn: () => residentApi.list({ page: 1, pageSize: 120 }),
        enabled: open && !isTenant,
    });

    // If tenant is logged in, auto-resolve their property id and resident id
    useEffect(() => {
        if (open && isTenant) {
            setIsResidentLoading(true);
            residentApi.me()
                .then(detail => {
                    setForm(prev => ({ ...prev, residentId: detail.id }));
                    const activeStay = detail.stays.find(s => s.isActive);
                    if (activeStay) {
                        setForm(prev => ({ ...prev, propertyId: activeStay.propertyId }));
                    } else if (detail.stays.length > 0) {
                        setForm(prev => ({ ...prev, propertyId: detail.stays[0].propertyId }));
                    }
                })
                .catch(err => {
                    console.error('Error resolving resident stays:', err);
                    toast.error('Could not auto-resolve stay details. Please contact support.');
                })
                .finally(() => {
                    setIsResidentLoading(false);
                });
        }
    }, [open, isTenant]);

    const mutation = useMutation({
        mutationFn: () => {
            const payload = {
                title: form.title,
                description: form.description,
                category: form.category,
                priority: form.priority,
                propertyId: form.propertyId,
                residentId: form.residentId || null,
            };

            return complaintApi.create(payload);
        },
        onSuccess: () => {
            toast.success('Complaint reported successfully!');
            queryClient.invalidateQueries({ queryKey: ['complaints'] });
            queryClient.invalidateQueries({ queryKey: ['complaint-dashboard'] });
            onSuccess?.();
            setOpen(false);
            setForm({
                title: '',
                description: '',
                category: 'Housekeeping',
                priority: 'Medium',
                propertyId: '',
                residentId: '',
            });
        },
        onError: (err: any) => {
            const msg = err?.response?.data?.message ?? err?.message ?? 'Failed to file complaint.';
            toast.error(msg);
        },
    });

    const handleChange = (field: keyof typeof form, value: string) =>
        setForm(prev => ({ ...prev, [field]: value }));

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        if (!form.title || !form.description || !form.category || !form.priority || !form.propertyId) {
            toast.error('Please fill in all required fields.');
            return;
        }
        mutation.mutate();
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            {trigger}
            <Dialog isDismissable className="max-w-md max-h-[90vh] overflow-y-auto">
                <DialogHeader>
                    <DialogTitle>Report a Complaint</DialogTitle>
                    <DialogDescription>
                        State your grievance in detail. The management will review and take speedy actions.
                    </DialogDescription>
                </DialogHeader>

                {isResidentLoading ? (
                    <div className="flex flex-col items-center justify-center py-8 gap-2">
                        <Loader2 className="h-8 w-8 animate-spin text-primary" />
                        <p className="text-xs font-semibold text-muted-foreground">Fetching stay details...</p>
                    </div>
                ) : (
                    <form onSubmit={handleSubmit} className="mt-2 space-y-4">
                        {/* Title */}
                        <div className="space-y-1">
                            <Label htmlFor="cf-title">Title / Short Summary *</Label>
                            <Input
                                id="cf-title"
                                placeholder="E.g., Wifi router not working, water leakage"
                                value={form.title}
                                onChange={e => handleChange('title', e.target.value)}
                                required
                            />
                        </div>

                        {/* Description */}
                        <div className="space-y-1">
                            <Label htmlFor="cf-desc">Detailed Description *</Label>
                            <Textarea
                                id="cf-desc"
                                placeholder="Describe the issue at hand, location, since when it has been happening..."
                                value={form.description}
                                onChange={e => handleChange('description', e.target.value)}
                                className="min-h-[100px]"
                                required
                            />
                        </div>

                        {/* Category & Priority */}
                        <div className="grid grid-cols-2 gap-4">
                            <div className="space-y-1">
                                <Label htmlFor="cf-category">Category *</Label>
                                <select
                                    id="cf-category"
                                    className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                                    value={form.category}
                                    onChange={e => handleChange('category', e.target.value)}
                                    required
                                >
                                    {CATEGORIES.map(cat => (
                                        <option key={cat} value={cat}>
                                            {cat}
                                        </option>
                                    ))}
                                </select>
                            </div>
                            <div className="space-y-1">
                                <Label htmlFor="cf-priority">Priority *</Label>
                                <select
                                    id="cf-priority"
                                    className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                                    value={form.priority}
                                    onChange={e => handleChange('priority', e.target.value as ComplaintPriority)}
                                    required
                                >
                                    {PRIORITIES.map(pr => (
                                        <option key={pr} value={pr}>
                                            {pr}
                                        </option>
                                    ))}
                                </select>
                            </div>
                        </div>

                        {/* For management: Select Property & Resident */}
                        {!isTenant && (
                            <>
                                <div className="space-y-1">
                                    <Label htmlFor="cf-property">Property *</Label>
                                    <select
                                        id="cf-property"
                                        className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                                        value={form.propertyId}
                                        onChange={e => handleChange('propertyId', e.target.value)}
                                        required
                                    >
                                        <option value="">Select Property</option>
                                        {propertiesData?.items && propertiesData.items.map(p => (
                                            <option key={p.id} value={p.id}>
                                                {p.name}
                                            </option>
                                        ))}
                                    </select>
                                </div>

                                <div className="space-y-1">
                                    <Label htmlFor="cf-resident">Associated Resident (Optional)</Label>
                                    <select
                                        id="cf-resident"
                                        className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                                        value={form.residentId}
                                        onChange={e => handleChange('residentId', e.target.value)}
                                    >
                                        <option value="">Walk-in / Anonymous Stay</option>
                                        {residentsData?.items && residentsData.items.map(r => (
                                            <option key={r.id} value={r.id}>
                                                {r.fullName} ({r.mobileNumber})
                                            </option>
                                        ))}
                                    </select>
                                </div>
                            </>
                        )}

                        {isTenant && (
                            <div className="bg-slate-50 dark:bg-slate-800/50 border border-slate-200 dark:border-slate-800 p-3 rounded text-xs text-muted-foreground">
                                <span className="font-bold text-foreground block mb-1">Stay Link Details:</span>
                                Your complaint will automatically be registered under your current registered property.
                            </div>
                        )}

                        <DialogFooter>
                            <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                                {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                                Submit Report
                            </Button>
                        </DialogFooter>
                    </form>
                )}
            </Dialog>
        </DialogTrigger>
    );
}
