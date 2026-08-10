import apiClient from '@/lib/axios';
import type { DocumentType, GenderType, ResidentStatus } from './resident.types';

// ── DTOs ─────────────────────────────────────────────────────────────────────

export interface ResidentEmergencyContactDto {
    id: string;
    name: string;
    relationship: string;
    mobileNumber: string;
}

export interface ResidentDocumentDto {
    id: string;
    documentType: DocumentType;
    fileName: string;
    fileUrl: string;
    verificationStatus: string;
}

export interface ResidentStayDto {
    id: string;
    residentId: string;
    bedId: string;
    propertyId: string;
    propertyName: string;
    roomNumber: string;
    bedLabel: string;
    checkInDate: string;
    checkOutDate: string | null;
    isActive: boolean;
    pgOwnerName?: string;
}

export interface ResidentSummaryDto {
    id: string;
    fullName: string;
    email: string | null;
    mobileNumber: string;
    status: ResidentStatus;
    createdAt: string;
    currentProperty: string | null;
    currentRoom: string | null;
    currentBed: string | null;
    temporaryPassword?: string;
}

export interface ResidentDetailDto {
    id: string;
    fullName: string;
    email: string | null;
    mobileNumber: string;
    dateOfBirth: string;
    gender: GenderType;
    governmentIdType: DocumentType;
    governmentIdNumber: string;
    address: string;
    status: ResidentStatus;
    createdAt: string;
    emergencyContact: ResidentEmergencyContactDto | null;
    documents: ResidentDocumentDto[];
    stays: ResidentStayDto[];
}

export interface PagedResidentResult {
    items: ResidentSummaryDto[];
    totalCount: number;
    page: number;
    pageSize: number;
    totalPages: number;
}

// ── Request Payloads ─────────────────────────────────────────────────────────

export interface RegisterResidentPayload {
    fullName: string;
    email?: string;
    mobileNumber: string;
    dateOfBirth: string;
    gender: string;
    governmentIdType: string;
    governmentIdNumber: string;
    address: string;
}

export interface UpdateResidentPayload extends RegisterResidentPayload { }

export interface CheckInPayload {
    bedId: string;
    checkInDate: string;
}

export interface CheckOutPayload {
    checkOutDate: string;
}

export interface EmergencyContactPayload {
    name: string;
    relationship: string;
    mobileNumber: string;
}

export interface UploadDocumentPayload {
    documentType: string;
    fileName: string;
    fileUrl: string;
}

// ── API ──────────────────────────────────────────────────────────────────────

const BASE = '/v1/residents';

export const residentApi = {
    list: (params?: {
        page?: number;
        pageSize?: number;
        propertyId?: string;
        status?: string;
        searchTerm?: string;
    }) =>
        apiClient.get<any>(BASE, { params }).then((r) => r.data as PagedResidentResult),

    getById: (id: string) =>
        apiClient.get<any>(`${BASE}/${id}`).then((r) => r.data as ResidentDetailDto),

    me: () =>
        apiClient.get<any>(`${BASE}/me`).then((r) => r.data as ResidentDetailDto),

    register: (body: RegisterResidentPayload) =>
        apiClient.post<any>(BASE, body).then((r) => r.data as ResidentSummaryDto),

    update: (id: string, body: UpdateResidentPayload) =>
        apiClient.put<any>(`${BASE}/${id}`, body).then((r) => r.data as ResidentSummaryDto),

    checkIn: (id: string, body: CheckInPayload) =>
        apiClient.post<any>(`${BASE}/${id}/checkin`, body).then((r) => r.data as ResidentDetailDto),

    checkOut: (id: string, body: CheckOutPayload) =>
        apiClient.post<any>(`${BASE}/${id}/checkout`, body).then((r) => r.data as ResidentDetailDto),

    addEmergencyContact: (id: string, body: EmergencyContactPayload) =>
        apiClient
            .post<any>(`${BASE}/${id}/emergency-contact`, body)
            .then((r) => r.data as ResidentEmergencyContactDto),

    uploadDocument: (id: string, body: UploadDocumentPayload) =>
        apiClient.post<any>(`${BASE}/${id}/documents`, body).then((r) => r.data as ResidentDocumentDto),
};
