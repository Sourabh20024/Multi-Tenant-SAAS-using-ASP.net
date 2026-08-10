import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Shield, Search, LogIn, LogOut, AlertTriangle, Phone, Clock, CheckCircle2, XCircle } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
    Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { visitorApi, type VisitorVisitDto, type VisitStatus } from '../api/visitorApi';

const STATUS_META: Record<VisitStatus, { label: string; icon: React.ReactNode; cls: string }> = {
    PendingApproval: { label: 'Pending', icon: <Clock className="h-3 w-3" />, cls: 'bg-amber-50 border-amber-300 text-amber-700' },
    Approved: { label: 'Approved', icon: <CheckCircle2 className="h-3 w-3" />, cls: 'bg-emerald-50 border-emerald-300 text-emerald-700' },
    CheckedIn: { label: 'Checked In', icon: <CheckCircle2 className="h-3 w-3" />, cls: 'bg-blue-50 border-blue-300 text-blue-700' },
    CheckedOut: { label: 'Checked Out', icon: <CheckCircle2 className="h-3 w-3" />, cls: 'bg-slate-100 border-slate-300 text-slate-600' },
    Rejected: { label: 'Rejected', icon: <XCircle className="h-3 w-3" />, cls: 'bg-red-50 border-red-300 text-red-700' },
    Expired: { label: 'Expired', icon: <AlertTriangle className="h-3 w-3" />, cls: 'bg-gray-100 border-gray-300 text-gray-600' },
};

