import { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
    Users, ChevronLeft, Loader2, CalendarCheck, CalendarX,
    PhoneCall, FileText, Bed, Plus,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import {
    Dialog, DialogHeader, DialogTitle, DialogDescription, DialogFooter, DialogTrigger,
} from '@/components/ui/dialog';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { toast } from 'sonner';
import { residentApi, type ResidentDetailDto } from '../api/residentApi';
import { propertyApi } from '@/features/property/api/propertyApi';
import type { ResidentStatus } from '../api/resident.types';

const STATUS_META: Record<ResidentStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline' }> = {
    Registered: { label: 'Registered', variant: 'outline' },
    Active: { label: 'Active', variant: 'default' },
    OnLeave: { label: 'On Leave', variant: 'secondary' },
    CheckedOut: { label: 'Checked Out', variant: 'secondary' },
    Archived: { label: 'Archived', variant: 'destructive' },
};

export function ResidentDetailPage() {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();
    const queryClient = useQueryClient();

    const { data: resident, isLoading } = useQuery({
        queryKey: ['resident', id],
        queryFn: () => residentApi.getById(id!),
        enabled: !!id,
    });

    if (isLoading) {
        return (
            <div className="space-y-4 p-6">
                <div className="h-8 w-56 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                <div className="h-32 animate-pulse rounded-xl bg-slate-100 dark:bg-slate-800" />
            </div>
        );
    }

    if (!resident) {
        return (
            <div className="flex flex-col items-center justify-center p-24 text-muted-foreground">
                <Users className="mb-4 h-12 w-12" />
                <p>Resident not found.</p>
                <Button variant="ghost" className="mt-4" onClick={() => navigate('/app/residents')}>
                    Back to Residents
                </Button>
            </div>
        );
    }

    const activeStay = resident.stays.find(s => s.isActive);
    const canCheckIn = resident.status === 'Registered' || resident.status === 'CheckedOut';
    const canCheckOut = resident.status === 'Active' || resident.status === 'OnLeave';
    const statusMeta = STATUS_META[resident.status] ?? { label: resident.status, variant: 'outline' };

    const invalidate = () => queryClient.invalidateQueries({ queryKey: ['resident', id] });

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Breadcrumb */}
            <Button variant="ghost" size="sm" className="gap-1 text-muted-foreground" onClick={() => navigate('/app/residents')}>
                <ChevronLeft className="h-4 w-4" />
                Residents
            </Button>

            {/* Header */}
            <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-14 w-14 items-center justify-center rounded border-2 border-border bg-primary text-primary-foreground text-xl font-bold shadow-[2px_2px_0px_0px_#2D2824]">
                        {resident.fullName.charAt(0).toUpperCase()}
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">{resident.fullName}</h1>
                        <p className="text-sm text-muted-foreground">{resident.mobileNumber} {resident.email ? `· ${resident.email}` : ''}</p>
                    </div>
                </div>
                <div className="flex flex-wrap gap-2">
                    <Badge variant={statusMeta.variant}>{statusMeta.label}</Badge>
                    <EditResidentDialog resident={resident} onSuccess={invalidate} />
                    {canCheckIn && <CheckInDialog residentId={id!} onSuccess={invalidate} />}
                    {canCheckOut && <CheckOutDialog residentId={id!} onSuccess={invalidate} />}
                </div>
            </div>

            {/* KPI Cards */}
            <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
                {[
                    { label: 'Property', value: activeStay?.propertyName ?? '—' },
                    { label: 'Room / Bed', value: activeStay ? `${activeStay.roomNumber} / ${activeStay.bedLabel}` : '—' },
                    { label: 'Check-in', value: activeStay ? new Date(activeStay.checkInDate).toLocaleDateString('en-IN') : '—' },
                    { label: 'Total Stays', value: String(resident.stays.length) },
                ].map(({ label, value }) => (
                    <div key={label} className="rounded border-2 border-border bg-card p-4 shadow-[2px_2px_0px_0px_#2D2824]">
                        <p className="text-xs font-medium text-muted-foreground mb-1">{label}</p>
                        <p className="text-lg font-bold text-foreground">{value}</p>
                    </div>
                ))}
            </div>

            {/* Tabs */}
            <Tabs defaultSelectedKey="profile">
                <TabsList>
                    <TabsTrigger id="profile">Profile</TabsTrigger>
                    <TabsTrigger id="stays">Stay History ({resident.stays.length})</TabsTrigger>
                    <TabsTrigger id="documents">Documents ({resident.documents.length})</TabsTrigger>
                </TabsList>

                {/* Profile Tab */}
                <TabsContent id="profile" className="mt-4">
                    <div className="grid gap-6 sm:grid-cols-2">
                        {/* Personal Info */}
                        <div className="rounded border-2 border-border bg-card p-4 shadow-[2px_2px_0px_0px_#2D2824] space-y-3">
                            <h3 className="font-serif font-bold text-primary text-sm uppercase tracking-wider">Personal Information</h3>
                            <InfoRow label="Gender" value={resident.gender} />
                            <InfoRow label="Date of Birth" value={new Date(resident.dateOfBirth).toLocaleDateString('en-IN')} />
                            <InfoRow label={resident.governmentIdType} value={resident.governmentIdNumber} />
                            <InfoRow label="Address" value={resident.address} />
                            <InfoRow label="Registered" value={new Date(resident.createdAt).toLocaleDateString('en-IN')} />
                        </div>

                        {/* Emergency Contact */}
                        <div className="rounded border-2 border-border bg-card p-4 shadow-[2px_2px_0px_0px_#2D2824] space-y-3">
                            <div className="flex items-center justify-between">
                                <h3 className="font-serif font-bold text-primary text-sm uppercase tracking-wider">Emergency Contact</h3>
                                <EmergencyContactDialog residentId={id!} onSuccess={invalidate} existing={resident.emergencyContact ?? undefined} />
                            </div>
                            {resident.emergencyContact ? (
                                <>
                                    <InfoRow label="Name" value={resident.emergencyContact.name} />
                                    <InfoRow label="Relationship" value={resident.emergencyContact.relationship} />
                                    <InfoRow label="Mobile" value={resident.emergencyContact.mobileNumber} />
                                </>
                            ) : (
                                <p className="text-sm text-muted-foreground py-4 text-center">No emergency contact added yet.</p>
                            )}
                        </div>
                    </div>
                </TabsContent>

                {/* Stay History Tab */}
                <TabsContent id="stays" className="mt-4">
                    {resident.stays.length === 0 ? (
                        <div className="rounded border-2 border-dashed border-border p-12 text-center text-muted-foreground">
                            No stay records found. Check-in this resident to a bed.
                        </div>
                    ) : (
                        <div className="space-y-3">
                            {resident.stays.map(stay => (
                                <div key={stay.id} className="flex items-center justify-between rounded border-2 border-border bg-card p-4 shadow-[2px_2px_0px_0px_#2D2824]">
                                    <div className="flex items-center gap-3">
                                        <Bed className="h-5 w-5 text-primary" />
                                        <div>
                                            <p className="font-semibold text-sm">{stay.propertyName}</p>
                                            <p className="text-xs text-muted-foreground">Room {stay.roomNumber} · Bed {stay.bedLabel}</p>
                                        </div>
                                    </div>
                                    <div className="text-right text-sm">
                                        <p className="font-medium">{new Date(stay.checkInDate).toLocaleDateString('en-IN')}</p>
                                        <p className="text-xs text-muted-foreground">
                                            {stay.isActive ? <Badge variant="default">Active</Badge> : `Checked out: ${stay.checkOutDate ? new Date(stay.checkOutDate).toLocaleDateString('en-IN') : '—'}`}
                                        </p>
                                    </div>
                                </div>
                            ))}
                        </div>
                    )}
                </TabsContent>

                {/* Documents Tab */}
                <TabsContent id="documents" className="mt-4">
                    <div className="flex justify-between items-center mb-4">
                        <p className="text-sm text-muted-foreground">{resident.documents.length} document(s) on file</p>
                        <UploadDocumentDialog residentId={id!} onSuccess={invalidate} />
                    </div>
                    {resident.documents.length === 0 ? (
                        <div className="rounded border-2 border-dashed border-border p-12 text-center text-muted-foreground">
                            No documents uploaded. Use the button above to add an ID document.
                        </div>
                    ) : (
                        <div className="space-y-3">
                            {resident.documents.map(doc => (
                                <div key={doc.id} className="flex items-center justify-between rounded border-2 border-border bg-card p-4 shadow-[2px_2px_0px_0px_#2D2824]">
                                    <div className="flex items-center gap-3">
                                        <FileText className="h-5 w-5 text-primary" />
                                        <div>
                                            <p className="font-semibold text-sm">{doc.documentType}</p>
                                            <p className="text-xs text-muted-foreground">{doc.fileName}</p>
                                        </div>
                                    </div>
                                    <Badge variant={doc.verificationStatus === 'Verified' ? 'default' : 'outline'}>
                                        {doc.verificationStatus}
                                    </Badge>
                                </div>
                            ))}
                        </div>
                    )}
                </TabsContent>
            </Tabs>
        </div>
    );
}

