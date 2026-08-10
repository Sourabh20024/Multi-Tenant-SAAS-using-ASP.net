import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Users, CalendarDays, ClipboardCheck, Plus, Pencil, CheckCircle2, XCircle, Ban } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Badge } from '@/components/ui/badge';
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '@/components/ui/table';
import { Dialog, DialogHeader, DialogTitle, DialogDescription, DialogFooter, DialogTrigger } from '@/components/ui/dialog';
import { toast } from 'sonner';
import { staffApi, type StaffProfileDto } from '../api/staffApi';
import { propertyApi } from '../../property/api/propertyApi';
import type { StaffRole, ShiftStatus } from '../api/staffApi';

// ── Helpers & Constants ──────────────────────────────────────────────────────
const ROLE_OPTIONS: StaffRole[] = ['Warden', 'Security', 'Chef', 'Housekeeping', 'Maintenance', 'Management', 'Other'];

const ROLE_BADGE_STYLE: Record<string, string> = {
    Warden: 'bg-red-100 text-red-800 border-red-200',
    Security: 'bg-blue-100 text-blue-800 border-blue-200',
    Chef: 'bg-yellow-105 text-yellow-800 border-yellow-200',
    Housekeeping: 'bg-green-100 text-green-800 border-green-200',
    Maintenance: 'bg-purple-100 text-purple-800 border-purple-200',
    Management: 'bg-orange-100 text-orange-850 border-orange-200',
    Other: 'bg-slate-100 text-slate-800 border-slate-200',
};

const SHIFT_STATUS_BADGE: Record<string, 'default' | 'secondary' | 'outline' | 'destructive'> = {
    Scheduled: 'outline',
    Active: 'default',
    Completed: 'secondary',
    Cancelled: 'destructive',
};

const LEAVE_STATUS_BADGE: Record<string, 'default' | 'secondary' | 'destructive'> = {
    Pending: 'default',
    Approved: 'secondary',
    Rejected: 'destructive',
};

