import { useParams, useNavigate } from 'react-router-dom';
import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { ChevronLeft, ClipboardList, User, Calendar, Clock, CheckCircle2, MessageSquare, Star, Sparkles, Shield } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Label } from '@/components/ui/label';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { toast } from 'sonner';
import { complaintApi } from '../api/complaintApi';
import type { ComplaintStatus, ComplaintPriority } from '../api/complaint.types';
import { useAuthStore } from '@/store/auth.store';

const STATUS_META: Record<ComplaintStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline'; colorClass: string }> = {
    New: { label: 'New Ticket', variant: 'outline', colorClass: 'text-blue-600 border-blue-200 bg-blue-50' },
    Assigned: { label: 'Assigned', variant: 'secondary', colorClass: 'text-indigo-600 border-indigo-200 bg-indigo-50' },
    InProgress: { label: 'In Progress', variant: 'default', colorClass: 'text-amber-600 border-amber-200 bg-amber-50' },
    WaitingForResident: { label: 'Waiting for Resident', variant: 'outline', colorClass: 'text-purple-600 border-purple-200 bg-purple-50' },
    WaitingForVendor: { label: 'Waiting for Vendor', variant: 'outline', colorClass: 'text-violet-600 border-violet-200 bg-violet-50' },
    Resolved: { label: 'Resolved (Pending Confirmation)', variant: 'secondary', colorClass: 'text-teal-600 border-teal-200 bg-teal-50' },
    Closed: { label: 'Closed & Confirmed', variant: 'secondary', colorClass: 'text-emerald-700 border-emerald-300 bg-emerald-50' },
    Escalated: { label: 'Escalated / Overdue', variant: 'destructive', colorClass: 'text-red-650 border-red-300 bg-red-50 font-bold' },
};

const PRIORITY_META: Record<ComplaintPriority, { label: string; className: string }> = {
    Low: { label: 'Low Priority', className: 'bg-slate-100 text-slate-700 border-slate-200' },
    Medium: { label: 'Medium Priority', className: 'bg-blue-50 text-blue-700 border-blue-200' },
    High: { label: 'High Priority', className: 'bg-amber-50 text-amber-700 border-amber-200' },
    Critical: { label: 'Critical Severity', className: 'bg-red-100 text-red-700 border-red-300 font-bold' },
};

