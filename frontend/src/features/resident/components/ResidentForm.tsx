import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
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
import { residentApi, type RegisterResidentPayload } from '../api/residentApi';

interface ResidentFormProps {
    trigger: React.ReactNode;
    onSuccess?: () => void;
}

const GENDER_OPTIONS = ['Male', 'Female', 'Other', 'PreferNotToSay'];
const DOC_OPTIONS = ['Aadhaar', 'PAN', 'Passport', 'DrivingLicense', 'VoterId', 'Other'];

export function ResidentForm({ trigger, onSuccess }: ResidentFormProps) {
    const queryClient = useQueryClient();
    const [open, setOpen] = useState(false);
    const [form, setForm] = useState<Omit<RegisterResidentPayload, ''>>({
        fullName: '',
        email: '',
        mobileNumber: '',
        dateOfBirth: '',
        gender: 'Male',
        governmentIdType: 'Aadhaar',
        governmentIdNumber: '',
        address: '',
    });
    const [createdCredentials, setCreatedCredentials] = useState<{ email: string; temporaryPassword?: string } | null>(null);

    const mutation = useMutation({
        mutationFn: () =>
            residentApi.register({
                ...form,
                email: form.email || undefined,
            }),
        onSuccess: (data) => {
            toast.success('Resident registered successfully!');
            queryClient.invalidateQueries({ queryKey: ['residents'] });
            onSuccess?.();
            setForm({
                fullName: '',
                email: '',
                mobileNumber: '',
                dateOfBirth: '',
                gender: 'Male',
                governmentIdType: 'Aadhaar',
                governmentIdNumber: '',
                address: '',
            });
            if (data.email) {
                setCreatedCredentials({
                    email: data.email,
                    temporaryPassword: data.temporaryPassword,
                });
            } else {
                setOpen(false);
            }
        },
        onError: (err: any) => {
            const msg = err?.response?.data?.message ?? err?.message ?? 'Registration failed.';
            toast.error(msg);
        },
    });

    const handleChange = (field: keyof typeof form, value: string) =>
        setForm(prev => ({ ...prev, [field]: value }));

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        mutation.mutate();
    };

    const handleOpenChange = (newOpen: boolean) => {
        setOpen(newOpen);
        if (!newOpen) {
            setCreatedCredentials(null);
        }
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={handleOpenChange}>
            {trigger}
            <Dialog isDismissable={!createdCredentials}>
                <DialogHeader>
                    <DialogTitle>{createdCredentials ? 'Resident Registered' : 'Register Resident'}</DialogTitle>
                    <DialogDescription>
                        {createdCredentials
                            ? "Here are the temporary credentials for the resident to log in and set their profile."
                            : "Fill in the resident's personal and identity details."}
                    </DialogDescription>
                </DialogHeader>
                {createdCredentials ? (
                    <div className="mt-4 space-y-4">
                        <div className="p-4 bg-slate-50 dark:bg-slate-800/50 border-2 border-border rounded-md space-y-2 font-mono text-sm">
                            <div className="flex justify-between items-center">
                                <span className="font-semibold text-muted-foreground mr-2">Email (Username):</span>
                                <span className="font-bold">{createdCredentials.email}</span>
                            </div>
                            {createdCredentials.temporaryPassword && (
                                <div className="flex justify-between items-center border-t border-border/40 pt-2">
                                    <span className="font-semibold text-muted-foreground mr-2">Temp Password:</span>
                                    <span className="px-2 py-0.5 bg-yellow-500/20 text-yellow-700 dark:text-yellow-400 font-bold border border-yellow-500/30 rounded">{createdCredentials.temporaryPassword}</span>
                                </div>
                            )}
                        </div>
                        <Button
                            className="w-full bg-primary text-primary-foreground hover:bg-primary/95"
                            onPress={() => {
                                setCreatedCredentials(null);
                                setOpen(false);
                            }}
                        >
                            Done
                        </Button>
                    </div>
                ) : (
                    <form onSubmit={handleSubmit} className="mt-2 space-y-4">
                        {/* Name & Mobile */}
                        <div className="grid grid-cols-2 gap-4">
                            <div className="space-y-1">
                                <Label htmlFor="rf-name">Full Name *</Label>
                                <Input
                                    id="rf-name"
                                    placeholder="e.g. Ravi Kumar"
                                    value={form.fullName}
                                    onChange={e => handleChange('fullName', e.target.value)}
                                    required
                                />
                            </div>
                            <div className="space-y-1">
                                <Label htmlFor="rf-mobile">Mobile Number *</Label>
                                <Input
                                    id="rf-mobile"
                                    placeholder="e.g. 9876543210"
                                    value={form.mobileNumber}
                                    onChange={e => handleChange('mobileNumber', e.target.value)}
                                    required
                                />
                            </div>
                        </div>

                        {/* Email & DOB */}
                        <div className="grid grid-cols-2 gap-4">
                            <div className="space-y-1">
                                <Label htmlFor="rf-email">Email *</Label>
                                <Input
                                    id="rf-email"
                                    type="email"
                                    placeholder="ravi@example.com"
                                    value={form.email}
                                    onChange={e => handleChange('email', e.target.value)}
                                    required
                                />
                            </div>
                            <div className="space-y-1">
                                <Label htmlFor="rf-dob">Date of Birth *</Label>
                                <Input
                                    id="rf-dob"
                                    type="date"
                                    value={form.dateOfBirth}
                                    onChange={e => handleChange('dateOfBirth', e.target.value)}
                                    required
                                />
                            </div>
                        </div>

                        {/* Gender */}
                        <div className="space-y-1">
                            <Label htmlFor="rf-gender">Gender *</Label>
                            <select
                                id="rf-gender"
                                className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                                value={form.gender}
                                onChange={e => handleChange('gender', e.target.value)}
                            >
                                {GENDER_OPTIONS.map(g => <option key={g} value={g}>{g}</option>)}
                            </select>
                        </div>

                        {/* Govt ID */}
                        <div className="grid grid-cols-2 gap-4">
                            <div className="space-y-1">
                                <Label htmlFor="rf-id-type">ID Type *</Label>
                                <select
                                    id="rf-id-type"
                                    className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                                    value={form.governmentIdType}
                                    onChange={e => handleChange('governmentIdType', e.target.value)}
                                >
                                    {DOC_OPTIONS.map(d => <option key={d} value={d}>{d}</option>)}
                                </select>
                            </div>
                            <div className="space-y-1">
                                <Label htmlFor="rf-id-num">ID Number *</Label>
                                <Input
                                    id="rf-id-num"
                                    placeholder="ID number"
                                    value={form.governmentIdNumber}
                                    onChange={e => handleChange('governmentIdNumber', e.target.value)}
                                    required
                                />
                            </div>
                        </div>

                        {/* Address */}
                        <div className="space-y-1">
                            <Label htmlFor="rf-address">Address *</Label>
                            <Input
                                id="rf-address"
                                placeholder="Full residential address"
                                value={form.address}
                                onChange={e => handleChange('address', e.target.value)}
                                required
                            />
                        </div>

                        <DialogFooter>
                            <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                                {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                                Register Resident
                            </Button>
                        </DialogFooter>
                    </form>
                )}
            </Dialog>
        </DialogTrigger>
    );
}
