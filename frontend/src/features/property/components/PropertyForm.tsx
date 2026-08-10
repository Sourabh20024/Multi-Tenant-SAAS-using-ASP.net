import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Loader2 } from 'lucide-react';
import { toast } from 'sonner';
import {
    Dialog,
    DialogHeader,
    DialogTitle,
    DialogDescription,
    DialogFooter,
    DialogTrigger,
} from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { propertyApi } from '../api/propertyApi';

const schema = z.object({
    name: z.string().min(1, 'Name is required').max(200),
    address: z.string().min(1, 'Address is required').max(500),
    city: z.string().min(1, 'City is required').max(100),
    state: z.string().min(1, 'State is required').max(100),
    pinCode: z.string().min(1, 'PIN code is required').max(20),
    totalFloors: z.number().int().min(1, 'Must have at least 1 floor'),
    contactPhone: z.string().max(20).optional(),
    description: z.string().max(1000).optional(),
});

type FormValues = z.infer<typeof schema>;

interface PropertyFormProps {
    trigger: React.ReactNode;
}

export function PropertyForm({ trigger }: PropertyFormProps) {
    const queryClient = useQueryClient();

    const { register, handleSubmit, setValue, reset, formState: { errors } } = useForm<FormValues>({
        resolver: zodResolver(schema),
        defaultValues: { totalFloors: 1 },
    });

    const mutation = useMutation({
        mutationFn: (data: FormValues) => propertyApi.create(data),
        onSuccess: () => {
            toast.success('Property created successfully');
            queryClient.invalidateQueries({ queryKey: ['properties'] });
            reset();
        },
        onError: () => toast.error('Failed to create property'),
    });

    return (
        <DialogTrigger>
            {trigger}
            <Dialog isDismissable>
                <DialogHeader>
                    <DialogTitle>Add New Property</DialogTitle>
                    <DialogDescription>
                        Create a new PG property. You can add floors, rooms, and beds after creation.
                    </DialogDescription>
                </DialogHeader>

                <form onSubmit={handleSubmit((data: FormValues) => mutation.mutate(data))} className="space-y-4 mt-2">
                    <div className="space-y-1">
                        <Label htmlFor="prop-name">Property Name *</Label>
                        <Input id="prop-name" {...register('name')} placeholder="Sunrise PG - Block A" />
                        {errors.name && <p className="text-xs text-red-500">{errors.name.message}</p>}
                    </div>

                    <div className="space-y-1">
                        <Label htmlFor="prop-address">Street Address *</Label>
                        <Input id="prop-address" {...register('address')} placeholder="123 Main Street" />
                        {errors.address && <p className="text-xs text-red-500">{errors.address.message}</p>}
                    </div>

                    <div className="grid grid-cols-3 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="prop-city">City *</Label>
                            <Input id="prop-city" {...register('city')} placeholder="Pune" />
                            {errors.city && <p className="text-xs text-red-500">{errors.city.message}</p>}
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="prop-state">State *</Label>
                            <Input id="prop-state" {...register('state')} placeholder="Maharashtra" />
                            {errors.state && <p className="text-xs text-red-500">{errors.state.message}</p>}
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="prop-pin">PIN Code *</Label>
                            <Input id="prop-pin" {...register('pinCode')} placeholder="411001" />
                            {errors.pinCode && <p className="text-xs text-red-500">{errors.pinCode.message}</p>}
                        </div>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-1">
                            <Label htmlFor="prop-floors">Total Floors *</Label>
                            <Input
                                id="prop-floors"
                                type="number"
                                min={1}
                                defaultValue={1}
                                onChange={(e: React.ChangeEvent<HTMLInputElement>) =>
                                    setValue('totalFloors', parseInt(e.target.value) || 1)
                                }
                            />
                            {errors.totalFloors && <p className="text-xs text-red-500">{errors.totalFloors.message}</p>}
                        </div>
                        <div className="space-y-1">
                            <Label htmlFor="prop-phone">Contact Phone</Label>
                            <Input id="prop-phone" {...register('contactPhone')} placeholder="+91 9876543210" />
                        </div>
                    </div>

                    <div className="space-y-1">
                        <Label htmlFor="prop-desc">Description</Label>
                        <Textarea id="prop-desc" {...register('description')} placeholder="Brief description of the property..." rows={3} />
                    </div>

                    <DialogFooter>
                        <Button type="submit" isDisabled={mutation.isPending} className="bg-blue-600 hover:bg-blue-700">
                            {mutation.isPending && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                            Create Property
                        </Button>
                    </DialogFooter>
                </form>
            </Dialog>
        </DialogTrigger>
    );
}