export function ComplaintDetailPage() {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();
    const queryClient = useQueryClient();
    const hasRole = useAuthStore(state => state.hasRole);
    const isTenant = hasRole('Tenant');

    const { data: complaint, isLoading } = useQuery({
        queryKey: ['complaint', id],
        queryFn: () => complaintApi.getById(id!),
        enabled: !!id,
    });

    if (isLoading) {
        return (
            <div className="space-y-4 p-6 font-sans">
                <div className="h-8 w-64 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                <div className="h-48 animate-pulse rounded-xl bg-slate-100 dark:bg-slate-850" />
            </div>
        );
    }

    if (!complaint) {
        return (
            <div className="flex flex-col items-center justify-center p-24 text-slate-400 font-sans">
                <ClipboardList className="mb-4 h-12 w-12" />
                <p className="font-serif italic font-bold">Complaint ticket not found.</p>
                <Button variant="ghost" className="mt-4" onPress={() => navigate('/app/complaints')}>Back to Complaints</Button>
            </div>
        );
    }

    const formatDate = (dateStr: string) => {
        return new Date(dateStr).toLocaleDateString('en-US', {
            year: 'numeric',
            month: 'long',
            day: 'numeric',
        });
    };

    const formatDateTime = (dateStr: string) => {
        return new Date(dateStr).toLocaleString('en-US', {
            year: 'numeric',
            month: 'short',
            day: 'numeric',
            hour: '2-digit',
            minute: '2-digit',
        });
    };

    const isSlaBreached = new Date(complaint.slaExpirationDate) < new Date() && complaint.status !== 'Resolved' && complaint.status !== 'Closed';

    // Filters notes for display: Tenants should not see internal notes
    const visibleNotes = complaint.notes.filter(note => {
        if (isTenant && note.isInternalOnly) return false;
        return true;
    });

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Breadcrumb */}
            <Button variant="ghost" size="sm" className="gap-1 text-slate-500 pb-2 decoration-0" onPress={() => navigate('/app/complaints')}>
                <ChevronLeft className="h-4 w-4" />
                Complaints list
            </Button>

            {/* Header */}
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-slate-100 text-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                        <ClipboardList className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Ticket #{complaint.complaintNumber}</h1>
                        <p className="text-sm font-medium text-muted-foreground">{complaint.title}</p>
                    </div>
                </div>
                <div className="flex items-center gap-3">
                    <span className={`inline-block text-xs border rounded-full px-3 py-1 font-semibold ${PRIORITY_META[complaint.priority]?.className ?? ''}`}>
                        {PRIORITY_META[complaint.priority]?.label ?? complaint.priority}
                    </span>
                    <Badge variant={STATUS_META[complaint.status]?.variant ?? 'outline'} className="text-sm px-3 py-1">
                        {STATUS_META[complaint.status]?.label ?? complaint.status}
                    </Badge>
                </div>
            </div>

            <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
                {/* Details Section */}
                <div className="lg:col-span-2 space-y-6">
                    {/* SLA alert if breached */}
                    {isSlaBreached && (
                        <div className="p-4 bg-red-50 border-2 border-red-300 text-red-800 rounded font-semibold text-xs flex gap-2 items-center">
                            <Clock className="h-4 w-4 animate-bounce shrink-0" />
                            <span>Warning: Action SLA has breached! Targeted resolution date was {formatDate(complaint.slaExpirationDate)}.</span>
                        </div>
                    )}

                    {/* Description Panel */}
                    <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-4">
                        <h2 className="text-lg font-serif font-black italic text-primary pb-2 border-b border-border/10">Issue Description</h2>
                        <p className="text-sm font-medium text-foreground whitespace-pre-wrap leading-relaxed">
                            {complaint.description}
                        </p>
                        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 pt-4 border-t border-border/10 text-xs">
                            <div className="flex items-center gap-2 text-muted-foreground font-semibold">
                                <User className="h-4 w-4" />
                                <span>Reported by: <strong className="text-foreground">{complaint.residentName ?? 'Anonymous Resident'}</strong></span>
                            </div>
                            <div className="flex items-center gap-2 text-muted-foreground font-semibold">
                                <Calendar className="h-4 w-4" />
                                <span>Reported on: <strong className="text-foreground">{formatDate(complaint.createdAt)}</strong></span>
                            </div>
                        </div>
                    </div>

                    {/* Resolution Summary if solved */}
                    {complaint.resolutionSummary && (
                        <div className="bg-emerald-50/50 p-5 rounded border-2 border-emerald-400/80 shadow-[4px_4px_0px_0px_#10B981] space-y-2">
                            <div className="flex gap-2 items-center text-emerald-800 font-black font-serif italic text-sm">
                                <CheckCircle2 className="h-5 w-5 text-emerald-600" />
                                <h3>Resolution Summary Details</h3>
                            </div>
                            <p className="text-sm text-slate-800 font-medium whitespace-pre-wrap pl-7">
                                {complaint.resolutionSummary}
                            </p>
                            {complaint.resolvedAt && (
                                <p className="text-[10px] text-emerald-600 pl-7 font-mono font-bold">Resolved At: {formatDateTime(complaint.resolvedAt)}</p>
                            )}
                        </div>
                    )}

                    {/* Discussion & Notes Section */}
                    <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-4">
                        <div className="flex justify-between items-center pb-2 border-b border-border/10">
                            <h2 className="text-lg font-serif font-black italic text-primary flex items-center gap-2">
                                <MessageSquare className="h-5 w-5" /> Activity Log & Notes
                            </h2>
                            {!isTenant && (
                                <span className="text-[10px] uppercase font-bold bg-indigo-50 text-indigo-700 px-2 py-0.5 border border-indigo-200 rounded">
                                    Management View
                                </span>
                            )}
                        </div>

                        {visibleNotes.length === 0 ? (
                            <p className="text-sm text-muted-foreground text-center py-6 font-medium">No activity notes recorded yet.</p>
                        ) : (
                            <div className="space-y-4 relative before:absolute before:left-3 before:top-2 before:bottom-2 before:w-[2px] before:bg-border">
                                {visibleNotes.map((note) => (
                                    <div key={note.id} className="relative pl-7 text-sm">
                                        <div className="absolute left-[8px] top-[5px] h-[10px] w-[10px] rounded-full border-2 border-border bg-background" />
                                        <div className="flex flex-wrap items-center gap-1.5 font-bold text-xs text-primary pb-0.5">
                                            <span>{note.staffName || 'Staff Agent'}</span>
                                            {note.isInternalOnly && (
                                                <span className="text-[9px] bg-red-100 text-red-700 border border-red-200 px-1 rounded font-bold tracking-wider uppercase">
                                                    Internal Staff Only
                                                </span>
                                            )}
                                        </div>
                                        <p className="text-slate-800 font-medium bg-slate-50 dark:bg-slate-900/50 p-2.5 rounded border border-slate-200 dark:border-slate-800 mt-1">
                                            {note.noteText}
                                        </p>
                                        <p className="text-[9px] text-muted-foreground mt-1 font-mono">{formatDateTime(note.createdAt)}</p>
                                    </div>
                                ))}
                            </div>
                        )}
                    </div>

                    {/* Resident Feedback Section */}
                    {complaint.status === 'Resolved' && isTenant && !complaint.feedback && (
                        <FeedbackSubmissionPanel complaintId={complaint.id} queryClient={queryClient} />
                    )}

                    {complaint.feedback && (
                        <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-4">
                            <h2 className="text-lg font-serif font-black italic text-primary pb-2 border-b border-border/10 flex items-center gap-2">
                                <Sparkles className="h-5 w-5 text-amber-500" /> Resident Feedback
                            </h2>
                            <div className="flex items-center gap-1 text-amber-500">
                                {Array.from({ length: 5 }).map((_, i) => (
                                    <Star
                                        key={i}
                                        className={`h-5 w-5 ${i < complaint.feedback!.rating ? 'fill-amber-500' : 'text-slate-200'}`}
                                    />
                                ))}
                                <span className="text-sm font-bold text-slate-700 ml-2">({complaint.feedback.rating}/5 Rating)</span>
                            </div>
                            {complaint.feedback.comments && (
                                <p className="text-sm font-medium text-slate-800 italic bg-amber-50/20 p-3 border border-dashed border-amber-200 rounded">
                                    "{complaint.feedback.comments}"
                                </p>
                            )}
                            <p className="text-[10px] text-muted-foreground font-mono">Submitted on: {formatDateTime(complaint.feedback.createdAt)}</p>
                        </div>
                    )}
                </div>

                {/* Sidebar Actions */}
                <div className="space-y-6">
                    {/* General Ticket Metadata */}
                    <div className="bg-card p-5 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-3 text-sm">
                        <h3 className="font-bold text-slate-700 uppercase tracking-widest text-xs border-b border-border/10 pb-2">Ticket Info</h3>
                        <div className="space-y-2 font-medium">
                            <div className="flex justify-between">
                                <span className="text-muted-foreground text-xs">Category</span>
                                <span className="font-bold text-foreground">{complaint.category}</span>
                            </div>
                            <div className="flex justify-between">
                                <span className="text-muted-foreground text-xs">Property</span>
                                <span className="font-bold text-primary">{complaint.propertyName}</span>
                            </div>
                            <div className="flex justify-between">
                                <span className="text-muted-foreground text-xs">Assignee</span>
                                <span className="font-bold text-foreground">{complaint.assignedStaffName ?? 'Unassigned'}</span>
                            </div>
                            <div className="flex justify-between">
                                <span className="text-muted-foreground text-xs">SLA Target Date</span>
                                <span className="font-semibold text-foreground">{formatDate(complaint.slaExpirationDate)}</span>
                            </div>
                        </div>
                    </div>

                    {/* Actions Panel for Staff / Admins */}
                    {!isTenant && (
                        <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-5">
                            <h2 className="text-md font-serif font-black italic text-primary pb-2 border-b border-border/10 flex items-center gap-1.5">
                                <Shield className="h-4 w-4" /> Management Console
                            </h2>

                            {/* Assign Work */}
                            <AssignStaffSection complaintId={complaint.id} queryClient={queryClient} currentStaffId={complaint.assignedStaffId} />

                            {/* Update Status */}
                            <UpdateStatusSection complaintId={complaint.id} currentStatus={complaint.status} queryClient={queryClient} />

                            {/* Add Work Note */}
                            <AddStaffNoteSection complaintId={complaint.id} queryClient={queryClient} />
                        </div>
                    )}

                    {/* Actions for Residents */}
                    {isTenant && (
                        <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-4">
                            <h2 className="text-md font-serif font-black italic text-primary pb-2 border-b border-border/10">Actions</h2>
                            <div className="flex flex-col gap-2">
                                {complaint.status === 'Resolved' && (
                                    <CloseTicketButton complaintId={complaint.id} queryClient={queryClient} />
                                )}
                                <AddPublicNoteSection complaintId={complaint.id} queryClient={queryClient} />
                            </div>
                        </div>
                    )}
                </div>
            </div>
        </div>
    );
}

