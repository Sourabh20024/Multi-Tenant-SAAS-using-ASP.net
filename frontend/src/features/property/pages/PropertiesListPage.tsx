import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { Building2, Plus, Search, Filter } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '@/components/ui/table';
import {
    Select,
    SelectContent,
    SelectItem,
    SelectTrigger,
    SelectValue,
} from '@/components/ui/select';
import {
    AlertDialogAction,
    AlertDialogCancel,
    AlertDialogContent,
    AlertDialogDescription,
    AlertDialogFooter,
    AlertDialogHeader,
    AlertDialogTitle,
    AlertDialogTrigger,
} from '@/components/ui/alert-dialog';
import { toast } from 'sonner';
import { propertyApi, type PropertySummary } from '../api/propertyApi';
import type { PropertyStatus } from '../api/property.types';
import { PropertyForm } from '../components/PropertyForm';

const statusBadge: Record<PropertyStatus, { label: string; variant: 'default' | 'secondary' | 'destructive' | 'outline' }> = {
    Active: { label: 'Active', variant: 'default' },
    Inactive: { label: 'Inactive', variant: 'secondary' },
    UnderMaintenance: { label: 'Maintenance', variant: 'destructive' },
};

export function PropertiesListPage() {
    const navigate = useNavigate();
    const queryClient = useQueryClient();
    const [page, setPage] = useState(1);
    const [city, setCity] = useState('');
    const [status, setStatus] = useState<PropertyStatus | 'All'>('All');

    const { data, isLoading } = useQuery({
        queryKey: ['properties', page, city, status],
        queryFn: () => propertyApi.list({
            page,
            pageSize: 20,
            city: city || undefined,
            status: status === 'All' ? undefined : status,
        }),
    });

    const archiveMutation = useMutation({
        mutationFn: (id: string) => propertyApi.archive(id),
        onSuccess: () => {
            toast.success('Property archived successfully');
            queryClient.invalidateQueries({ queryKey: ['properties'] });
        },
        onError: () => toast.error('Failed to archive property'),
    });

    return (
        <div className="space-y-6 p-6 font-sans">
            {/* Header */}
            <div className="flex items-center justify-between border-b-2 border-border/10 pb-5">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded border-2 border-border bg-primary text-primary-foreground shadow-[2px_2px_0px_0px_#2D2824]">
                        <Building2 className="h-6 w-6" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-serif font-black italic text-primary">Properties</h1>
                        <p className="text-sm font-medium text-muted-foreground">Manage your PG properties, floors, rooms and beds</p>
                    </div>
                </div>
                <PropertyForm
                    trigger={
                        <Button className="gap-2">
                            <Plus className="h-4 w-4" />
                            Add Property
                        </Button>
                    }
                />
            </div>

            {/* Filters */}
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center bg-card p-4 rounded border-2 border-border shadow-[3px_3px_0px_0px_#2D2824]">
                <div className="relative flex-1">
                    <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                    <Input
                        id="property-search-city"
                        placeholder="Filter by city..."
                        value={city}
                        onChange={(e: React.ChangeEvent<HTMLInputElement>) => { setCity(e.target.value); setPage(1); }}
                        className="pl-9"
                    />
                </div>
                <div className="flex items-center gap-2">
                    <Filter className="h-4 w-4 text-muted-foreground" />
                    <Select selectedKey={status} onSelectionChange={(key: React.Key | null) => { if (key) { setStatus(key as PropertyStatus | 'All'); setPage(1); } }}>
                        <SelectTrigger id="property-status-filter" className="w-[160px]">
                            <SelectValue />
                        </SelectTrigger>
                        <SelectContent>
                            <SelectItem id="All">All Statuses</SelectItem>
                            <SelectItem id="Active">Active</SelectItem>
                            <SelectItem id="Inactive">Inactive</SelectItem>
                            <SelectItem id="UnderMaintenance">Maintenance</SelectItem>
                        </SelectContent>
                    </Select>
                </div>
            </div>

            {/* Table */}
            <div className="rounded border-2 border-border bg-card shadow-[4px_4px_0px_0px_#2D2824] overflow-hidden">
                <Table aria-label="Properties List">
                    <TableHeader className="bg-slate-50 dark:bg-slate-800/50">
                        <TableHead isRowHeader className="font-semibold">Property</TableHead>
                        <TableHead>City</TableHead>
                        <TableHead>State</TableHead>
                        <TableHead className="text-center">Floors</TableHead>
                        <TableHead className="text-center">Beds (Occupied/Total)</TableHead>
                        <TableHead>Status</TableHead>
                        <TableHead className="text-right">Actions</TableHead>
                    </TableHeader>
                    <TableBody>
                        {isLoading ? (
                            Array.from({ length: 5 }).map((_, i) => (
                                <TableRow key={i}>
                                    {Array.from({ length: 7 }).map((_, j) => (
                                        <TableCell key={j}>
                                            <div className="h-4 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                                        </TableCell>
                                    ))}
                                </TableRow>
                            ))
                        ) : data?.items.length === 0 ? (
                            <TableRow>
                                <TableCell colSpan={7} className="py-12 text-center text-slate-400">
                                    No properties found. Add your first property to get started.
                                </TableCell>
                            </TableRow>
                        ) : (
                            data?.items.map((property: PropertySummary) => (
                                <TableRow
                                    key={property.id}
                                    className="cursor-pointer hover:bg-slate-50 dark:hover:bg-slate-800/50"
                                    onClick={() => navigate(`/app/properties/${property.id}`)}
                                >
                                    <TableCell className="font-medium">{property.name}</TableCell>
                                    <TableCell>{property.city}</TableCell>
                                    <TableCell>{property.state}</TableCell>
                                    <TableCell className="text-center">{property.totalFloors}</TableCell>
                                    <TableCell className="text-center">
                                        <span className="font-semibold text-slate-700 dark:text-slate-300">
                                            {property.occupiedBeds}
                                        </span>
                                        <span className="text-slate-400"> / </span>
                                        <span className="text-slate-500">
                                            {property.totalBeds}
                                        </span>
                                    </TableCell>
                                    <TableCell>
                                        <Badge variant={statusBadge[property.status]?.variant || 'outline'}>
                                            {statusBadge[property.status]?.label || String(property.status)}
                                        </Badge>
                                    </TableCell>
                                    <TableCell className="text-right">
                                        <Button
                                            variant="ghost"
                                            size="sm"
                                            onPress={() => navigate(`/app/properties/${property.id}`)}
                                        >
                                            View
                                        </Button>
                                        <AlertDialogTrigger>
                                            <Button
                                                variant="ghost"
                                                size="sm"
                                                className="text-red-500 hover:text-red-600"
                                            >
                                                Archive
                                            </Button>
                                            <AlertDialogContent isDismissable>
                                                <AlertDialogHeader>
                                                    <AlertDialogTitle>Archive Property?</AlertDialogTitle>
                                                    <AlertDialogDescription>
                                                        This will deactivate the property. All data is retained and the property can be reactivated later.
                                                    </AlertDialogDescription>
                                                </AlertDialogHeader>
                                                <AlertDialogFooter>
                                                    <AlertDialogCancel>Cancel</AlertDialogCancel>
                                                    <AlertDialogAction
                                                        className="bg-red-600 hover:bg-red-700"
                                                        onPress={() => archiveMutation.mutate(property.id)}
                                                    >
                                                        Archive
                                                    </AlertDialogAction>
                                                </AlertDialogFooter>
                                            </AlertDialogContent>
                                        </AlertDialogTrigger>
                                    </TableCell>
                                </TableRow>
                            ))
                        )}
                    </TableBody>
                </Table>

                {/* Pagination */}
                {data && data.totalPages > 1 && (
                    <div className="flex items-center justify-between border-t border-slate-100 p-4 dark:border-slate-800">
                        <p className="text-sm text-slate-500">
                            Showing {(page - 1) * 20 + 1}–{Math.min(page * 20, data.totalCount)} of {data.totalCount}
                        </p>
                        <div className="flex gap-2">
                            <Button variant="outline" size="sm" isDisabled={page === 1} onPress={() => setPage(p => p - 1)}>
                                Previous
                            </Button>
                            <Button variant="outline" size="sm" isDisabled={page === data.totalPages} onPress={() => setPage(p => p + 1)}>
                                Next
                            </Button>
                        </div>
                    </div>
                )}
            </div>
        </div>
    );
}
