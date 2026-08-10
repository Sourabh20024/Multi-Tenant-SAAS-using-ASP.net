import { useParams, useNavigate } from 'react-router-dom';
import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { ChevronLeft, Building2, Layers, DoorOpen, Bed, Plus, Loader2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import {
    Accordion,
    AccordionContent,
    AccordionItem,
    AccordionTrigger,
} from '@/components/ui/accordion';
import {
    Dialog,
    DialogHeader,
    DialogTitle,
    DialogDescription,
    DialogFooter,
    DialogTrigger,
} from '@/components/ui/dialog';
import { Label } from '@/components/ui/label';
import { Input } from '@/components/ui/input';
import { toast } from 'sonner';
import { propertyApi } from '../api/propertyApi';
import { BedStatusBadge } from '../components/BedStatusBadge';
import type { BedStatus, RoomStatus } from '../api/property.types';

const roomStatusColor: Record<RoomStatus, string> = {
    Available: 'text-green-600',
    PartiallyOccupied: 'text-amber-600',
    FullyOccupied: 'text-red-600',
    UnderMaintenance: 'text-slate-400',
};

export function PropertyDetailPage() {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();

    const { data: property, isLoading } = useQuery({
        queryKey: ['property', id],
        queryFn: () => propertyApi.getById(id!),
        enabled: !!id,
    });

    const { data: availableBeds } = useQuery({
        queryKey: ['available-beds', id],
        queryFn: () => propertyApi.getAvailableBeds(id!),
        enabled: !!id,
    });

    if (isLoading) {
        return (
            <div className="space-y-4 p-6">
                <div className="h-8 w-64 animate-pulse rounded bg-slate-100 dark:bg-slate-800" />
                <div className="h-32 animate-pulse rounded-xl bg-slate-100 dark:bg-slate-800" />
            </div>
        );
    }

    if (!property) {
        return (
            <div className="flex flex-col items-center justify-center p-24 text-slate-400">
                <Building2 className="mb-4 h-12 w-12" />
                <p>Property not found.</p>
                <Button variant="ghost" className="mt-4" onClick={() => navigate('/properties')}>Back to Properties</Button>
            </div>
        );
    }

    const totalRooms = property.floors.reduce((acc, f) => acc + f.roomCount, 0);

    return (
        <div className="space-y-6 p-6">
            {/* Breadcrumb */}
            <Button variant="ghost" size="sm" className="gap-1 text-slate-500" onClick={() => navigate('/properties')}>
                <ChevronLeft className="h-4 w-4" />
                Properties
            </Button>

            {/* Header */}
            <div className="flex items-start justify-between">
                <div className="flex items-center gap-4">
                    <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-blue-600">
                        <Building2 className="h-6 w-6 text-white" />
                    </div>
                    <div>
                        <h1 className="text-2xl font-semibold text-slate-900 dark:text-slate-100">{property.name}</h1>
                        <p className="text-sm text-slate-500">{property.address}, {property.city}, {property.state} — {property.pinCode}</p>
                    </div>
                </div>
                <Badge variant={property.isActive ? 'default' : 'secondary'}>
                    {property.status}
                </Badge>
            </div>

            {/* KPI Cards */}
            <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
                {[
                    { icon: Layers, label: 'Floors', value: property.totalFloors },
                    { icon: DoorOpen, label: 'Total Rooms', value: totalRooms },
                    { icon: Bed, label: 'Available Beds', value: availableBeds?.length ?? '—' },
                    { icon: Building2, label: 'Contact', value: property.contactPhone ?? 'N/A' },
                ].map(({ icon: Icon, label, value }) => (
                    <div key={label} className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm dark:border-slate-800 dark:bg-slate-900">
                        <div className="flex items-center gap-2 text-slate-500 text-xs mb-1">
                            <Icon className="h-3.5 w-3.5" />
                            {label}
                        </div>
                        <p className="text-2xl font-bold text-slate-900 dark:text-slate-100">{value}</p>
                    </div>
                ))}
            </div>

            {/* Tabs */}
            <Tabs defaultSelectedKey="floors">
                <div className="flex items-center justify-between border-b border-slate-200 pb-2 dark:border-slate-800">
                    <TabsList>
                        <TabsTrigger id="floors">Floors & Rooms</TabsTrigger>
                        <TabsTrigger id="beds">Available Beds ({availableBeds?.length ?? 0})</TabsTrigger>
                    </TabsList>
                    <AddFloorDialog propertyId={property.id} />
                </div>

                {/* Floor → Room → Bed Tree */}
                <TabsContent id="floors" className="mt-4">
                    {property.floors.length === 0 ? (
                        <div className="rounded-xl border border-dashed border-slate-300 p-12 text-center text-slate-400 dark:border-slate-700 flex flex-col items-center gap-4">
                            <p>No floors added yet. Start by defining your first floor level.</p>
                            <AddFloorDialog propertyId={property.id} />
                        </div>
                    ) : (
                        <Accordion className="space-y-2">
                            {property.floors.map(floor => (
                                <AccordionItem
                                    key={floor.id}
                                    id={floor.id}
                                    className="rounded-xl border border-slate-200 bg-white px-4 shadow-sm dark:border-slate-800 dark:bg-slate-900"
                                >
                                    <AccordionTrigger>
                                        <div className="flex items-center gap-3">
                                            <Layers className="h-4 w-4 text-blue-600" />
                                            <span className="font-medium">{floor.floorName}</span>
                                            <Badge variant="outline" className="ml-2 text-xs">
                                                {floor.roomCount} room{floor.roomCount !== 1 ? 's' : ''}
                                            </Badge>
                                        </div>
                                    </AccordionTrigger>
                                    <AccordionContent>
                                        <div className="pb-4">
                                            <div className="flex justify-between items-center mb-3">
                                                <h4 className="text-xs font-semibold text-slate-500 uppercase tracking-wider">Rooms configuration</h4>
                                                <AddRoomDialog propertyId={property.id} floorId={floor.id} />
                                            </div>
                                            {!floor.rooms || floor.rooms.length === 0 ? (
                                                <div className="py-6 text-center text-sm text-slate-400">
                                                    No rooms on this floor yet. Click "Add Room" to create one.
                                                </div>
                                            ) : (
                                                <div className="grid gap-3 pb-2 pt-1 sm:grid-cols-2 lg:grid-cols-3">
                                                    {floor.rooms.map(room => (
                                                        <div
                                                            key={room.id}
                                                            className="rounded-lg border border-slate-200 p-3 bg-slate-50/50 dark:border-slate-800 dark:bg-slate-950/20 flex flex-col justify-between"
                                                        >
                                                            <div>
                                                                <div className="flex items-center justify-between">
                                                                    <div className="flex items-center gap-2">
                                                                        <DoorOpen className="h-4 w-4 text-slate-400" />
                                                                        <span className="font-semibold text-sm">Room {room.roomNumber}</span>
                                                                    </div>
                                                                    <span className={`text-[11px] font-medium leading-none ${roomStatusColor[room.status]}`}>
                                                                        {room.status}
                                                                    </span>
                                                                </div>
                                                                <p className="mt-1 text-xs text-slate-500">{room.roomType} · Max Capacity: {room.capacity}</p>
                                                                <p className="text-xs text-slate-500 font-semibold mt-0.5">₹{room.monthlyRent.toLocaleString()}/mo</p>

                                                                {/* List of beds in the room */}
                                                                {room.beds && room.beds.length > 0 && (
                                                                    <div className="mt-3 space-y-1">
                                                                        <p className="text-[10px] uppercase font-bold text-slate-400">Beds</p>
                                                                        <div className="grid grid-cols-2 gap-1.5">
                                                                            {room.beds.map(bed => (
                                                                                <div key={bed.id} className="flex items-center justify-between px-2 py-1 rounded border border-slate-200 bg-white text-xs dark:border-slate-800 dark:bg-slate-900 shadow-sm">
                                                                                    <span className="font-medium text-[11px] text-slate-700 dark:text-slate-300">Bed {bed.bedLabel}</span>
                                                                                    <span className={`text-[9px] px-1 rounded-sm font-semibold leading-normal ${bed.isAvailable ? 'bg-green-100 text-green-800 dark:bg-green-900/30 dark:text-green-300' : 'bg-red-100 text-red-800 dark:bg-red-900/30 dark:text-red-300'}`}>
                                                                                        {bed.status}
                                                                                    </span>
                                                                                </div>
                                                                            ))}
                                                                        </div>
                                                                    </div>
                                                                )}
                                                            </div>
                                                            <div className="mt-4 pt-2 border-t border-slate-100 dark:border-slate-800 flex items-center justify-between">
                                                                <div className="flex gap-2 text-[11px] text-slate-500">
                                                                    <span>{room.availableBeds} Free</span>
                                                                    <span>·</span>
                                                                    <span>{room.occupiedBeds} Built</span>
                                                                </div>
                                                                <AddBedDialog propertyId={property.id} roomId={room.id} nextLabel={`Bed ${room.occupiedBeds + room.availableBeds + 1}`} />
                                                            </div>
                                                        </div>
                                                    ))}
                                                </div>
                                            )}
                                        </div>
                                    </AccordionContent>
                                </AccordionItem>
                            ))}
                        </Accordion>
                    )}
                </TabsContent>

                {/* Available Beds Tab */}
                <TabsContent id="beds" className="mt-4">
                    {!availableBeds?.length ? (
                        <div className="rounded-xl border border-dashed border-slate-300 p-12 text-center text-slate-400 dark:border-slate-700">
                            No available beds in this property.
                        </div>
                    ) : (
                        <div className="grid gap-2 sm:grid-cols-3 lg:grid-cols-4">
                            {availableBeds.map(bed => (
                                <div key={bed.id} className="flex items-center justify-between rounded-lg border border-slate-100 p-3 dark:border-slate-800">
                                    <div className="flex items-center gap-2">
                                        <Bed className="h-4 w-4 text-slate-400" />
                                        <span className="text-sm font-medium">Bed {bed.bedLabel}</span>
                                    </div>
                                    <BedStatusBadge status={bed.status as BedStatus} />
                                </div>
                            ))}
                        </div>
                    )}
                </TabsContent>
            </Tabs>
        </div>
    );
}

function AddFloorDialog({ propertyId }: { propertyId: string }) {
    const queryClient = useQueryClient();
    const [open, setOpen] = useState(false);
    const [floorNumber, setFloorNumber] = useState(1);
    const [floorName, setFloorName] = useState('');

    const mutation = useMutation({
        mutationFn: (body: { floorNumber: number; floorName: string }) =>
            propertyApi.createFloor(propertyId, body),
        onSuccess: () => {
            toast.success('Floor added successfully');
            queryClient.invalidateQueries({ queryKey: ['property', propertyId] });
            setFloorNumber(prev => prev + 1);
            setFloorName('');
            setOpen(false);
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Failed to add floor');
        }
    });

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        mutation.mutate({ floorNumber, floorName });
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button size="sm" className="gap-1.5 bg-blue-600 hover:bg-blue-700 text-white font-medium">
                <Plus className="h-4 w-4" />
                Add Floor
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Add Floor</DialogTitle>
                    <DialogDescription>Add a new floor level to the property.</DialogDescription>
                </DialogHeader>
                <form onSubmit={handleSubmit} className="space-y-4 mt-2">
                    <div className="space-y-1">
                        <Label htmlFor="floor-num">Floor Number *</Label>
                        <Input
                            id="floor-num"
                            type="number"
                            value={floorNumber}
                            onChange={e => setFloorNumber(parseInt(e.target.value) || 1)}
                            required
                        />
                    </div>
                    <div className="space-y-1">
                        <Label htmlFor="floor-name">Floor Name *</Label>
                        <Input
                            id="floor-name"
                            placeholder="e.g. Ground Floor, 1st Floor"
                            value={floorName}
                            onChange={e => setFloorName(e.target.value)}
                            required
                        />
                    </div>
                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} className="bg-blue-600 hover:bg-blue-700 text-white w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Add Floor
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}