// ── Assign Staff Section ────────────────────────────────────────────────────────
function AssignStaffSection({ complaintId, currentStaffId, queryClient }: { complaintId: string; currentStaffId: string | null; queryClient: any }) {
    const user = useAuthStore(state => state.user);
    const [staffId, setStaffId] = useState(currentStaffId || '');
    const [priority, setPriority] = useState<ComplaintPriority>('Medium');

    const MOCK_STAFF = [
        { id: user?.id || '', name: 'Assign to Myself (Owner/Manager)' },
        { id: 'a1b2c3d4-e5f6-7a8b-9c0d-1e2f3a4b5c6d', name: 'John Doe (Maintenance)' },
        { id: 'b2c3d4e5-f6a7-8b9c-0d1e-2f3a4b5c6d7e', name: 'Jane Smith (Electricity)' },
        { id: 'c3d4e5f6-a7b8-9c0d-1e2f-3a4b5c6d7e8f', name: 'Bob Johnson (Plumbing)' }
    ];

    const mutation = useMutation({
        mutationFn: () => complaintApi.assign(complaintId, { staffId, priority }),
        onSuccess: () => {
            toast.success('Complaint assigned successfully.');
            queryClient.invalidateQueries({ queryKey: ['complaint', complaintId] });
            queryClient.invalidateQueries({ queryKey: ['complaints'] });
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Assignment failed.');
        }
    });

    const handleAssign = (e: React.FormEvent) => {
        e.preventDefault();
        if (!staffId) {
            toast.error('Please choose a staff agent.');
            return;
        }
        mutation.mutate();
    };

    return (
        <form onSubmit={handleAssign} className="space-y-3 pt-1">
            <div className="space-y-1">
                <Label htmlFor="assign-staff-id" className="text-xs font-bold text-slate-600 block">Assign Ticket Agent *</Label>
                <select
                    id="assign-staff-id"
                    className="w-full rounded-md border border-border px-3 py-1.5 text-xs bg-background"
                    value={staffId}
                    onChange={e => setStaffId(e.target.value)}
                    required
                >
                    <option value="">-- Select Member --</option>
                    {MOCK_STAFF.map(st => (
                        <option key={st.id} value={st.id}>{st.name}</option>
                    ))}
                </select>
            </div>
            <div className="space-y-1">
                <Label htmlFor="assign-priority" className="text-xs font-bold text-slate-600 block">Re-Evaluate Priority *</Label>
                <select
                    id="assign-priority"
                    className="w-full rounded-md border border-border px-3 py-1.5 text-xs bg-background"
                    value={priority}
                    onChange={e => setPriority(e.target.value as ComplaintPriority)}
                    required
                >
                    <option value="Low">Low</option>
                    <option value="Medium">Medium</option>
                    <option value="High">High</option>
                    <option value="Critical">Critical</option>
                </select>
            </div>
            <Button type="submit" variant="outline" size="sm" className="w-full text-xs font-bold h-8" isDisabled={mutation.isPending}>
                {mutation.isPending ? 'Assigning...' : 'Update Assignment'}
            </Button>
        </form>
    );
}

