import apiClient from '@/lib/axios';

// ── Types ─────────────────────────────────────────────────────────────────────
export type StaffRole =
    | 'Warden'
    | 'Security'
    | 'Chef'
    | 'Housekeeping'
    | 'Maintenance'
    | 'Management'
    | 'Other';

export type ShiftStatus =
    | 'Scheduled'
    | 'Active'
    | 'Completed'
    | 'Cancelled';

export type LeaveApprovalStatus =
    | 'Pending'
    | 'Approved'
    | 'Rejected';

export interface StaffProfileDto {
    id: string;
    userId: string;
    fullName: string;
    email: string;
    phoneNumber: string;
    role: string;
    specialization: string | null;
    isActive: boolean;
    createdAt: string;
}

export interface StaffShiftDto {
    id: string;
    propertyId: string;
    propertyName: string;
    staffId: string;
    staffName: string;
    staffRole: string;
    startTime: string;
    endTime: string;
    status: string;
    notes: string | null;
}

export interface StaffLeaveDto {
    id: string;
    staffId: string;
    staffName: string;
    startDate: string;
    endDate: string;
    reason: string;
    status: string;
    rejectionReason: string | null;
}

export interface PagedStaffProfilesDto {
    items: StaffProfileDto[];
    totalCount: number;
}

export interface PagedStaffShiftsDto {
    items: StaffShiftDto[];
    totalCount: number;
}

export interface PagedStaffLeavesDto {
    items: StaffLeaveDto[];
    totalCount: number;
}

// ── Payloads ──────────────────────────────────────────────────────────────────
export interface CreateStaffProfilePayload {
    firstName: string;
    lastName: string;
    email: string;
    phoneNumber: string;
    role: StaffRole;
    specialization?: string;
}

export interface UpdateStaffProfilePayload {
    role: StaffRole;
    specialization?: string;
    isActive: boolean;
}

export interface ScheduleShiftPayload {
    propertyId: string;
    staffId: string;
    startTime: string; // ISO DateTime
    endTime: string;   // ISO DateTime
    notes?: string;
}

export interface UpdateShiftStatusPayload {
    status: ShiftStatus;
    notes?: string;
}

export interface RequestStaffLeavePayload {
    staffId: string;
    startDate: string; // ISO Date
    endDate: string;   // ISO Date
    reason: string;
}

export interface ApproveStaffLeavePayload {
    approved: boolean;
    rejectionReason?: string;
}

// ── API Functions ─────────────────────────────────────────────────────────────
const BASE = '/v1/staff';

export const staffApi = {
    // Profiles
    listProfiles: (params?: { page?: number; pageSize?: number; isActive?: boolean }) =>
        apiClient.get<any>(`${BASE}/profiles`, { params }).then((r) => r.data as PagedStaffProfilesDto),

    createProfile: (body: CreateStaffProfilePayload) =>
        apiClient.post<any>(`${BASE}/profiles`, body).then((r) => r.data as StaffProfileDto),

    updateProfile: (id: string, body: UpdateStaffProfilePayload) =>
        apiClient.put<any>(`${BASE}/profiles/${id}`, body).then((r) => r.data as StaffProfileDto),

    // Shifts
    listShifts: (params?: {
        page?: number;
        pageSize?: number;
        propertyId?: string;
        staffId?: string;
        fromDate?: string;
        toDate?: string;
    }) =>
        apiClient.get<any>(`${BASE}/shifts`, { params }).then((r) => r.data as PagedStaffShiftsDto),

    scheduleShift: (body: ScheduleShiftPayload) =>
        apiClient.post<any>(`${BASE}/shifts`, body).then((r) => r.data as StaffShiftDto),

    updateShiftStatus: (id: string, body: UpdateShiftStatusPayload) =>
        apiClient.put<any>(`${BASE}/shifts/${id}/status`, body).then((r) => r.data as StaffShiftDto),

    // Leaves
    listLeaves: (params?: { page?: number; pageSize?: number; staffId?: string; status?: string }) =>
        apiClient.get<any>(`${BASE}/leaves`, { params }).then((r) => r.data as PagedStaffLeavesDto),

    requestLeave: (body: RequestStaffLeavePayload) =>
        apiClient.post<any>(`${BASE}/leaves`, body).then((r) => r.data as StaffLeaveDto),

    approveLeave: (id: string, body: ApproveStaffLeavePayload) =>
        apiClient.post<any>(`${BASE}/leaves/${id}/approve`, body).then((r) => r.data as StaffLeaveDto),
};
