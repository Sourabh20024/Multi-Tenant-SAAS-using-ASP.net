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
import { bookingApi, type BookingDto } from '../api/bookingApi';
import { propertyApi } from '@/features/property/api/propertyApi';

interface BookingFormProps {
    booking?: BookingDto;
    trigger: React.ReactNode;
    onSuccess?: () => void;
}

export function BookingForm({ booking, trigger, onSuccess }: BookingFormProps) {
    const queryClient = useQueryClient();
    const [open, setOpen] = useState(false);
    const isEdit = !!booking;

    const [form, setForm] = useState({
        fullName: '',
        email: '',
        mobileNumber: '',
        expectedCheckInDate: '',
        propertyId: '',
        notes: '',
    });

    // Reset when modal opens/changes or booking changes
    useEffect(() => {
        if (open) {
            if (booking) {
                setForm({
                    fullName: booking.fullName,
                    email: booking.email || '',
                    mobileNumber: booking.mobileNumber,
                    expectedCheckInDate: booking.expectedCheckInDate ? booking.expectedCheckInDate.slice(0, 10) : '',
                    propertyId: booking.propertyId,
                    notes: booking.notes || '',
                });
            } else {
                setForm({
                    fullName: '',
                    email: '',
                    mobileNumber: '',
                    expectedCheckInDate: '',
                    propertyId: '',
                    notes: '',
                });
            }
        }
    }, [open, booking]);

    // Fetch properties for property selection dropdown
    const { data: propertiesData } = useQuery({
        queryKey: ['properties-list-simple'],
        queryFn: () => propertyApi.list({ page: 1, pageSize: 100 }),
        enabled: open,
    });

    const mutation = useMutation({
        mutationFn: () => {
            const payload = {
                fullName: form.fullName,
                mobileNumber: form.mobileNumber,
                email: form.email || undefined,
                expectedCheckInDate: new Date(form.expectedCheckInDate).toISOString(),
                propertyId: form.propertyId,
                notes: form.notes || undefined,
            };

            return isEdit && booking
                ? bookingApi.update(booking.id, payload)
                : bookingApi.create(payload);
        },
        onSuccess: () => {
            toast.success(isEdit ? 'Booking updated successfully!' : 'Booking created successfully!');
            queryClient.invalidateQueries({ queryKey: ['bookings'] });
            if (isEdit && booking) {
                queryClient.invalidateQueries({ queryKey: ['booking', booking.id] });
                queryClient.invalidateQueries({ queryKey: ['booking-dashboard'] });
            }
            onSuccess?.();
            setOpen(false);
        },
        onError: (err: any) => {
            const msg = err?.response?.data?.message ?? err?.message ?? 'Operation failed.';
            toast.error(msg);
        },
    });

    const handleChange = (field: keyof typeof form, value: string) =>
        setForm(prev => ({ ...prev, [field]: value }));

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        if (!form.fullName || !form.mobileNumber || !form.expectedCheckInDate || !form.propertyId) {
            toast.error('Please fill in all required fields.');
            return;
        }
        mutation.mutate();
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            {trigger}
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>{isEdit ? 'Edit Booking' : 'Create Booking Request'}</DialogTitle>
                    <DialogDescription>
                        {isEdit
                            ? 'Update applicant details and expected check-in date.'
                            : 'Enter applicants information and choose their preferred PG property.'}
                    </DialogDescription>
                </DialogHeader>
                <form onSubmit={handleSubmit} className="mt-2 space-y-4">
                    {/* Name & Mobile */}
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="bf-name">Full Name *</Label>
                            <Input
                                id="bf-name"
                                placeholder="Applicant's Name"
                                value={form.fullName}
                                onChange={e => handleChange('fullName', e.target.value)}
                                required
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="bf-mobile">Mobile Number *</Label>
                            <Input
                                id="bf-mobile"
                                placeholder="Contact number"
                                value={form.mobileNumber}
                                onChange={e => handleChange('mobileNumber', e.target.value)}
                                required
                            />
                        </div>
                    </div>

                    {/* Email & Expected Check-In Date */}
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="bf-email">Email Address</Label>
                            <Input
                                id="bf-email"
                                type="email"
                                placeholder="name@example.com"
                                value={form.email}
                                onChange={e => handleChange('email', e.target.value)}
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="bf-dob">Expected Check-In *</Label>
                            <Input
                                id="bf-dob"
                                type="date"
                                value={form.expectedCheckInDate}
                                onChange={e => handleChange('expectedCheckInDate', e.target.value)}
                                required
                            />
                        </div>
                    </div>

                    {/* Property Selection */}
                    <div className="space-y-1">
                        <Label htmlFor="bf-property">Preferred Property *</Label>
                        <select
                            id="bf-property"
                            className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                            value={form.propertyId}
                            onChange={e => handleChange('propertyId', e.target.value)}
                            required
                        >
                            <option value="">Select a PG Property</option>
                            {propertiesData?.items && propertiesData.items.map(p => (
                                <option key={p.id} value={p.id}>
                                    {p.name} ({p.city})
                                </option>
                            ))}
                        </select>
                    </div>

                    {/* Notes */}
                    <div className="space-y-1">
                        <Label htmlFor="bf-notes">Notes / Special Requests</Label>
                        <Textarea
                            id="bf-notes"
                            placeholder="Add preference notes (e.g. double sharing room, food package, floor preference)"
                            value={form.notes}
                            onChange={e => handleChange('notes', e.target.value)}
                            className="min-h-[80px]"
                        />
                    </div>

                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            {isEdit ? 'Save Changes' : 'Submit Request'}
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}