// ── Update Status Section ────────────────────────────────────────────────────────
function UpdateStatusSection({ complaintId, currentStatus, queryClient }: { complaintId: string; currentStatus: ComplaintStatus; queryClient: any }) {
    const [status, setStatus] = useState<ComplaintStatus>(currentStatus);
    const [resolutionSummary, setResolutionSummary] = useState('');

    const mutation = useMutation({
        mutationFn: () => complaintApi.updateStatus(complaintId, {
            status,
            resolutionSummary: status === 'Resolved' ? resolutionSummary : undefined
        }),
        onSuccess: () => {
            toast.success('Complaint status updated successfully!');
            queryClient.invalidateQueries({ queryKey: ['complaint', complaintId] });
            queryClient.invalidateQueries({ queryKey: ['complaints'] });
            queryClient.invalidateQueries({ queryKey: ['complaint-dashboard'] });
            setResolutionSummary('');
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Status update failed.');
        }
    });

    const handleUpdate = (e: React.FormEvent) => {
        e.preventDefault();
        if (status === 'Resolved' && !resolutionSummary.trim()) {
            toast.error('Resolution summary is required to resolve a complaint.');
            return;
        }
        mutation.mutate();
    };

    const STATUSES: ComplaintStatus[] = ['Assigned', 'InProgress', 'WaitingForResident', 'WaitingForVendor', 'Resolved', 'Escalated'];

    return (
        <form onSubmit={handleUpdate} className="space-y-3 pt-3 border-t border-border/10">
            <div className="space-y-1">
                <Label htmlFor="update-status-select" className="text-xs font-bold text-slate-600 block">Progress Ticket State *</Label>
                <select
                    id="update-status-select"
                    className="w-full rounded-md border border-border px-3 py-1.5 text-xs bg-background"
                    value={status}
                    onChange={e => setStatus(e.target.value as ComplaintStatus)}
                    required
                >
                    {STATUSES.map(st => (
                        <option key={st} value={st}>{st === 'Resolved' ? 'Resolve & Save Details' : st}</option>
                    ))}
                </select>
            </div>

            {status === 'Resolved' && (
                <div className="space-y-1">
                    <Label htmlFor="resolution-summary-text" className="text-xs font-bold text-slate-600 block">Resolution Action Summary *</Label>
                    <Textarea
                        id="resolution-summary-text"
                        placeholder="Detail what measures were implemented to resolve the problem..."
                        value={resolutionSummary}
                        onChange={e => setResolutionSummary(e.target.value)}
                        className="text-xs min-h-[70px]"
                        required
                    />
                </div>
            )}

            <Button type="submit" className="w-full text-xs font-bold h-8 bg-accent hover:bg-accent/80 text-foreground" isDisabled={mutation.isPending}>
                {mutation.isPending ? 'Updating...' : 'Advance Status'}
            </Button>
        </form>
    );
}

