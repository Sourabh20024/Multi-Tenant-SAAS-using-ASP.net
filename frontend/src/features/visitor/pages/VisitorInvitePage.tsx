import { useState, useEffect } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
    Users, Plus, Calendar, Phone, CheckCircle2, Clock, XCircle, AlertTriangle
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { visitorApi, type VisitorVisitDto, type VisitStatus, type DocumentType, type RegisterVisitorPayload } from '../api/visitorApi';
import { propertyApi } from '@/features/property/api/propertyApi';
import { residentApi } from '@/features/resident/api/residentApi';
import { useAuthStore } from '@/store/auth.store';

const STATUS_META: Record<VisitStatus, { label: string; icon: React.ReactNode; cls: string }> = {
    PendingApproval: { label: 'Pending', icon: <Clock className="h-3 w-3" />, cls: 'bg-amber-50 border-amber-300 text-amber-700' },
    Approved: { label: 'Approved', icon: <CheckCircle2 className="h-3 w-3" />, cls: 'bg-emerald-50 border-emerald-300 text-emerald-700' },
    CheckedIn: { label: 'Checked In', icon: <CheckCircle2 className="h-3 w-3" />, cls: 'bg-blue-50 border-blue-300 text-blue-700' },
    CheckedOut: { label: 'Checked Out', icon: <CheckCircle2 className="h-3 w-3" />, cls: 'bg-slate-100 border-slate-300 text-slate-600' },
    Rejected: { label: 'Rejected', icon: <XCircle className="h-3 w-3" />, cls: 'bg-red-50 border-red-300 text-red-700' },
    Expired: { label: 'Expired', icon: <AlertTriangle className="h-3 w-3" />, cls: 'bg-gray-100 border-gray-300 text-gray-600' },
};

const GOV_ID_TYPES: DocumentType[] = ['Aadhaar', 'PAN', 'Passport', 'DrivingLicense', 'CollegeId', 'EmployeeId', 'Other'];

function VisitorPassCard({ visit }: { visit: VisitorVisitDto }) {
    if (!visit.pass) return null;
    const isExpired = new Date(visit.pass.expireAt) < new Date();
    return (
        <div className="mt-3 bg-amber-50 border-2 border-amber-400 rounded p-3 shadow-[2px_2px_0px_0px_#D97706]">
            <p className="text-xs font-bold uppercase tracking-wider text-amber-700 mb-1">🎫 Visitor Pass</p>
            <div className="flex items-center gap-3">
                <span className="font-mono text-2xl font-black tracking-[0.3em] text-amber-900">
                    {visit.pass.passCode}
                </span>
                {visit.pass.isUsed && (
                    <span className="text-xs bg-green-100 border border-green-400 text-green-700 px-2 py-0.5 rounded font-bold">USED</span>
                )}
                {isExpired && !visit.pass.isUsed && (
                    <span className="text-xs bg-red-100 border border-red-400 text-red-700 px-2 py-0.5 rounded font-bold">EXPIRED</span>
                )}
            </div>
            <p className="text-xs text-amber-600 mt-1">
                Valid until: {new Date(visit.pass.expireAt).toLocaleString()}
            </p>
            <p className="text-xs text-amber-500 mt-1">Share this 6-digit code with security desk for check-in.</p>
        </div>
    );
}