// ── Helpers ───────────────────────────────────────────────────────────────────

function InfoRow({ label, value }: { label: string; value: string }) {
    return (
        <div className="flex justify-between text-sm">
            <span className="text-muted-foreground">{label}</span>
            <span className="font-medium text-right max-w-[60%]">{value}</span>
        </div>
    );
}

// ── Check-In Dialog ───────────────────────────────────────────────────────────

function CheckInDialog({ residentId, onSuccess }: { residentId: string; onSuccess: () => void }) {
    const [open, setOpen] = useState(false);
    const [propertyId, setPropertyId] = useState('');
    const [bedId, setBedId] = useState('');
    const [checkInDate, setCheckInDate] = useState(new Date().toISOString().split('T')[0]);

    const { data: properties } = useQuery({ queryKey: ['properties-all'], queryFn: () => propertyApi.list({ pageSize: 100 }) });
    const { data: availableBeds } = useQuery({
        queryKey: ['available-beds', propertyId],
        queryFn: () => propertyApi.getAvailableBeds(propertyId),
        enabled: !!propertyId,
    });

    const mutation = useMutation({
        mutationFn: () => residentApi.checkIn(residentId, { bedId, checkInDate }),
        onSuccess: () => { toast.success('Check-in successful!'); setOpen(false); onSuccess(); },
        onError: (err: any) => toast.error(err?.response?.data?.message ?? 'Check-in failed.'),
    });

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button size="sm" className="gap-1">
                <CalendarCheck className="h-4 w-4" /> Check In
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Check In Resident</DialogTitle>
                    <DialogDescription>Assign a bed and record the check-in date.</DialogDescription>
                </DialogHeader>
                <form onSubmit={e => { e.preventDefault(); mutation.mutate(); }} className="mt-2 space-y-4">
                    <div className="space-y-1">
                        <Label htmlFor="ci-property">Property *</Label>
                        <select id="ci-property" className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                            value={propertyId} onChange={e => { setPropertyId(e.target.value); setBedId(''); }} required>
                            <option value="">Select property...</option>
                            {(properties?.items ?? []).map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
                        </select>
                    </div>
                    <div className="space-y-1">
                        <Label htmlFor="ci-bed">Available Bed *</Label>
                        <select id="ci-bed" className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                            value={bedId} onChange={e => setBedId(e.target.value)} required disabled={!propertyId}>
                            <option value="">Select bed...</option>
                            {(availableBeds ?? []).map(b => (
                                <option key={b.id} value={b.id}>
                                    {b.roomNumber ? `Room ${b.roomNumber} - ${b.bedLabel}` : b.bedLabel}
                                </option>
                            ))}
                        </select>
                    </div>
                    <div className="space-y-1">
                        <Label htmlFor="ci-date">Check-in Date *</Label>
                        <Input id="ci-date" type="date" value={checkInDate} onChange={e => setCheckInDate(e.target.value)} required />
                    </div>
                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Confirm Check-in
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}

// ── Check-Out Dialog ──────────────────────────────────────────────────────────

function CheckOutDialog({ residentId, onSuccess }: { residentId: string; onSuccess: () => void }) {
    const [open, setOpen] = useState(false);
    const [checkOutDate, setCheckOutDate] = useState(new Date().toISOString().split('T')[0]);

    const mutation = useMutation({
        mutationFn: () => residentApi.checkOut(residentId, { checkOutDate }),
        onSuccess: () => { toast.success('Check-out successful!'); setOpen(false); onSuccess(); },
        onError: (err: any) => toast.error(err?.response?.data?.message ?? 'Check-out failed.'),
    });

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button size="sm" variant="outline" className="gap-1">
                <CalendarX className="h-4 w-4" /> Check Out
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Check Out Resident</DialogTitle>
                    <DialogDescription>Confirm the check-out date to release the bed.</DialogDescription>
                </DialogHeader>
                <form onSubmit={e => { e.preventDefault(); mutation.mutate(); }} className="mt-2 space-y-4">
                    <div className="space-y-1">
                        <Label htmlFor="co-date">Check-out Date *</Label>
                        <Input id="co-date" type="date" value={checkOutDate} onChange={e => setCheckOutDate(e.target.value)} required />
                    </div>
                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} variant="destructive" className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Confirm Check-out
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}