export function SecurityDeskPage() {
    const queryClient = useQueryClient();
    const [passCode, setPassCode] = useState('');
    const [passLookupResult, setPassLookupResult] = useState<VisitorVisitDto | null>(null);
    const [passError, setPassError] = useState('');
    const [checkInSuccess, setCheckInSuccess] = useState('');
    const [tab, setTab] = useState<'checkin' | 'active' | 'blacklist'>('checkin');

    // Fetch all checked-in visits for monitoring
    const { data: activeVisits } = useQuery({
        queryKey: ['visitor-visits-active'],
        queryFn: () => visitorApi.listVisits({ page: 1, pageSize: 50, status: 'CheckedIn' }),
        refetchInterval: 30000, // refresh every 30s
    });

    const { data: approvedVisits } = useQuery({
        queryKey: ['visitor-visits-approved'],
        queryFn: () => visitorApi.listVisits({ page: 1, pageSize: 50, status: 'Approved' }),
        refetchInterval: 30000,
    });

    const { data: blacklist } = useQuery({
        queryKey: ['visitor-blacklist'],
        queryFn: () => visitorApi.getBlacklist({ page: 1, pageSize: 50 }),
        enabled: tab === 'blacklist',
    });

    const checkInMutation = useMutation({
        mutationFn: visitorApi.checkIn,
        onSuccess: (data) => {
            setCheckInSuccess(`✅ ${data.visitorName ?? 'Visitor'} has been checked in successfully!`);
            setPassLookupResult(null);
            setPassCode('');
            queryClient.invalidateQueries({ queryKey: ['visitor-visits-active'] });
            queryClient.invalidateQueries({ queryKey: ['visitor-visits-approved'] });
        },
        onError: (e: any) => {
            setPassError(e?.response?.data?.message || 'Check-in failed.');
        },
    });

    const checkOutMutation = useMutation({
        mutationFn: (id: string) => visitorApi.checkOut(id),
        onSuccess: () => {
            setCheckInSuccess('✅ Visitor checked out successfully.');
            queryClient.invalidateQueries({ queryKey: ['visitor-visits-active'] });
        },
    });

    const handlePassLookup = async () => {
        if (!passCode.trim() || passCode.trim().length !== 6) {
            setPassError('Enter a valid 6-digit pass code.');
            return;
        }
        setPassError('');
        setCheckInSuccess('');
        try {
            const pass = await visitorApi.getPassByCode(passCode.trim());
            // Fetch the full visit detail
            const visit = await visitorApi.getVisitById(pass.visitorVisitId);
            setPassLookupResult(visit);
        } catch {
            setPassError('No active visitor pass found for this code.');
            setPassLookupResult(null);
        }
    };

    const formatTime = (dt: string | null) =>
        dt ? new Date(dt).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' }) : '—';

    const formatDate = (d: string) => new Date(d).toLocaleDateString('en-US', { month: 'short', day: 'numeric' });

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Header */}
            <div className="flex items-center gap-4 border-b-2 border-border/10 pb-5">
                <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-primary text-primary-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                    <Shield className="h-6 w-6" />
                </div>
                <div>
                    <h1 className="text-2xl font-serif font-black italic text-primary">Security Desk</h1>
                    <p className="text-sm font-medium text-muted-foreground">Validate visitor passes, manage check-ins and access control</p>
                </div>
            </div>

            {/* Tabs */}
            <div className="flex gap-1 p-1 bg-muted rounded-lg border-2 border-border w-fit">
                {(['checkin', 'active', 'blacklist'] as const).map(t => (
                    <button
                        key={t}
                        onClick={() => setTab(t)}
                        className={`px-4 py-2 rounded-md text-sm font-semibold transition-all capitalize ${tab === t
                            ? 'bg-primary text-primary-foreground shadow-[1px_1px_0px_0px_#2D2824]'
                            : 'text-muted-foreground hover:text-foreground'
                            }`}
                    >
                        {t === 'checkin' ? '🔑 Check-In' : t === 'active' ? '👤 Active Visitors' : '🚫 Blacklist'}
                    </button>
                ))}
            </div>

            {/* Check-In Tab */}
            {tab === 'checkin' && (
                <div className="space-y-5">
                    <div className="bg-card border-2 border-border rounded-lg p-5 shadow-[4px_4px_0px_0px_#2D2824]">
                        <h2 className="font-serif font-black text-lg italic text-primary mb-4">Enter Visitor Pass Code</h2>
                        <div className="flex gap-3 items-end flex-wrap">
                            <div className="flex-1 min-w-[200px]">
                                <label className="block text-xs font-bold text-muted-foreground uppercase tracking-wider mb-1">6-Digit Pass Code</label>
                                <Input
                                    id="security-pass-code"
                                    value={passCode}
                                    onChange={e => { setPassCode(e.target.value.replace(/\D/g, '').slice(0, 6)); setPassError(''); setCheckInSuccess(''); setPassLookupResult(null); }}
                                    placeholder="e.g. 847392"
                                    maxLength={6}
                                    className="font-mono text-xl text-center tracking-[0.3em] font-bold"
                                />
                            </div>
                            <Button onPress={handlePassLookup} className="gap-2" isDisabled={passCode.length !== 6}>
                                <Search className="h-4 w-4" />
                                Verify Pass
                            </Button>
                        </div>

                        {passError && (
                            <div className="mt-3 flex items-center gap-2 bg-red-50 border border-red-300 rounded p-3">
                                <AlertTriangle className="h-4 w-4 text-red-600 flex-shrink-0" />
                                <p className="text-sm text-red-700 font-semibold">{passError}</p>
                            </div>
                        )}

                        {checkInSuccess && (
                            <div className="mt-3 bg-emerald-50 border border-emerald-300 rounded p-3">
                                <p className="text-sm text-emerald-700 font-semibold">{checkInSuccess}</p>
                            </div>
                        )}
                    </div>

                    {/* Pass Lookup Result */}
                    {passLookupResult && (
                        <div className="bg-amber-50 border-2 border-amber-400 rounded-lg p-5 shadow-[4px_4px_0px_0px_#D97706]">
                            <h3 className="font-serif font-black text-lg italic text-amber-900 mb-3">🎫 Pass Verified</h3>
                            <div className="grid grid-cols-2 gap-3 text-sm">
                                <div>
                                    <p className="text-xs font-bold uppercase text-amber-700">Visitor</p>
                                    <p className="font-bold text-amber-900">{passLookupResult.visitorName}</p>
                                    <p className="text-amber-700 flex items-center gap-1"><Phone className="h-3 w-3" />{passLookupResult.visitorMobile}</p>
                                </div>
                                <div>
                                    <p className="text-xs font-bold uppercase text-amber-700">Visiting</p>
                                    <p className="font-bold text-amber-900">{passLookupResult.residentName}</p>
                                    <p className="text-amber-700">{passLookupResult.propertyName}</p>
                                </div>
                                <div className="col-span-2">
                                    <p className="text-xs font-bold uppercase text-amber-700">Purpose</p>
                                    <p className="text-amber-900">{passLookupResult.purpose}</p>
                                </div>
                                <div>
                                    <p className="text-xs font-bold uppercase text-amber-700">Visit Date</p>
                                    <p className="text-amber-900">{formatDate(passLookupResult.visitDate)}</p>
                                </div>
                                <div>
                                    <p className="text-xs font-bold uppercase text-amber-700">Status</p>
                                    {(() => {
                                        const meta = STATUS_META[passLookupResult.status];
                                        return (
                                            <span className={`inline-flex items-center gap-1 text-xs font-semibold border rounded-full px-2 py-0.5 ${meta.cls}`}>
                                                {meta.icon}{meta.label}
                                            </span>
                                        );
                                    })()}
                                </div>
                            </div>

                            {passLookupResult.status === 'Approved' && (
                                <div className="mt-4 flex gap-3">
                                    <Button
                                        className="gap-2 bg-emerald-600 hover:bg-emerald-700"
                                        onPress={() => checkInMutation.mutate(passCode)}
                                        isDisabled={checkInMutation.isPending}
                                    >
                                        <LogIn className="h-4 w-4" />
                                        {checkInMutation.isPending ? 'Processing...' : 'Confirm Check-In'}
                                    </Button>
                                </div>
                            )}
                        </div>
                    )}

                    {/* Quick actions - Approved visits awaiting entry */}
                    {approvedVisits && approvedVisits.items.length > 0 && (
                        <div className="bg-card border-2 border-border rounded-lg p-4 shadow-[3px_3px_0px_0px_#2D2824]">
                            <h3 className="font-semibold text-primary mb-3">⏳ Awaiting Check-In ({approvedVisits.items.length})</h3>
                            <div className="space-y-2">
                                {approvedVisits.items.map(v => (
                                    <div key={v.id} className="flex items-center justify-between border border-border rounded p-2">
                                        <div>
                                            <p className="font-semibold text-sm">{v.visitorName}</p>
                                            <p className="text-xs text-muted-foreground">{v.visitorMobile} · visiting {v.residentName} · Pass: <span className="font-mono font-bold">{v.pass?.passCode ?? 'N/A'}</span></p>
                                        </div>
                                        <Button
                                            size="sm"
                                            variant="outline"
                                            onPress={() => { setPassCode(v.pass?.passCode ?? ''); setPassLookupResult(v); }}
                                        >
                                            Select
                                        </Button>
                                    </div>
                                ))}
                            </div>
                        </div>
                    )}
                </div>
            )}

            {/* Active Visitors Tab */}
            {tab === 'active' && (
                <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                    <div className="p-4 border-b border-border">
                        <h3 className="font-semibold text-primary">Currently Inside ({activeVisits?.items.length ?? 0})</h3>
                    </div>
                    <Table>
                        <TableHeader className="bg-slate-50">
                            <TableHead isRowHeader className="font-semibold text-primary">Visitor</TableHead>
                            <TableHead className="text-primary font-semibold">Mobile</TableHead>
                            <TableHead className="text-primary font-semibold">Resident</TableHead>
                            <TableHead className="text-primary font-semibold">Check-In</TableHead>
                            <TableHead className="text-primary font-semibold">Property</TableHead>
                            <TableHead className="text-right text-primary font-semibold">Action</TableHead>
                        </TableHeader>
                        <TableBody>
                            {!activeVisits || activeVisits.items.length === 0 ? (
                                <TableRow>
                                    <TableCell colSpan={6} className="py-10 text-center text-muted-foreground">No visitors currently inside.</TableCell>
                                </TableRow>
                            ) : (
                                activeVisits.items.map(v => (
                                    <TableRow key={v.id}>
                                        <TableCell className="font-bold">{v.visitorName}</TableCell>
                                        <TableCell className="font-medium">{v.visitorMobile}</TableCell>
                                        <TableCell>{v.residentName}</TableCell>
                                        <TableCell className="font-mono text-sm">{formatTime(v.checkInTime)}</TableCell>
                                        <TableCell>{v.propertyName}</TableCell>
                                        <TableCell className="text-right">
                                            <Button
                                                size="sm"
                                                variant="outline"
                                                className="gap-1"
                                                onPress={() => checkOutMutation.mutate(v.id)}
                                                isDisabled={checkOutMutation.isPending}
                                            >
                                                <LogOut className="h-3 w-3" />
                                                Check Out
                                            </Button>
                                        </TableCell>
                                    </TableRow>
                                ))
                            )}
                        </TableBody>
                    </Table>
                </div>
            )}

            {/* Blacklist Tab */}
            {tab === 'blacklist' && (
                <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                    <div className="p-4 border-b border-border flex items-center justify-between">
                        <h3 className="font-semibold text-primary flex items-center gap-2">
                            <AlertTriangle className="h-4 w-4 text-destructive" />
                            Visitor Blacklist ({blacklist?.length ?? 0})
                        </h3>
                    </div>
                    <Table>
                        <TableHeader className="bg-slate-50">
                            <TableHead isRowHeader className="font-semibold text-primary">Mobile</TableHead>
                            <TableHead className="text-primary font-semibold">Reason</TableHead>
                            <TableHead className="text-primary font-semibold">Status</TableHead>
                            <TableHead className="text-primary font-semibold">Added</TableHead>
                        </TableHeader>
                        <TableBody>
                            {!blacklist || blacklist.length === 0 ? (
                                <TableRow>
                                    <TableCell colSpan={4} className="py-10 text-center text-muted-foreground">Blacklist is empty. No banned visitors.</TableCell>
                                </TableRow>
                            ) : (
                                blacklist.map(b => (
                                    <TableRow key={b.id}>
                                        <TableCell className="font-mono font-bold">{b.mobileNumber}</TableCell>
                                        <TableCell>{b.reason}</TableCell>
                                        <TableCell>
                                            <Badge variant={b.isActive ? 'destructive' : 'secondary'}>
                                                {b.isActive ? 'Active Ban' : 'Inactive'}
                                            </Badge>
                                        </TableCell>
                                        <TableCell className="text-sm">{formatDate(b.createdAt)}</TableCell>
                                    </TableRow>
                                ))
                            )}
                        </TableBody>
                    </Table>
                </div>
            )}
        </div>
    );
}

export default SecurityDeskPage;
