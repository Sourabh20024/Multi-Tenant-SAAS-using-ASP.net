import apiClient from '@/lib/axios';
import type { UserProfileDto } from '@/features/auth/auth.types';

const BASE = '/v1/admin';

export const adminApi = {
    getPendingOwners: () =>
        apiClient.get<any>(`${BASE}/pending-owners`).then(r => r.data as UserProfileDto[]),

    approveOwner: (id: string) =>
        apiClient.post<any>(`${BASE}/approve-owner/${id}`).then(r => r),
};