// ── Emergency Contact Dialog ──────────────────────────────────────────────────

interface EmergencyContactDialogProps {
    residentId: string;
    onSuccess: () => void;
    existing?: { name: string; relationship: string; mobileNumber: string };
}

function EmergencyContactDialog({ residentId, onSuccess, existing }: EmergencyContactDialogProps) {
    const [open, setOpen] = useState(false);
    const [name, setName] = useState(existing?.name ?? '');
    const [relationship, setRelationship] = useState(existing?.relationship ?? '');
    const [mobileNumber, setMobileNumber] = useState(existing?.mobileNumber ?? '');

    const mutation = useMutation({
        mutationFn: () => residentApi.addEmergencyContact(residentId, { name, relationship, mobileNumber }),
        onSuccess: () => { toast.success('Emergency contact saved!'); setOpen(false); onSuccess(); },
        onError: (err: any) => toast.error(err?.response?.data?.message ?? 'Failed to save contact.'),
    });

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button size="sm" variant="outline" className="gap-1">
                <PhoneCall className="h-3.5 w-3.5" /> {existing ? 'Update' : 'Add'}
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Emergency Contact</DialogTitle>
                    <DialogDescription>Add or update the guardian/emergency contact details.</DialogDescription>
                </DialogHeader>
                <form onSubmit={e => { e.preventDefault(); mutation.mutate(); }} className="mt-2 space-y-4">
                    <div className="space-y-1">
                        <Label htmlFor="ec-name">Name *</Label>
                        <Input id="ec-name" value={name} onChange={e => setName(e.target.value)} required />
                    </div>
                    <div className="space-y-1">
                        <Label htmlFor="ec-rel">Relationship *</Label>
                        <Input id="ec-rel" placeholder="e.g. Father, Sister" value={relationship} onChange={e => setRelationship(e.target.value)} required />
                    </div>
                    <div className="space-y-1">
                        <Label htmlFor="ec-mob">Mobile Number *</Label>
                        <Input id="ec-mob" value={mobileNumber} onChange={e => setMobileNumber(e.target.value)} required />
                    </div>
                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Save Contact
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}