// ── Add Staff Note Section ───────────────────────────────────────────────────────
function AddStaffNoteSection({ complaintId, queryClient }: { complaintId: string; queryClient: any }) {
    const [noteText, setNoteText] = useState('');
    const [isInternalOnly, setIsInternalOnly] = useState(true);

    const mutation = useMutation({
        mutationFn: () => complaintApi.addNote(complaintId, { noteText, isInternalOnly }),
        onSuccess: () => {
            toast.success('Staff note added successfully!');
            queryClient.invalidateQueries({ queryKey: ['complaint', complaintId] });
            setNoteText('');
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Failed to add note.');
        }
    });

    const handleAdd = (e: React.FormEvent) => {
        e.preventDefault();
        if (!noteText.trim()) return;
        mutation.mutate();
    };

    return (
        <form onSubmit={handleAdd} className="space-y-3 pt-3 border-t border-border/10">
            <div className="space-y-1">
                <Label htmlFor="staff-note-text" className="text-xs font-bold text-slate-600 block">Logging Log Note</Label>
                <Textarea
                    id="staff-note-text"
                    placeholder="Record notes detailing vendor call, updates or resident coordination..."
                    value={noteText}
                    onChange={e => setNoteText(e.target.value)}
                    className="text-xs min-h-[60px]"
                    required
                />
            </div>
            <div className="flex items-center gap-2">
                <input
                    type="checkbox"
                    id="is-internal-checkbox"
                    className="rounded border-border bg-background focus:ring-primary"
                    checked={isInternalOnly}
                    onChange={e => setIsInternalOnly(e.target.checked)}
                />
                <Label htmlFor="is-internal-checkbox" className="text-xs font-bold text-slate-500 cursor-pointer select-none">
                    Hide from Resident (Internal Note)
                </Label>
            </div>
            <Button type="submit" variant="outline" size="sm" className="w-full text-xs font-bold h-8" isDisabled={mutation.isPending}>
                Send Log Note
            </Button>
        </form>
    );
}