export function VisitorInvitePage() {
    const queryClient = useQueryClient();
    const [showInviteForm, setShowInviteForm] = useState(false);
    const [statusFilter, setStatusFilter] = useState<VisitStatus | 'All'>('All');

    const hasRole = useAuthStore(s => s.hasRole);
    const isTenant = hasRole('Tenant');

    const { data: profile } = useQuery({
        queryKey: ['my-resident-profile'],
        queryFn: () => residentApi.me(),
        enabled: isTenant,
    });

    const activeStay = profile?.stays?.find((s: any) => s.isActive);

    // Default to resident's own visits
    const { data, isLoading } = useQuery({
        queryKey: ['visitor-visits', statusFilter],
        queryFn: () => visitorApi.listVisits({
            page: 1, pageSize: 50,
            status: statusFilter === 'All' ? undefined : statusFilter,
        }),
    });

    const { data: propertiesData } = useQuery({
        queryKey: ['properties-simple'],
        queryFn: () => propertyApi.list({ page: 1, pageSize: 50 }),
        enabled: !isTenant,
    });

    const [form, setForm] = useState<RegisterVisitorPayload>({
        fullName: '', mobileNumber: '', govtIdType: 'Aadhaar', govtIdNumber: '',
        residentId: '', propertyId: '', visitDate: '', purpose: '',
    });

    // Populate propertyId and residentId for Tenant users
    useEffect(() => {
        if (isTenant) {
            if (activeStay) {
                setForm(p => ({
                    ...p,
                    propertyId: activeStay.propertyId,
                    residentId: activeStay.residentId || profile?.id || '',
                }));
            } else if (profile?.id) {
                setForm(p => ({
                    ...p,
                    residentId: profile.id,
                }));
            }
        }
    }, [isTenant, activeStay, profile, showInviteForm]);

    const [formError, setFormError] = useState('');

    const registerMutation = useMutation({
        mutationFn: visitorApi.registerVisit,
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['visitor-visits'] });
            setShowInviteForm(false);
            setForm({ fullName: '', mobileNumber: '', govtIdType: 'Aadhaar', govtIdNumber: '', residentId: '', propertyId: '', visitDate: '', purpose: '' });
            setFormError('');
        },
        onError: (e: any) => setFormError(e?.response?.data?.message || 'Failed to register visit.'),
    });

    const approveMutation = useMutation({
        mutationFn: visitorApi.approveVisit,
        onSuccess: () => queryClient.invalidateQueries({ queryKey: ['visitor-visits'] }),
    });

    const rejectMutation = useMutation({
        mutationFn: ({ id, reason }: { id: string; reason: string }) => visitorApi.rejectVisit(id, { reason }),
        onSuccess: () => queryClient.invalidateQueries({ queryKey: ['visitor-visits'] }),
    });

    const formatDate = (d: string) => new Date(d).toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric' });

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        if (!form.fullName || !form.mobileNumber || !form.govtIdNumber || !form.propertyId || !form.visitDate || !form.purpose || !form.residentId) {
            setFormError('All fields are required.');
            return;
        }
        setFormError('');
        registerMutation.mutate(form);
    };

    const visits = data?.items ?? [];

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Header */}
            <div className="flex items-center justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-primary text-primary-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                        <Users className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Guest Portal</h1>
                        <p className="text-sm font-medium text-muted-foreground">Invite guests, manage passes and track visits</p>
                    </div>
                </div>
                <Button className="gap-2" onPress={() => setShowInviteForm(true)}>
                    <Plus className="h-4 w-4" />
                    Invite Guest
                </Button>
            </div>

            {/* Stats row */}
            <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
                {(['All', 'PendingApproval', 'Approved', 'CheckedIn'] as const).map((s) => {
                    const count = s === 'All' ? visits.length : visits.filter(v => v.status === s).length;
                    const meta = s === 'All' ? null : STATUS_META[s];
                    return (
                        <button
                            key={s}
                            onClick={() => setStatusFilter(s)}
                            className={`text-left p-4 rounded border-2 shadow-[2px_2px_0px_0px_#2D2824] transition-all ${statusFilter === s ? 'border-primary bg-primary/5' : 'border-border bg-card hover:shadow-[3px_3px_0px_0px_#2D2824]'
                                }`}
                        >
                            <p className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1">
                                {s === 'All' ? 'All Visits' : meta?.label}
                            </p>
                            <p className="text-2xl font-black font-serif italic text-foreground">{count}</p>
                        </button>
                    );
                })}
            </div>

            {/* Invite Form Dialog */}
            {showInviteForm && (
                <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-sm p-4">
                    <div className="bg-card border-2 border-border shadow-[6px_6px_0px_0px_#2D2824] rounded-lg w-full max-w-lg overflow-y-auto max-h-[90vh]">
                        <div className="p-6">
                            <h2 className="text-xl font-serif font-black italic text-primary mb-5">Invite a Guest</h2>
                            <form onSubmit={handleSubmit} className="space-y-4">
                                <div className="grid grid-cols-2 gap-3">
                                    <div className="col-span-2">
                                        <label className="block text-xs font-bold text-muted-foreground uppercase tracking-wider mb-1">Visitor Full Name *</label>
                                        <Input id="visitor-fullname" value={form.fullName} onChange={e => setForm(p => ({ ...p, fullName: e.target.value }))} placeholder="e.g. Ramesh Sharma" required />
                                    </div>
                                    <div>
                                        <label className="block text-xs font-bold text-muted-foreground uppercase tracking-wider mb-1">Mobile Number *</label>
                                        <Input id="visitor-mobile" value={form.mobileNumber} onChange={e => setForm(p => ({ ...p, mobileNumber: e.target.value }))} placeholder="+91 9876543210" required />
                                    </div>
                                    <div>
                                        <label className="block text-xs font-bold text-muted-foreground uppercase tracking-wider mb-1">ID Type *</label>
                                        <select
                                            id="visitor-govid-type"
                                            className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background font-medium"
                                            value={form.govtIdType}
                                            onChange={e => setForm(p => ({ ...p, govtIdType: e.target.value as DocumentType }))}
                                        >
                                            {GOV_ID_TYPES.map(t => <option key={t} value={t}>{t}</option>)}
                                        </select>
                                    </div>
                                    <div className="col-span-2">
                                        <label className="block text-xs font-bold text-muted-foreground uppercase tracking-wider mb-1">Gov't ID Number *</label>
                                        <Input id="visitor-govid-number" value={form.govtIdNumber} onChange={e => setForm(p => ({ ...p, govtIdNumber: e.target.value }))} placeholder="ID document number" required />
                                    </div>
                                    <div>
                                        <label className="block text-xs font-bold text-muted-foreground uppercase tracking-wider mb-1">Property *</label>
                                        {isTenant ? (
                                            <div className="w-full rounded-md border border-border px-3 py-2 text-sm bg-slate-50 font-bold text-slate-800 shadow-inner">
                                                {activeStay?.propertyName || 'Loading current PG...'}
                                            </div>
                                        ) : (
                                            <select
                                                id="visitor-property"
                                                className="w-full rounded-md border border-border px-3 py-2 text-sm bg-background font-medium"
                                                value={form.propertyId}
                                                onChange={e => setForm(p => ({ ...p, propertyId: e.target.value }))}
                                                required
                                            >
                                                <option value="">Select property...</option>
                                                {propertiesData?.items.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
                                            </select>
                                        )}
                                    </div>
                                    <div>
                                        <label className="block text-xs font-bold text-muted-foreground uppercase tracking-wider mb-1">Visit Date *</label>
                                        <Input id="visitor-date" type="date" value={form.visitDate} onChange={e => setForm(p => ({ ...p, visitDate: e.target.value }))} required min={new Date().toISOString().split('T')[0]} />
                                    </div>
                                    {!isTenant && (
                                        <div className="col-span-2">
                                            <label className="block text-xs font-bold text-muted-foreground uppercase tracking-wider mb-1">Resident ID (your ID) *</label>
                                            <Input id="visitor-resident-id" value={form.residentId} onChange={e => setForm(p => ({ ...p, residentId: e.target.value }))} placeholder="Your resident ID (UUID)" required />
                                            <p className="text-xs text-muted-foreground mt-0.5">Get this from your resident profile page.</p>
                                        </div>
                                    )}
                                    <div className="col-span-2">
                                        <label className="block text-xs font-bold text-muted-foreground uppercase tracking-wider mb-1">Purpose of Visit *</label>
                                        <Input id="visitor-purpose" value={form.purpose} onChange={e => setForm(p => ({ ...p, purpose: e.target.value }))} placeholder="e.g. Birthday celebration, Academic meeting..." required />
                                    </div>
                                </div>
                                {formError && (
                                    <p className="text-sm text-red-600 bg-red-50 border border-red-200 rounded p-2">{formError}</p>
                                )}
                                <div className="flex gap-3 justify-end pt-2">
                                    <Button variant="outline" type="button" onPress={() => setShowInviteForm(false)}>Cancel</Button>
                                    <Button type="submit" isDisabled={registerMutation.isPending}>
                                        {registerMutation.isPending ? 'Registering...' : 'Register Visit'}
                                    </Button>
                                </div>
                            </form>
                        </div>
                    </div>
                </div>
            )}

            {/* Visits List */}
            <div className="space-y-3">
                {isLoading ? (
                    Array.from({ length: 3 }).map((_, i) => (
                        <div key={i} className="h-24 animate-pulse rounded bg-slate-100 border-2 border-slate-200" />
                    ))
                ) : visits.length === 0 ? (
                    <div className="text-center py-16 border-2 border-dashed border-border rounded">
                        <Users className="h-10 w-10 text-muted-foreground mx-auto mb-3" />
                        <p className="font-semibold text-muted-foreground">No visits yet. Invite your first guest!</p>
                    </div>
                ) : (
                    visits.map((visit) => {
                        const meta = STATUS_META[visit.status];
                        return (
                            <div key={visit.id} className="bg-card border-2 border-border rounded-lg p-4 shadow-[3px_3px_0px_0px_#2D2824] hover:shadow-[4px_4px_0px_0px_#2D2824] transition-all">
                                <div className="flex items-start justify-between gap-3 flex-wrap">
                                    <div className="flex items-start gap-3">
                                        <div className="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded border-2 border-border bg-slate-100 text-slate-700">
                                            <Users className="h-4 w-4" />
                                        </div>
                                        <div>
                                            <div className="flex items-center gap-2 flex-wrap">
                                                <p className="font-bold text-foreground">{visit.visitorName}</p>
                                                <span className={`inline-flex items-center gap-1 text-xs font-semibold border rounded-full px-2.5 py-0.5 ${meta.cls}`}>
                                                    {meta.icon}{meta.label}
                                                </span>
                                            </div>
                                            <p className="text-sm text-muted-foreground flex items-center gap-1.5 mt-0.5">
                                                <Phone className="h-3 w-3" />{visit.visitorMobile}
                                                <span className="mx-1">·</span>
                                                <Calendar className="h-3 w-3" />{formatDate(visit.visitDate)}
                                                <span className="mx-1">·</span>
                                                {visit.purpose}
                                            </p>
                                            <p className="text-xs text-muted-foreground mt-0.5">{visit.propertyName}</p>
                                        </div>
                                    </div>
                                    {/* Action buttons */}
                                    <div className="flex gap-2 flex-shrink-0">
                                        {visit.status === 'PendingApproval' && (
                                            <>
                                                <Button
                                                    size="sm"
                                                    onPress={() => approveMutation.mutate(visit.id)}
                                                    isDisabled={approveMutation.isPending}
                                                >
                                                    Approve & Generate Pass
                                                </Button>
                                                <Button
                                                    variant="outline"
                                                    size="sm"
                                                    onPress={() => rejectMutation.mutate({ id: visit.id, reason: 'Cancelled by resident.' })}
                                                    isDisabled={rejectMutation.isPending}
                                                >
                                                    Reject
                                                </Button>
                                            </>
                                        )}
                                    </div>
                                </div>
                                {/* Pass Card */}
                                {visit.pass && <VisitorPassCard visit={visit} />}
                                {/* Rejection reason */}
                                {visit.status === 'Rejected' && visit.rejectionReason && (
                                    <p className="mt-2 text-xs text-red-600 bg-red-50 border border-red-200 rounded p-2">
                                        Reason: {visit.rejectionReason}
                                    </p>
                                )}
                            </div>
                        );
                    })
                )}
            </div>
        </div>
    );
}

export default VisitorInvitePage;
