import apiClient from '@/lib/axios';

// ── Types ─────────────────────────────────────────────────────────────────────
export type VisitStatus =
    | 'PendingApproval'
    | 'Approved'
    | 'CheckedIn'
    | 'CheckedOut'
    | 'Rejected'
    | 'Expired';

export type DocumentType =
    | 'Aadhaar'
    | 'PAN'
    | 'Passport'
    | 'DrivingLicense'
    | 'CollegeId'
    | 'EmployeeId'
    | 'Photograph'
    | 'Other';

export interface VisitorPassDto {
    id: string;
    visitorVisitId: string;
    passCode: string;
    qRCodeUrl: string | null;
    expireAt: string;
    isUsed: boolean;
}

export interface VisitorVisitDto {
    id: string;
    visitorId: string;
    visitorName: string;
    visitorMobile: string;
    residentId: string;
    residentName: string;
    propertyId: string;
    propertyName: string;
    visitDate: string;
    purpose: string;
    checkInTime: string | null;
    checkOutTime: string | null;
    status: VisitStatus;
    rejectionReason: string | null;
    pass: VisitorPassDto | null;
    createdAt: string;
}

export interface VisitorBlacklistDto {
    id: string;
    mobileNumber: string;
    reason: string;
    isActive: boolean;
    createdAt: string;
}

export interface PagedVisitorVisitsDto {
    items: VisitorVisitDto[];
    totalCount: number;
    page: number;
    pageSize: number;
}

// ── Payloads ──────────────────────────────────────────────────────────────────
export interface RegisterVisitorPayload {
    fullName: string;
    mobileNumber: string;
    govtIdType: DocumentType;
    govtIdNumber: string;
    residentId: string;
    propertyId: string;
    visitDate: string;
    purpose: string;
}

export interface RejectVisitorPayload {
    reason: string;
}

export interface BlacklistVisitorPayload {
    reason: string;
}

// ── API Functions ─────────────────────────────────────────────────────────────
const BASE = '/v1/visitors';

export const visitorApi = {
    /** List visits - filterable by residentId, propertyId, status */
    listVisits: (params?: {
        page?: number;
        pageSize?: number;
        residentId?: string;
        propertyId?: string;
        status?: VisitStatus;
    }) =>
        apiClient.get<any>(`${BASE}/visits`, { params }).then((r) => r.data as PagedVisitorVisitsDto),

    getVisitById: (id: string) =>
        apiClient.get<any>(`${BASE}/visits/${id}`).then((r) => r.data as VisitorVisitDto),

    /** Security desk: lookup pass by 6-digit OTP code */
    getPassByCode: (passCode: string) =>
        apiClient.get<any>(`${BASE}/passes/${passCode}`).then((r) => r.data as VisitorPassDto),

    /** Blacklist entries */
    getBlacklist: (params?: { page?: number; pageSize?: number }) =>
        apiClient.get<any>(`${BASE}/blacklist`, { params }).then((r) => r.data as VisitorBlacklistDto[]),

    /** Register a new visitor visit */
    registerVisit: (body: RegisterVisitorPayload) =>
        apiClient.post<any>(`${BASE}/visits`, body).then((r) => r.data as VisitorVisitDto),

    /** Resident: approve a pending visit (returns pass) */
    approveVisit: (visitId: string) =>
        apiClient.post<any>(`${BASE}/visits/${visitId}/approve`).then((r) => r.data as VisitorPassDto),

    /** Resident: reject a pending visit */
    rejectVisit: (visitId: string, body: RejectVisitorPayload) =>
        apiClient.post<any>(`${BASE}/visits/${visitId}/reject`, body).then((r) => r.data),

    /** Security: check in by pass code */
    checkIn: (passCode: string) =>
        apiClient.post<any>(`${BASE}/visits/checkin`, { passCode }).then((r) => r.data as VisitorVisitDto),

    /** Security: check out by visit ID */
    checkOut: (visitId: string) =>
        apiClient.post<any>(`${BASE}/visits/${visitId}/checkout`).then((r) => r.data),

    /** Management: blacklist a visitor */
    blacklist: (visitorId: string, body: BlacklistVisitorPayload) =>
        apiClient.post<any>(`${BASE}/${visitorId}/blacklist`, body).then((r) => r.data),
};