// ── Upload Document Dialog ────────────────────────────────────────────────────

function UploadDocumentDialog({ residentId, onSuccess }: { residentId: string; onSuccess: () => void }) {
    const [open, setOpen] = useState(false);
    const [documentType, setDocumentType] = useState('Aadhaar');
    const [fileName, setFileName] = useState('');
    const [fileUrl, setFileUrl] = useState('');

    const DOC_OPTIONS = ['Aadhaar', 'PAN', 'Passport', 'DrivingLicense', 'VoterId', 'Other'];

    const mutation = useMutation({
        mutationFn: () => residentApi.uploadDocument(residentId, { documentType, fileName, fileUrl }),
        onSuccess: () => { toast.success('Document uploaded!'); setOpen(false); onSuccess(); setFileName(''); setFileUrl(''); },
        onError: (err: any) => toast.error(err?.response?.data?.message ?? 'Upload failed.'),
    });

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button size="sm" className="gap-1">
                <Plus className="h-4 w-4" /> Upload Document
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Upload Document</DialogTitle>
                    <DialogDescription>Add a KYC or identification document for this resident.</DialogDescription>
                </DialogHeader>
                <form onSubmit={e => { e.preventDefault(); mutation.mutate(); }} className="mt-2 space-y-4">
                    <div className="space-y-1">
                        <Label htmlFor="doc-type">Document Type *</Label>
                        <select id="doc-type" className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                            value={documentType} onChange={e => setDocumentType(e.target.value)}>
                            {DOC_OPTIONS.map(d => <option key={d} value={d}>{d}</option>)}
                        </select>
                    </div>
                    <div className="space-y-1">
                        <Label htmlFor="doc-name">File Name *</Label>
                        <Input id="doc-name" placeholder="e.g. aadhaar-front.pdf" value={fileName} onChange={e => setFileName(e.target.value)} required />
                    </div>
                    <div className="space-y-1">
                        <Label htmlFor="doc-url">File URL *</Label>
                        <Input id="doc-url" type="url" placeholder="https://..." value={fileUrl} onChange={e => setFileUrl(e.target.value)} required />
                    </div>
                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Upload Document
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}