function AddRoomDialog({ propertyId, floorId }: { propertyId: string; floorId: string }) {
    const queryClient = useQueryClient();
    const [open, setOpen] = useState(false);
    const [roomNumber, setRoomNumber] = useState('');
    const [roomType, setRoomType] = useState('Single');
    const [capacity, setCapacity] = useState(1);
    const [monthlyRent, setMonthlyRent] = useState(5000);
    const [amenities, setAmenities] = useState('');

    const mutation = useMutation({
        mutationFn: (body: { roomNumber: string; roomType: string; capacity: number; monthlyRent: number; amenities?: string }) =>
            propertyApi.createRoom(propertyId, floorId, body),
        onSuccess: () => {
            toast.success('Room added successfully');
            queryClient.invalidateQueries({ queryKey: ['property', propertyId] });
            setRoomNumber('');
            setRoomType('Single');
            setCapacity(1);
            setMonthlyRent(5000);
            setAmenities('');
            setOpen(false);
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Failed to add room');
        }
    });

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        mutation.mutate({ roomNumber, roomType, capacity, monthlyRent, amenities: amenities || undefined });
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button size="sm" variant="outline" className="gap-1 border-slate-200 hover:bg-slate-50 dark:border-slate-800 text-xs py-1 h-8 font-medium">
                <Plus className="h-3.5 w-3.5" />
                Add Room
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Add Room</DialogTitle>
                    <DialogDescription>Create a new room on this floor.</DialogDescription>
                </DialogHeader>
                <form onSubmit={handleSubmit} className="space-y-4 mt-2">
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="room-num">Room Number *</Label>
                            <Input
                                id="room-num"
                                placeholder="e.g. 101, A-1"
                                value={roomNumber}
                                onChange={e => setRoomNumber(e.target.value)}
                                required
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="room-type">Room Type *</Label>
                            <select
                                id="room-type"
                                className="w-full rounded-md border border-slate-200 px-3 py-2 bg-white text-sm dark:bg-slate-850 dark:border-slate-700"
                                value={roomType}
                                onChange={e => {
                                    setRoomType(e.target.value);
                                    if (e.target.value === 'Single') setCapacity(1);
                                    else if (e.target.value === 'Double') setCapacity(2);
                                    else if (e.target.value === 'Triple') setCapacity(3);
                                    else if (e.target.value === 'Dormitory') setCapacity(4);
                                    else if (e.target.value === 'Studio') setCapacity(1);
                                }}
                            >
                                <option value="Single">Single</option>
                                <option value="Double">Double</option>
                                <option value="Triple">Triple</option>
                                <option value="Dormitory">Dormitory</option>
                                <option value="Studio">Studio</option>
                            </select>
                        </div>
                    </div>
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="room-cap">Capacity *</Label>
                            <Input
                                id="room-cap"
                                type="number"
                                min={1}
                                value={capacity}
                                onChange={e => setCapacity(parseInt(e.target.value) || 1)}
                                required
                            />
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="room-rent">Monthly Rent (₹) *</Label>
                            <Input
                                id="room-rent"
                                type="number"
                                min={0}
                                value={monthlyRent}
                                onChange={e => setMonthlyRent(parseInt(e.target.value) || 0)}
                                required
                            />
                        </div>
                    </div>
                    <div className="space-y-1">
                        <Label htmlFor="room-amenities">Amenities</Label>
                        <Input
                            id="room-amenities"
                            placeholder="e.g. AC, Wifi, Table (comma separated)"
                            value={amenities}
                            onChange={e => setAmenities(e.target.value)}
                        />
                    </div>
                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} className="bg-blue-600 hover:bg-blue-700 text-white w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Add Room
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}

