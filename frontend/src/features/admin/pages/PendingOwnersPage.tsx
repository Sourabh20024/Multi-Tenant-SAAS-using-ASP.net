import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Users, Check, Loader2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '@/components/ui/table';
import { toast } from 'sonner';
import { adminApi } from '../api/adminApi';

export default function PendingOwnersPage() {
    const queryClient = useQueryClient();

    const { data: owners, isLoading } = useQuery({
        queryKey: ['pending-owners'],
        queryFn: adminApi.getPendingOwners,
    });

    const approveMutation = useMutation({
        mutationFn: (id: string) => adminApi.approveOwner(id),
        onSuccess: () => {
            toast.success('PG Owner approved successfully');
            queryClient.invalidateQueries({ queryKey: ['pending-owners'] });
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || 'Failed to approve PG Owner');
        },
    });

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Header */}
            <div className="flex items-center justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-primary text-primary-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                        <Users className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Pending Owners</h1>
                        <p className="text-sm font-medium text-muted-foreground">Review and approve new PG Owner registration requests</p>
                    </div>
                </div>
            </div>

            {/* Table */}
            <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                <Table aria-label="Pending PG Owners">
                    <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                        <TableHead isRowHeader className="font-semibold">Full Name</TableHead>
                        <TableHead>Email</TableHead>
                        <TableHead>Phone Number</TableHead>
                        <TableHead>Status</TableHead>
                        <TableHead className="text-right">Actions</TableHead>
                    </TableHeader>
                    <TableBody>
                        {isLoading ? (
                            Array.from({ length: 3 }).map((_, i) => (
                                <TableRow key={i}>
                                    {Array.from({ length: 5 }).map((_, j) => (
                                        <TableCell key={j}>
                                            <div className="h-4 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                                        </TableCell>
                                    ))}
                                </TableRow>
                            ))
                        ) : !owners || owners.length === 0 ? (
                            <TableRow>
                                <TableCell colSpan={5} className="py-12 text-center text-slate-400">
                                    No pending PG Owner registration requests found.
                                </TableCell>
                            </TableRow>
                        ) : (
                            owners.map((owner) => (
                                <TableRow key={owner.id}>
                                    <TableCell className="font-medium">{owner.fullName}</TableCell>
                                    <TableCell>{owner.email}</TableCell>
                                    <TableCell>{owner.phoneNumber || 'N/A'}</TableCell>
                                    <TableCell>
                                        <Badge variant="outline" className="border-amber-500 text-amber-500 bg-amber-500/10">
                                            Pending Approval
                                        </Badge>
                                    </TableCell>
                                    <TableCell className="text-right">
                                        <Button
                                            size="sm"
                                            className="gap-1 bg-green-600 hover:bg-green-700 text-white"
                                            onPress={() => approveMutation.mutate(owner.id)}
                                            isDisabled={approveMutation.isPending}
                                        >
                                            {approveMutation.isPending && approveMutation.variables === owner.id ? (
                                                <Loader2 className="h-4 w-4 animate-spin" />
                                            ) : (
                                                <Check className="h-4 w-4" />
                                            )}
                                            Approve
                                        </Button>
                                    </TableCell>
                                </TableRow>
                            ))
                        )}
                    </TableBody>
                </Table>
            </div>
        </div>
    );
}