// ── Add Public Note Section (for Residents) ──────────────────────────────────────
function AddPublicNoteSection({ complaintId, queryClient }: { complaintId: string; queryClient: any }) {
    const [noteText, setNoteText] = useState('');

    const mutation = useMutation({
        mutationFn: () => complaintApi.addNote(complaintId, { noteText, isInternalOnly: false }),
        onSuccess: () => {
            toast.success('Message sent to management!');
            queryClient.invalidateQueries({ queryKey: ['complaint', complaintId] });
            setNoteText('');
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Failed to send note.');
        }
    });

    const handleAdd = (e: React.FormEvent) => {
        e.preventDefault();
        if (!noteText.trim()) return;
        mutation.mutate();
    };

    return (
        <form onSubmit={handleAdd} className="space-y-2 mt-2">
            <div className="space-y-1">
                <Label htmlFor="res-note-text" className="text-xs font-bold text-slate-600 block">Message Management</Label>
                <Textarea
                    id="res-note-text"
                    placeholder="Provide additional details or request updates..."
                    value={noteText}
                    onChange={e => setNoteText(e.target.value)}
                    className="text-xs min-h-[60px]"
                    required
                />
            </div>
            <Button type="submit" variant="outline" size="sm" className="w-full text-xs font-bold h-8" isDisabled={mutation.isPending}>
                Send Message
            </Button>
        </form>
    );
}

// ── Feedback Submission Panel ────────────────────────────────────────────────────
function FeedbackSubmissionPanel({ complaintId, queryClient }: { complaintId: string; queryClient: any }) {
    const [rating, setRating] = useState(5);
    const [comments, setComments] = useState('');

    const mutation = useMutation({
        mutationFn: () => complaintApi.submitFeedback(complaintId, { rating, comments }),
        onSuccess: () => {
            toast.success('Thank you! Feedback received successfully.');
            queryClient.invalidateQueries({ queryKey: ['complaint', complaintId] });
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Failed.');
        }
    });

    return (
        <div className="bg-card p-6 rounded border-2 border-border shadow-[4px_4px_0px_0px_#2D2824] space-y-4">
            <h2 className="text-lg font-serif font-black italic text-primary pb-2 border-b border-border/10">Submit Resolution Feedback</h2>
            <p className="text-xs text-muted-foreground font-semibold">How satisfied are you with our resolution process for this issue?</p>
            <div className="flex gap-2">
                {Array.from({ length: 5 }).map((_, i) => {
                    const stars = i + 1;
                    return (
                        <button
                            key={i}
                            type="button"
                            onClick={() => setRating(stars)}
                            className="p-1 hover:scale-110 active:scale-95 transition"
                        >
                            <Star
                                className={`h-6 w-6 ${stars <= rating ? 'fill-amber-500 text-amber-500' : 'text-slate-350'}`}
                            />
                        </button>
                    );
                })}
            </div>
            <div className="space-y-1">
                <Label htmlFor="fb-comment" className="text-xs font-semibold">Comments</Label>
                <Input
                    id="fb-comment"
                    placeholder="Add details on response speed, staff behavior, work quality..."
                    value={comments}
                    onChange={e => setComments(e.target.value)}
                />
            </div>
            <Button
                onPress={() => mutation.mutate()}
                isDisabled={mutation.isPending}
                className="bg-primary text-primary-foreground font-bold text-xs"
            >
                Submit Feedback
            </Button>
        </div>
    );
}

// ── Close Ticket Button (For Residents) ──────────────────────────────────────────
function CloseTicketButton({ complaintId, queryClient }: { complaintId: string; queryClient: any }) {
    const mutation = useMutation({
        mutationFn: () => complaintApi.updateStatus(complaintId, { status: 'Closed' }),
        onSuccess: () => {
            toast.success('Ticket closed and archived.');
            queryClient.invalidateQueries({ queryKey: ['complaint', complaintId] });
            queryClient.invalidateQueries({ queryKey: ['complaints'] });
            queryClient.invalidateQueries({ queryKey: ['complaint-dashboard'] });
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Failed.');
        }
    });

    return (
        <Button
            onPress={() => mutation.mutate()}
            isDisabled={mutation.isPending}
            className="w-full text-xs font-bold h-9 bg-emerald-600 hover:bg-emerald-700 text-white"
        >
            Confirm & Close Ticket
        </Button>
    );
}

export default ComplaintDetailPage;