function AddBedDialog({ propertyId, roomId, nextLabel }: { propertyId: string; roomId: string; nextLabel: string }) {
    const queryClient = useQueryClient();
    const [open, setOpen] = useState(false);
    const [bedLabel, setBedLabel] = useState(nextLabel);

    const mutation = useMutation({
        mutationFn: (body: { propertyId: string; bedLabel: string }) =>
            propertyApi.createBed(roomId, body),
        onSuccess: () => {
            toast.success('Bed added successfully');
            queryClient.invalidateQueries({ queryKey: ['property', propertyId] });
            queryClient.invalidateQueries({ queryKey: ['available-beds', propertyId] });
            setOpen(false);
        },
        onError: (err: any) => {
            toast.error(err?.response?.data?.message || err?.message || 'Failed to add bed');
        }
    });

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        mutation.mutate({ propertyId, bedLabel });
    };

    return (
        <DialogTrigger isOpen={open} onOpenChange={setOpen}>
            <Button size="sm" variant="ghost" className="text-blue-600 hover:text-blue-700 text-xs px-2 py-0.5 h-6 font-medium bg-slate-100 hover:bg-slate-200 rounded-md">
                + Add Bed
            </Button>
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Add Bed</DialogTitle>
                    <DialogDescription>Add a new bed to this room.</DialogDescription>
                </DialogHeader>
                <form onSubmit={handleSubmit} className="space-y-4 mt-2">
                    <div className="space-y-1">
                        <Label htmlFor="bed-label">Bed Label *</Label>
                        <Input
                            id="bed-label"
                            placeholder="e.g. Bed A, Bed B"
                            value={bedLabel}
                            onChange={e => setBedLabel(e.target.value)}
                            required
                        />
                    </div>
                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} className="bg-blue-600 hover:bg-blue-700 text-white w-full sm:w-auto">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Add Bed
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}
