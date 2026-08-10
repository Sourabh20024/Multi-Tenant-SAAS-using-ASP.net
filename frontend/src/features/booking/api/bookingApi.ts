import apiClient from '@/lib/axios';
import type { BookingStatus } from './booking.types';

export interface BookingDto {
    id: string;
    fullName: string;
    mobileNumber: string;
    email: string | null;
    expectedCheckInDate: string;
    propertyId: string;
    propertyName: string | null;
    bedId: string | null;
    roomNumber: string | null;
    bedLabel: string | null;
    status: BookingStatus;
    rejectionReason: string | null;
    notes: string | null;
    waitlistPriority: number | null;
    createdAt: string;
}

export interface BookingHistoryDto {
    id: string;
    fromStatus: BookingStatus;
    toStatus: BookingStatus;
    notes: string | null;
    createdAt: string;
}

export interface BookingDashboardDto {
    pendingCount: number;
    approvedCount: number;
    todayCheckInsCount: number;
    waitlistedCount: number;
}

export interface BookingDetailedDto {
    details: BookingDto;
    history: BookingHistoryDto[];
}

export interface PagedBookingsResult {
    items: BookingDto[];
    totalCount: number;
    page: number;
    pageSize: number;
    totalPages: number;
}

export interface CreateBookingPayload {
    fullName: string;
    mobileNumber: string;
    email?: string;
    expectedCheckInDate: string;
    propertyId: string;
    notes?: string;
}

export interface UpdateBookingPayload extends CreateBookingPayload { }

export interface ApproveBookingPayload {
    bedId: string;
}

export interface RejectBookingPayload {
    rejectionReason: string;
}

export interface CancelBookingPayload {
    reason?: string;
}

export interface CheckInBookingPayload {
    checkInDate: string;
}

const BASE = '/v1/bookings';

export const bookingApi = {
    list: (params?: {
        page?: number;
        pageSize?: number;
        propertyId?: string;
        status?: string;
        searchTerm?: string;
        isWaitlistedOnly?: boolean;
    }) =>
        apiClient.get<any>(BASE, { params }).then((r) => r.data.data as PagedBookingsResult),

    getById: (id: string) =>
        apiClient.get<any>(`${BASE}/${id}`).then((r) => r.data.data as BookingDetailedDto),

    getDashboard: () =>
        apiClient.get<any>(`${BASE}/dashboard`).then((r) => r.data.data as BookingDashboardDto),

    create: (body: CreateBookingPayload) =>
        apiClient.post<any>(BASE, body).then((r) => r.data.data as BookingDto),

    update: (id: string, body: UpdateBookingPayload) =>
        apiClient.put<any>(`${BASE}/${id}`, body).then((r) => r.data.data as BookingDto),

    approve: (id: string, body: ApproveBookingPayload) =>
        apiClient.post<any>(`${BASE}/${id}/approve`, body).then((r) => r.data.data as BookingDto),

    reject: (id: string, body: RejectBookingPayload) =>
        apiClient.post<any>(`${BASE}/${id}/reject`, body).then((r) => r.data.data as BookingDto),

    cancel: (id: string, body: CancelBookingPayload) =>
        apiClient.post<any>(`${BASE}/${id}/cancel`, body).then((r) => r.data.data as BookingDto),

    checkIn: (id: string, body: CheckInBookingPayload) =>
        apiClient.post<any>(`${BASE}/${id}/checkin`, body).then((r) => r.data.data as BookingDto),
};