export default function StaffPage() {
    const queryClient = useQueryClient();
    const [activeTab, setActiveTab] = useState<'profiles' | 'shifts' | 'leaves'>('profiles');

    // ──────────────────────────────────────────────────────────────────────────
    // API QUERIES
    // ──────────────────────────────────────────────────────────────────────────
    const [profilesPage, setProfilesPage] = useState(1);
    const { data: profilesData, isLoading: loadingProfiles } = useQuery({
        queryKey: ['staff-profiles', profilesPage],
        queryFn: () => staffApi.listProfiles({ page: profilesPage, pageSize: 15 }),
    });

    const [shiftsPage, setShiftsPage] = useState(1);
    const [selectedPropertyId, setSelectedPropertyId] = useState<string>('All');
    const { data: shiftsData, isLoading: loadingShifts } = useQuery({
        queryKey: ['staff-shifts', shiftsPage, selectedPropertyId],
        queryFn: () => staffApi.listShifts({
            page: shiftsPage,
            pageSize: 15,
            propertyId: selectedPropertyId === 'All' ? undefined : selectedPropertyId,
        }),
    });

    const [leavesPage, setLeavesPage] = useState(1);
    const { data: leavesData, isLoading: loadingLeaves } = useQuery({
        queryKey: ['staff-leaves', leavesPage],
        queryFn: () => staffApi.listLeaves({ page: leavesPage, pageSize: 15 }),
    });

    const { data: propertiesData } = useQuery({
        queryKey: ['properties-list'],
        queryFn: () => propertyApi.list({ page: 1, pageSize: 100 }),
    });

    // ──────────────────────────────────────────────────────────────────────────
    // DIALOG OPEN STATES & FORMS
    // ──────────────────────────────────────────────────────────────────────────
    const [addProfileOpen, setAddProfileOpen] = useState(false);
    const [editProfileOpen, setEditProfileOpen] = useState(false);
    const [scheduleShiftOpen, setScheduleShiftOpen] = useState(false);
    const [requestLeaveOpen, setRequestLeaveOpen] = useState(false);
    const [rejectLeaveOpen, setRejectLeaveOpen] = useState(false);

    // Form inputs
    const [newProfile, setNewProfile] = useState({ firstName: '', lastName: '', email: '', phoneNumber: '', role: 'Housekeeping' as StaffRole, specialization: '' });
    const [editingProfile, setEditingProfile] = useState<StaffProfileDto | null>(null);
    const [editingProfileForm, setEditingProfileForm] = useState({ role: 'Housekeeping' as StaffRole, specialization: '', isActive: true });

    const [newShift, setNewShift] = useState({ propertyId: '', staffId: '', date: '', startTime: '09:00', endTime: '18:00', notes: '' });
    const [newLeave, setNewLeave] = useState({ staffId: '', startDate: '', endDate: '', reason: '' });
    const [resolvingLeaveId, setResolvingLeaveId] = useState<string | null>(null);
    const [rejectionReason, setRejectionReason] = useState('');

    // ──────────────────────────────────────────────────────────────────────────
    // MUTATIONS
    // ──────────────────────────────────────────────────────────────────────────
    const createProfileMutation = useMutation({
        mutationFn: () => staffApi.createProfile(newProfile),
        onSuccess: () => {
            toast.success('Staff profile registered successfully.');
            queryClient.invalidateQueries({ queryKey: ['staff-profiles'] });
            setAddProfileOpen(false);
            setNewProfile({ firstName: '', lastName: '', email: '', phoneNumber: '', role: 'Housekeeping', specialization: '' });
        },
        onError: (err: any) => toast.error(err?.response?.data?.message || err?.message || 'Error occurred.'),
    });

    const updateProfileMutation = useMutation({
        mutationFn: () => staffApi.updateProfile(editingProfile!.id, editingProfileForm),
        onSuccess: () => {
            toast.success('Staff profile updated.');
            queryClient.invalidateQueries({ queryKey: ['staff-profiles'] });
            setEditProfileOpen(false);
        },
        onError: (err: any) => toast.error(err?.response?.data?.message || err?.message || 'Error occurred.'),
    });

    const scheduleShiftMutation = useMutation({
        mutationFn: () => {
            const startStr = `${newShift.date}T${newShift.startTime}:00Z`;
            const endStr = `${newShift.date}T${newShift.endTime}:00Z`;
            return staffApi.scheduleShift({
                propertyId: newShift.propertyId,
                staffId: newShift.staffId,
                startTime: startStr,
                endTime: endStr,
                notes: newShift.notes || undefined,
            });
        },
        onSuccess: () => {
            toast.success('Shift scheduled successfully.');
            queryClient.invalidateQueries({ queryKey: ['staff-shifts'] });
            setScheduleShiftOpen(false);
            setNewShift({ propertyId: '', staffId: '', date: '', startTime: '09:00', endTime: '18:00', notes: '' });
        },
        onError: (err: any) => toast.error(err?.response?.data?.message || err?.message || 'Error occurred scheduling shift.'),
    });

    const updateShiftStatusMutation = useMutation({
        mutationFn: ({ id, status }: { id: string; status: ShiftStatus }) => staffApi.updateShiftStatus(id, { status }),
        onSuccess: () => {
            toast.success('Shift status updated.');
            queryClient.invalidateQueries({ queryKey: ['staff-shifts'] });
        },
        onError: (err: any) => toast.error(err?.response?.data?.message || err?.message || 'Error occurred.'),
    });

    const requestLeaveMutation = useMutation({
        mutationFn: () => staffApi.requestLeave(newLeave),
        onSuccess: () => {
            toast.success('Leave requested successfully.');
            queryClient.invalidateQueries({ queryKey: ['staff-leaves'] });
            setRequestLeaveOpen(false);
            setNewLeave({ staffId: '', startDate: '', endDate: '', reason: '' });
        },
        onError: (err: any) => toast.error(err?.response?.data?.message || err?.message || 'Error occurred.'),
    });

    const approveLeaveMutation = useMutation({
        mutationFn: ({ id, approved, reason }: { id: string; approved: boolean; reason?: string }) =>
            staffApi.approveLeave(id, { approved, rejectionReason: reason }),
        onSuccess: (_, variables) => {
            toast.success(variables.approved ? 'Leave request approved.' : 'Leave request rejected.');
            queryClient.invalidateQueries({ queryKey: ['staff-leaves'] });
            setRejectLeaveOpen(false);
            setRejectionReason('');
            setResolvingLeaveId(null);
        },
        onError: (err: any) => toast.error(err?.response?.data?.message || err?.message || 'Error occurred.'),
    });

    // Handle Leave approval click
    const handleApproveLeave = (id: string) => {
        approveLeaveMutation.mutate({ id, approved: true });
    };

    // Open reject popup
    const handleRejectLeaveTrigger = (id: string) => {
        setResolvingLeaveId(id);
        setRejectLeaveOpen(true);
    };

    const handleRejectLeaveConfirm = () => {
        if (!rejectionReason.trim()) {
            toast.error('Rejection reason is required.');
            return;
        }
        approveLeaveMutation.mutate({ id: resolvingLeaveId!, approved: false, reason: rejectionReason });
    };

    return (
        <div className="space-y-6 font-sans">
            {/* Page Header */}
            <div className="flex items-center justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-yellow-400 text-black shadow-[2px_2px_0px_0px_#2D2824]">
                        <Users className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Staff & Shifts</h1>
                        <p className="text-sm font-medium text-muted-foreground font-semibold">Manage staff roles, schedules and leaves</p>
                    </div>
                </div>

                {/* Main page operations based on active tab */}
                <div>
                    {activeTab === 'profiles' && (
                        <DialogTrigger isOpen={addProfileOpen} onOpenChange={setAddProfileOpen}>
                            <Button className="gap-2 bg-yellow-400 text-black border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] hover:bg-yellow-500 font-bold decoration-0">
                                <Plus className="h-4 w-4 stroke-[3]" /> Register Staff
                            </Button>
                            <Dialog className="max-w-md border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] bg-card p-6">
                                <DialogHeader>
                                    <DialogTitle className="font-serif italic font-black text-xl">Register New Staff Profile</DialogTitle>
                                    <DialogDescription className="font-semibold text-muted-foreground">Add a profile and automatically create a User identity account.</DialogDescription>
                                </DialogHeader>
                                <div className="space-y-4 my-4">
                                    <div className="grid grid-cols-2 gap-4">
                                        <div className="space-y-1">
                                            <Label htmlFor="sp-first">First Name *</Label>
                                            <Input id="sp-first" value={newProfile.firstName} onChange={e => setNewProfile(p => ({ ...p, firstName: e.target.value }))} placeholder="John" required />
                                        </div>
                                        <div className="space-y-1">
                                            <Label htmlFor="sp-last">Last Name *</Label>
                                            <Input id="sp-last" value={newProfile.lastName} onChange={e => setNewProfile(p => ({ ...p, lastName: e.target.value }))} placeholder="Doe" required />
                                        </div>
                                    </div>
                                    <div className="space-y-1">
                                        <Label htmlFor="sp-email">Email Address *</Label>
                                        <Input id="sp-email" type="email" value={newProfile.email} onChange={e => setNewProfile(p => ({ ...p, email: e.target.value }))} placeholder="john.doe@example.com" required />
                                    </div>
                                    <div className="space-y-1">
                                        <Label htmlFor="sp-phone">Phone Number *</Label>
                                        <Input id="sp-phone" value={newProfile.phoneNumber} onChange={e => setNewProfile(p => ({ ...p, phoneNumber: e.target.value }))} placeholder="+1234567890" required />
                                    </div>
                                    <div className="grid grid-cols-2 gap-4">
                                        <div className="space-y-1">
                                            <Label htmlFor="sp-role">Role *</Label>
                                            <select id="sp-role" className="w-full h-10 rounded border border-border bg-background px-3 text-sm font-semibold" value={newProfile.role} onChange={e => setNewProfile(p => ({ ...p, role: e.target.value as StaffRole }))}>
                                                {ROLE_OPTIONS.map(r => <option key={r} value={r}>{r}</option>)}
                                            </select>
                                        </div>
                                        <div className="space-y-1">
                                            <Label htmlFor="sp-spec">Specialization</Label>
                                            <Input id="sp-spec" value={newProfile.specialization} onChange={e => setNewProfile(p => ({ ...p, specialization: e.target.value }))} placeholder="Night Watch, Vegetarian" />
                                        </div>
                                    </div>
                                </div>
                                <DialogFooter>
                                    <Button onClick={() => createProfileMutation.mutate()} isDisabled={createProfileMutation.isPending} className="w-full bg-yellow-405 border-border border-2 font-bold shadow-[2px_2px_0px_0px_#2D2824]">
                                        {createProfileMutation.isPending ? 'Saving...' : 'Register Profile'}
                                    </Button>
                                </DialogFooter>
                            </Dialog>
                        </DialogTrigger>
                    )}

                    {activeTab === 'shifts' && (
                        <DialogTrigger isOpen={scheduleShiftOpen} onOpenChange={setScheduleShiftOpen}>
                            <Button className="gap-2 bg-yellow-400 text-black border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] hover:bg-yellow-500 font-bold decoration-0">
                                <CalendarDays className="h-4 w-4 stroke-[3]" /> Schedule Shift
                            </Button>
                            <Dialog className="max-w-md border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] bg-card p-6">
                                <DialogHeader>
                                    <DialogTitle className="font-serif italic font-black text-xl">Schedule Staff Shift</DialogTitle>
                                    <DialogDescription className="font-semibold text-muted-foreground">Assign a scheduled timeframe for active staff members.</DialogDescription>
                                </DialogHeader>
                                <div className="space-y-4 my-4">
                                    <div className="space-y-1">
                                        <Label htmlFor="sh-property">Property *</Label>
                                        <select id="sh-property" className="w-full h-10 rounded border border-border bg-background px-3 text-sm font-semibold" value={newShift.propertyId} onChange={e => setNewShift(s => ({ ...s, propertyId: e.target.value }))}>
                                            <option value="">-- Choose Property --</option>
                                            {propertiesData?.items.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
                                        </select>
                                    </div>
                                    <div className="space-y-1">
                                        <Label htmlFor="sh-staff">Staff Member *</Label>
                                        <select id="sh-staff" className="w-full h-10 rounded border border-border bg-background px-3 text-sm font-semibold" value={newShift.staffId} onChange={e => setNewShift(s => ({ ...s, staffId: e.target.value }))}>
                                            <option value="">-- Choose Staff Profile --</option>
                                            {profilesData?.items.filter(p => p.isActive).map(p => (
                                                <option key={p.id} value={p.id}>{p.fullName} ({p.role})</option>
                                            ))}
                                        </select>
                                    </div>
                                    <div className="space-y-1">
                                        <Label htmlFor="sh-date">Date *</Label>
                                        <Input id="sh-date" type="date" value={newShift.date} onChange={e => setNewShift(s => ({ ...s, date: e.target.value }))} required />
                                    </div>
                                    <div className="grid grid-cols-2 gap-4">
                                        <div className="space-y-1">
                                            <Label htmlFor="sh-start">Start Time *</Label>
                                            <Input id="sh-start" type="time" value={newShift.startTime} onChange={e => setNewShift(s => ({ ...s, startTime: e.target.value }))} required />
                                        </div>
                                        <div className="space-y-1">
                                            <Label htmlFor="sh-end">End Time *</Label>
                                            <Input id="sh-end" type="time" value={newShift.endTime} onChange={e => setNewShift(s => ({ ...s, endTime: e.target.value }))} required />
                                        </div>
                                    </div>
                                    <div className="space-y-1">
                                        <Label htmlFor="sh-notes">Notes / Instructions</Label>
                                        <Input id="sh-notes" value={newShift.notes} onChange={e => setNewShift(s => ({ ...s, notes: e.target.value }))} placeholder="Front Desk duty, Night round etc." />
                                    </div>
                                </div>
                                <DialogFooter>
                                    <Button onClick={() => scheduleShiftMutation.mutate()} isDisabled={scheduleShiftMutation.isPending} className="w-full bg-yellow-405 border-border border-2 font-bold shadow-[2px_2px_0px_0px_#2D2824]">
                                        {scheduleShiftMutation.isPending ? 'Scheduling...' : 'Confirm Schedule'}
                                    </Button>
                                </DialogFooter>
                            </Dialog>
                        </DialogTrigger>
                    )}

                    {activeTab === 'leaves' && (
                        <DialogTrigger isOpen={requestLeaveOpen} onOpenChange={setRequestLeaveOpen}>
                            <Button className="gap-2 bg-yellow-400 text-black border-2 border-border shadow-[2px_2px_0px_0px_#2D2824] hover:bg-yellow-500 font-bold decoration-0">
                                <Plus className="h-4 w-4 stroke-[3]" /> Request Leave
                            </Button>
                            <Dialog className="max-w-md border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] bg-card p-6">
                                <DialogHeader>
                                    <DialogTitle className="font-serif italic font-black text-xl">Submit Leave Request</DialogTitle>
                                    <DialogDescription className="font-semibold text-muted-foreground">Request temporary time-off for active staff profiles.</DialogDescription>
                                </DialogHeader>
                                <div className="space-y-4 my-4">
                                    <div className="space-y-1">
                                        <Label htmlFor="lv-staff">Staff Member *</Label>
                                        <select id="lv-staff" className="w-full h-10 rounded border border-border bg-background px-3 text-sm font-semibold" value={newLeave.staffId} onChange={e => setNewLeave(l => ({ ...l, staffId: e.target.value }))}>
                                            <option value="">-- Select Staff Profile --</option>
                                            {profilesData?.items.filter(p => p.isActive).map(p => (
                                                <option key={p.id} value={p.id}>{p.fullName} ({p.role})</option>
                                            ))}
                                        </select>
                                    </div>
                                    <div className="grid grid-cols-2 gap-4">
                                        <div className="space-y-1">
                                            <Label htmlFor="lv-start">Start Date *</Label>
                                            <Input id="lv-start" type="date" value={newLeave.startDate} onChange={e => setNewLeave(l => ({ ...l, startDate: e.target.value }))} required />
                                        </div>
                                        <div className="space-y-1">
                                            <Label htmlFor="lv-end">End Date *</Label>
                                            <Input id="lv-end" type="date" value={newLeave.endDate} onChange={e => setNewLeave(l => ({ ...l, endDate: e.target.value }))} required />
                                        </div>
                                    </div>
                                    <div className="space-y-1">
                                        <Label htmlFor="lv-reason">Reason *</Label>
                                        <Input id="lv-reason" value={newLeave.reason} onChange={e => setNewLeave(l => ({ ...l, reason: e.target.value }))} placeholder="Family emergency, Medical checkup etc." required />
                                    </div>
                                </div>
                                <DialogFooter>
                                    <Button onClick={() => requestLeaveMutation.mutate()} isDisabled={requestLeaveMutation.isPending} className="w-full bg-yellow-405 border-border border-2 font-bold shadow-[2px_2px_0px_0px_#2D2824]">
                                        {requestLeaveMutation.isPending ? 'Submitting...' : 'Submit Request'}
                                    </Button>
                                </DialogFooter>
                            </Dialog>
                        </DialogTrigger>
                    )}
                </div>
            </div>

            {/* Neo-Brutalist Tabs Header */}
            <div className="flex border-4 border-black bg-card rounded shadow-[4px_4px_0px_0px_#000] overflow-hidden">
                <button
                    onClick={() => setActiveTab('profiles')}
                    className={`flex-1 flex gap-2 justify-center items-center py-4 border-r-4 border-black text-sm font-black uppercase transition-all tracking-tight ${activeTab === 'profiles' ? 'bg-primary text-primary-foreground text-base' : 'bg-card text-muted-foreground hover:bg-muted/30 hover:text-foreground'}`}
                >
                    <Users className="h-4 w-4" /> Team Directory
                </button>
                <button
                    onClick={() => setActiveTab('shifts')}
                    className={`flex-1 flex gap-2 justify-center items-center py-4 border-r-4 border-black text-sm font-black uppercase transition-all tracking-tight ${activeTab === 'shifts' ? 'bg-primary text-primary-foreground text-base' : 'bg-card text-muted-foreground hover:bg-muted/30 hover:text-foreground'}`}
                >
                    <CalendarDays className="h-4 w-4" /> Shift Scheduler
                </button>
                <button
                    onClick={() => setActiveTab('leaves')}
                    className={`flex-1 flex gap-2 justify-center items-center py-4 text-sm font-black uppercase transition-all tracking-tight ${activeTab === 'leaves' ? 'bg-primary text-primary-foreground text-base' : 'bg-card text-muted-foreground hover:bg-muted/30 hover:text-foreground'}`}
                >
                    <ClipboardCheck className="h-4 w-4" /> Leave Management
                </button>
            </div>

            {/* TAB CONTENT: 1. PROFILES */}
            {activeTab === 'profiles' && (
                <div className="space-y-4">
                    <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                        <Table aria-label="Staff Team List">
                            <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                                <TableHead isRowHeader className="font-semibold">Name</TableHead>
                                <TableHead>Email</TableHead>
                                <TableHead>Phone</TableHead>
                                <TableHead>Role</TableHead>
                                <TableHead>Specialization</TableHead>
                                <TableHead>System Status</TableHead>
                                <TableHead className="text-right">Actions</TableHead>
                            </TableHeader>
                            <TableBody>
                                {loadingProfiles ? (
                                    Array.from({ length: 5 }).map((_, i) => (
                                        <TableRow key={i}>
                                            {Array.from({ length: 7 }).map((_, j) => (
                                                <TableCell key={j}>
                                                    <div className="h-4 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                                                </TableCell>
                                            ))}
                                        </TableRow>
                                    ))
                                ) : profilesData?.items.length === 0 ? (
                                    <TableRow>
                                        <TableCell colSpan={7} className="py-12 text-center text-muted-foreground">
                                            No staff profiles found. Register your first staff member to get started.
                                        </TableCell>
                                    </TableRow>
                                ) : (
                                    profilesData?.items.map((profile) => (
                                        <TableRow key={profile.id} className="hover:bg-slate-50 dark:hover:bg-slate-800/50">
                                            <TableCell className="font-bold text-foreground">{profile.fullName}</TableCell>
                                            <TableCell className="text-muted-foreground">{profile.email}</TableCell>
                                            <TableCell>{profile.phoneNumber}</TableCell>
                                            <TableCell>
                                                <span className={`px-2 py-0.5 border rounded-full text-xs font-bold leading-tight ${ROLE_BADGE_STYLE[profile.role] || 'bg-slate-100 text-slate-800 border-slate-200'}`}>
                                                    {profile.role}
                                                </span>
                                            </TableCell>
                                            <TableCell className="text-muted-foreground font-semibold">{profile.specialization || '—'}</TableCell>
                                            <TableCell>
                                                <Badge variant={profile.isActive ? 'default' : 'outline'}>
                                                    {profile.isActive ? 'Active' : 'Suspended'}
                                                </Badge>
                                            </TableCell>
                                            <TableCell className="text-right">
                                                <Button
                                                    variant="outline"
                                                    size="sm"
                                                    onPress={() => {
                                                        setEditingProfile(profile);
                                                        setEditingProfileForm({ role: profile.role as StaffRole, specialization: profile.specialization || '', isActive: profile.isActive });
                                                        setEditProfileOpen(true);
                                                    }}
                                                    className="gap-1.5 font-bold"
                                                >
                                                    <Pencil className="h-3 w-3" /> Edit
                                                </Button>
                                            </TableCell>
                                        </TableRow>
                                    ))
                                )}
                            </TableBody>
                        </Table>
                        {profilesData && profilesData.totalCount > 15 && (
                            <div className="flex items-center justify-between border-t border-border p-4 bg-slate-50/50 dark:bg-slate-800/30">
                                <p className="text-sm font-semibold text-muted-foreground">
                                    Showing {(profilesPage - 1) * 15 + 1}–{Math.min(profilesPage * 15, profilesData.totalCount)} of {profilesData.totalCount}
                                </p>
                                <div className="flex gap-2">
                                    <Button variant="outline" size="sm" isDisabled={profilesPage === 1} onPress={() => setProfilesPage(p => p - 1)} className="font-bold">Previous</Button>
                                    <Button variant="outline" size="sm" isDisabled={profilesPage * 15 >= profilesData.totalCount} onPress={() => setProfilesPage(p => p + 1)} className="font-bold">Next</Button>
                                </div>
                            </div>
                        )}
                    </div>

                    {/* Edit Profile Dialog Modal */}
                    {editingProfile && (
                        <DialogTrigger isOpen={editProfileOpen} onOpenChange={setEditProfileOpen}>
                            <span />
                            <Dialog className="max-w-md border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] bg-card p-6">
                                <DialogHeader>
                                    <DialogTitle className="font-serif italic font-black text-xl">Modify Staff Profile</DialogTitle>
                                    <DialogDescription className="font-semibold text-muted-foreground">Modify active status and configuration parameters for {editingProfile.fullName}.</DialogDescription>
                                </DialogHeader>
                                <div className="space-y-4 my-4">
                                    <div className="space-y-1">
                                        <Label htmlFor="edit-role">Role *</Label>
                                        <select id="edit-role" className="w-full h-10 rounded border border-border bg-background px-3 text-sm font-semibold" value={editingProfileForm.role} onChange={e => setEditingProfileForm(p => ({ ...p, role: e.target.value as StaffRole }))}>
                                            {ROLE_OPTIONS.map(r => <option key={r} value={r}>{r}</option>)}
                                        </select>
                                    </div>
                                    <div className="space-y-1">
                                        <Label htmlFor="edit-spec">Specialization</Label>
                                        <Input id="edit-spec" value={editingProfileForm.specialization} onChange={e => setEditingProfileForm(p => ({ ...p, specialization: e.target.value }))} placeholder="Night Watch, Vegetarian" />
                                    </div>
                                    <div className="flex items-center gap-2 pt-2">
                                        <input id="edit-status" type="checkbox" className="h-4 w-4 accent-yellow-405 border-border rounded" checked={editingProfileForm.isActive} onChange={e => setEditingProfileForm(p => ({ ...p, isActive: e.target.checked }))} />
                                        <Label htmlFor="edit-status" className="font-bold cursor-pointer">Staff Account is Active / On-Duty</Label>
                                    </div>
                                </div>
                                <DialogFooter>
                                    <Button onClick={() => updateProfileMutation.mutate()} isDisabled={updateProfileMutation.isPending} className="w-full bg-yellow-405 border-border border-2 font-bold shadow-[2px_2px_0px_0px_#2D2824]">
                                        {updateProfileMutation.isPending ? 'Updating...' : 'Save Configuration'}
                                    </Button>
                                </DialogFooter>
                            </Dialog>
                        </DialogTrigger>
                    )}
                </div>
            )}

            {/* TAB CONTENT: 2. SHIFTS */}
            {activeTab === 'shifts' && (
                <div className="space-y-4">
                    {/* Filters */}
                    <div className="flex flex-col gap-4 sm:flex-row sm:items-center bg-card p-4 rounded border-2 border-border shadow-[3px_3px_0px_0px_#2D2824]">
                        <div className="flex-1 flex items-center gap-2">
                            <Label htmlFor="shift-property-filter" className="text-sm font-bold text-muted-foreground whitespace-nowrap">Filter Property:</Label>
                            <select
                                id="shift-property-filter"
                                className="rounded border border-border px-3 py-2 text-sm bg-background font-semibold"
                                value={selectedPropertyId}
                                onChange={(e) => setSelectedPropertyId(e.target.value)}
                            >
                                <option value="All">All Properties</option>
                                {propertiesData?.items.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
                            </select>
                        </div>
                    </div>

                    <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                        <Table aria-label="Staff Shifts List">
                            <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                                <TableHead isRowHeader className="font-semibold">Staff Name</TableHead>
                                <TableHead>Role</TableHead>
                                <TableHead>Property</TableHead>
                                <TableHead>Date / Start Time</TableHead>
                                <TableHead>End Time</TableHead>
                                <TableHead>Status</TableHead>
                                <TableHead>Instruction Notes</TableHead>
                                <TableHead className="text-right">Actions</TableHead>
                            </TableHeader>
                            <TableBody>
                                {loadingShifts ? (
                                    Array.from({ length: 5 }).map((_, i) => (
                                        <TableRow key={i}>
                                            {Array.from({ length: 8 }).map((_, j) => (
                                                <TableCell key={j}>
                                                    <div className="h-4 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                                                </TableCell>
                                            ))}
                                        </TableRow>
                                    ))
                                ) : shiftsData?.items.length === 0 ? (
                                    <TableRow>
                                        <TableCell colSpan={8} className="py-12 text-center text-muted-foreground">
                                            No shifts scheduled. Create a schedule above.
                                        </TableCell>
                                    </TableRow>
                                ) : (
                                    shiftsData?.items.map((shift) => (
                                        <TableRow key={shift.id} className="hover:bg-slate-50 dark:hover:bg-slate-800/50">
                                            <TableCell className="font-bold text-foreground">{shift.staffName}</TableCell>
                                            <TableCell>
                                                <span className={`px-2 py-0.5 border rounded-full text-xs font-bold leading-tight ${ROLE_BADGE_STYLE[shift.staffRole] || 'bg-slate-100 text-slate-800 border-slate-200'}`}>
                                                    {shift.staffRole}
                                                </span>
                                            </TableCell>
                                            <TableCell>{shift.propertyName}</TableCell>
                                            <TableCell className="font-medium font-mono text-xs">{new Date(shift.startTime).toLocaleString()}</TableCell>
                                            <TableCell className="font-medium font-mono text-xs">{new Date(shift.endTime).toLocaleString()}</TableCell>
                                            <TableCell>
                                                <Badge variant={SHIFT_STATUS_BADGE[shift.status] || 'outline'}>
                                                    {shift.status}
                                                </Badge>
                                            </TableCell>
                                            <TableCell className="text-muted-foreground font-semibold">{shift.notes || '—'}</TableCell>
                                            <TableCell className="text-right flex items-center justify-end gap-1.5">
                                                {shift.status === 'Scheduled' && (
                                                    <>
                                                        <Button
                                                            variant="outline"
                                                            size="sm"
                                                            onPress={() => updateShiftStatusMutation.mutate({ id: shift.id, status: 'Active' })}
                                                            className="text-primary hover:bg-slate-100 border border-primary/20 p-1.5 h-8 font-bold"
                                                        >
                                                            Start Shift
                                                        </Button>
                                                        <Button
                                                            variant="outline"
                                                            size="sm"
                                                            onPress={() => updateShiftStatusMutation.mutate({ id: shift.id, status: 'Cancelled' })}
                                                            className="text-destructive hover:bg-red-50 border border-red-200 p-1.5 h-8 font-bold"
                                                        >
                                                            Cancel
                                                        </Button>
                                                    </>
                                                )}
                                                {shift.status === 'Active' && (
                                                    <Button
                                                        variant="outline"
                                                        size="sm"
                                                        onPress={() => updateShiftStatusMutation.mutate({ id: shift.id, status: 'Completed' })}
                                                        className="text-green-700 hover:bg-green-50 border border-green-200 p-1.5 h-8 font-bold"
                                                    >
                                                        Complete
                                                    </Button>
                                                )}
                                                {(shift.status === 'Completed' || shift.status === 'Cancelled') && (
                                                    <span className="text-xs text-muted-foreground italic font-semibold">Archived</span>
                                                )}
                                            </TableCell>
                                        </TableRow>
                                    ))
                                )}
                            </TableBody>
                        </Table>
                        {shiftsData && shiftsData.totalCount > 15 && (
                            <div className="flex items-center justify-between border-t border-border p-4 bg-slate-50/50 dark:bg-slate-800/30">
                                <p className="text-sm font-semibold text-muted-foreground">
                                    Showing {(shiftsPage - 1) * 15 + 1}–{Math.min(shiftsPage * 15, shiftsData.totalCount)} of {shiftsData.totalCount}
                                </p>
                                <div className="flex gap-2">
                                    <Button variant="outline" size="sm" isDisabled={shiftsPage === 1} onPress={() => setShiftsPage(p => p - 1)} className="font-bold">Previous</Button>
                                    <Button variant="outline" size="sm" isDisabled={shiftsPage * 15 >= shiftsData.totalCount} onPress={() => setShiftsPage(p => p + 1)} className="font-bold">Next</Button>
                                </div>
                            </div>
                        )}
                    </div>
                </div>
            )}

            {/* TAB CONTENT: 3. LEAVES */}
            {activeTab === 'leaves' && (
                <div className="space-y-4">
                    <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                        <Table aria-label="Staff Leaves List">
                            <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                                <TableHead isRowHeader className="font-semibold">Staff Name</TableHead>
                                <TableHead>Start Date</TableHead>
                                <TableHead>End Date</TableHead>
                                <TableHead>Leave Reason</TableHead>
                                <TableHead>Approval Status</TableHead>
                                <TableHead>Rejection Note</TableHead>
                                <TableHead className="text-right">Actions</TableHead>
                            </TableHeader>
                            <TableBody>
                                {loadingLeaves ? (
                                    Array.from({ length: 5 }).map((_, i) => (
                                        <TableRow key={i}>
                                            {Array.from({ length: 7 }).map((_, j) => (
                                                <TableCell key={j}>
                                                    <div className="h-4 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                                                </TableCell>
                                            ))}
                                        </TableRow>
                                    ))
                                ) : leavesData?.items.length === 0 ? (
                                    <TableRow>
                                        <TableCell colSpan={7} className="py-12 text-center text-muted-foreground">
                                            No time-off or leave records found. Submit a request using the action button.
                                        </TableCell>
                                    </TableRow>
                                ) : (
                                    leavesData?.items.map((leave) => (
                                        <TableRow key={leave.id} className="hover:bg-slate-50 dark:hover:bg-slate-800/50">
                                            <TableCell className="font-bold text-foreground">{leave.staffName}</TableCell>
                                            <TableCell className="font-medium font-mono text-xs">{new Date(leave.startDate).toLocaleDateString()}</TableCell>
                                            <TableCell className="font-medium font-mono text-xs">{new Date(leave.endDate).toLocaleDateString()}</TableCell>
                                            <TableCell className="font-semibold">{leave.reason}</TableCell>
                                            <TableCell>
                                                <Badge variant={LEAVE_STATUS_BADGE[leave.status] || 'default'}>
                                                    {leave.status}
                                                </Badge>
                                            </TableCell>
                                            <TableCell className="text-destructive font-semibold text-xs max-w-xs truncate">
                                                {leave.rejectionReason || '—'}
                                            </TableCell>
                                            <TableCell className="text-right flex items-center justify-end gap-1.5">
                                                {leave.status === 'Pending' ? (
                                                    <>
                                                        <Button
                                                            variant="outline"
                                                            size="sm"
                                                            onPress={() => handleApproveLeave(leave.id)}
                                                            className="text-green-700 hover:bg-green-50 border border-green-200 p-1.5 h-8 font-bold"
                                                        >
                                                            <CheckCircle2 className="h-3 w-3 mr-1" /> Approve
                                                        </Button>
                                                        <Button
                                                            variant="outline"
                                                            size="sm"
                                                            onPress={() => handleRejectLeaveTrigger(leave.id)}
                                                            className="text-destructive hover:bg-red-50 border border-red-200 p-1.5 h-8 font-bold"
                                                        >
                                                            <XCircle className="h-3 w-3 mr-1" /> Reject
                                                        </Button>
                                                    </>
                                                ) : (
                                                    <span className="text-xs text-muted-foreground italic font-semibold">Processed</span>
                                                )}
                                            </TableCell>
                                        </TableRow>
                                    ))
                                )}
                            </TableBody>
                        </Table>
                        {leavesData && leavesData.totalCount > 15 && (
                            <div className="flex items-center justify-between border-t border-border p-4 bg-slate-50/50 dark:bg-slate-800/30">
                                <p className="text-sm font-semibold text-muted-foreground">
                                    Showing {(leavesPage - 1) * 15 + 1}–{Math.min(leavesPage * 15, leavesData.totalCount)} of {leavesData.totalCount}
                                </p>
                                <div className="flex gap-2">
                                    <Button variant="outline" size="sm" isDisabled={leavesPage === 1} onPress={() => setLeavesPage(p => p - 1)} className="font-bold">Previous</Button>
                                    <Button variant="outline" size="sm" isDisabled={leavesPage * 15 >= leavesData.totalCount} onPress={() => setLeavesPage(p => p + 1)} className="font-bold">Next</Button>
                                </div>
                            </div>
                        )}
                    </div>

                    {/* Reject Dialog Modal */}
                    <DialogTrigger isOpen={rejectLeaveOpen} onOpenChange={setRejectLeaveOpen}>
                        <span />
                        <Dialog className="max-w-md border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] bg-card p-6">
                            <DialogHeader>
                                <DialogTitle className="font-serif italic font-black text-xl text-destructive flex items-center gap-1.5">
                                    <Ban className="h-5 w-5" /> Reject Leave Request
                                </DialogTitle>
                                <DialogDescription className="font-semibold text-muted-foreground">Please provide a reason why this staff leave request is being rejected.</DialogDescription>
                            </DialogHeader>
                            <div className="space-y-4 my-4">
                                <div className="space-y-1">
                                    <Label htmlFor="rj-reason">Rejection Reason *</Label>
                                    <Input id="rj-reason" value={rejectionReason} onChange={e => setRejectionReason(e.target.value)} placeholder="Required staffing levels not met." required />
                                </div>
                            </div>
                            <DialogFooter>
                                <Button onClick={handleRejectLeaveConfirm} isDisabled={approveLeaveMutation.isPending} className="w-full bg-destructive text-destructive-foreground border-border border-2 font-bold shadow-[2px_2px_0px_0px_#2D2824]">
                                    {approveLeaveMutation.isPending ? 'Rejecting...' : 'Reject Leaving Authorization'}
                                </Button>
                            </DialogFooter>
                        </Dialog>
                    </DialogTrigger>
                </div>
            )}
        </div>
    );
}
