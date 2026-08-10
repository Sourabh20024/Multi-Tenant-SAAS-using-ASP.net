import type { BedStatus } from '../api/property.types';

const config: Record<BedStatus, { label: string; className: string }> = {
    Available: { label: 'Available', className: 'bg-green-100 text-green-700 border-green-200' },
    Occupied: { label: 'Occupied', className: 'bg-red-100 text-red-700 border-red-200' },
    Maintenance: { label: 'Maintenance', className: 'bg-slate-100 text-slate-500 border-slate-200' },
    Reserved: { label: 'Reserved', className: 'bg-amber-100 text-amber-700 border-amber-200' },
};

interface BedStatusBadgeProps {
    status: BedStatus;
}

export function BedStatusBadge({ status }: BedStatusBadgeProps) {
    const { label, className } = config[status];
    return (
        <span className={`inline-flex items-center rounded-full border px-2 py-0.5 text-xs font-medium ${className}`}>
            {label}
        </span>
    );
}