// ── Edit Resident Dialog ──────────────────────────────────────────────────────

interface EditResidentDialogProps {
    resident: ResidentDetailDto;
    onSuccess: () => void;
}

function EditResidentDialog({ resident, onSuccess }: EditResidentDialogProps) {
    const [open, setOpen] = useState(false);
    const [form, setForm] = useState({
        fullName: resident.fullName,
        email: resident.email ?? '',
        mobileNumber: resident.mobileNumber,
        dateOfBirth: resident.dateOfBirth ? resident.dateOfBirth.split('T')[0] : '',
        gender: resident.gender,
        governmentIdType: resident.governmentIdType,
        governmentIdNumber: resident.governmentIdNumber,
        address: resident.address,
    });

    const mutation = useMutation({
        mutationFn: () =>
            residentApi.update(resident.id, {
                ...form,
                email: form.email || undefined,
            }),
        onSuccess: () => {
            toast.success('Resident profile updated successfully!');
            setOpen(false);
            onSuccess();
        },
        onError: (err: any) => {
            const msg = err?.response?.data?.message ?? err?.message ?? 'Update failed.';
            toast.error(msg);
        },
    });

    const handleChange = (field: keyof typeof form, value: string) =>
        setForm(prev => ({ ...prev, [field]: value }));

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        mutation.mutate();
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button size="sm" variant="outline">
                Edit Profile
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Edit Resident Profile</DialogTitle>
                    <DialogDescription>Update personal and identity details.</DialogDescription>
                </DialogHeader>
                <form onSubmit={handleSubmit} className="mt-2 space-y-4">
                    {/* Name & Mobile */}
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="rf-edit-name">Full Name *</Label>
                            <Input
                                id="rf-edit-name"
                                value={form.fullName}
                                onChange={e => handleChange('fullName', e.target.value)}
                                required
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="rf-edit-mobile">Mobile Number *</Label>
                            <Input
                                id="rf-edit-mobile"
                                value={form.mobileNumber}
                                onChange={e => handleChange('mobileNumber', e.target.value)}
                                required
                            />
                        </div>
                    </div>

                    {/* Email & DOB */}
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="rf-edit-email">Email</Label>
                            <Input
                                id="rf-edit-email"
                                type="email"
                                value={form.email}
                                onChange={e => handleChange('email', e.target.value)}
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="rf-edit-dob">Date of Birth *</Label>
                            <Input
                                id="rf-edit-dob"
                                type="date"
                                value={form.dateOfBirth}
                                onChange={e => handleChange('dateOfBirth', e.target.value)}
                                required
                            />
                        </div>
                    </div>

                    {/* Gender */}
                    <div className="space-y-1">
                        <Label htmlFor="rf-edit-gender">Gender *</Label>
                        <select
                            id="rf-edit-gender"
                            className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                            value={form.gender}
                            onChange={e => handleChange('gender', e.target.value)}
                        >
                            {['Male', 'Female', 'Other', 'PreferNotToSay'].map(g => <option key={g} value={g}>{g}</option>)}
                        </select>
                    </div>

                    {/* Govt ID */}
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="rf-edit-id-type">ID Type *</Label>
                            <select
                                id="rf-edit-id-type"
                                className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background"
                                value={form.governmentIdType}
                                onChange={e => handleChange('governmentIdType', e.target.value)}
                            >
                                {['Aadhaar', 'PAN', 'Passport', 'DrivingLicense', 'VoterId', 'Other'].map(d => <option key={d} value={d}>{d}</option>)}
                            </select>
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="rf-edit-id-num">ID Number *</Label>
                            <Input
                                id="rf-edit-id-num"
                                value={form.governmentIdNumber}
                                onChange={e => handleChange('governmentIdNumber', e.target.value)}
                                required
                            />
                        </div>
                    </div>

                    {/* Address */}
                    <div className="space-y-1">
                        <Label htmlFor="rf-edit-address">Address *</Label>
                        <Input
                            id="rf-edit-address"
                            value={form.address}
                            onChange={e => handleChange('address', e.target.value)}
                            required
                        />
                    </div>

                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} className="w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Save Changes
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}
